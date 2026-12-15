using System;
using System.Collections;
using System.Collections.Generic;
using Balatruc.Combat;
using Balatruc.Deck;
using Balatruc.Presentation.Audio;
using Balatruc.Presentation.Vfx;
using CraftCards;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace Balatruc.Rewards
{
    /// <summary>
    /// Servicio encargado de abrir la escena 2D <c>Recompensa</c> de forma aditiva encima de cualquier escena
    /// (<c>MainMenu</c>, <c>Map</c>, <c>Sandbox_Map</c>, <c>Tutorial</c>, <c>Tutorial_PruebaModelos</c>, etc.)
    /// congelando el estado visual, sonoro (salvo <see cref="MusicPlayer"/> y <see cref="SfxPlayer"/>),
    /// de animaciones, físicas e interacción de la escena llamante sin desactivar sus objetos raíz.
    ///
    /// Si se llama desde una partida ganada (directamente mientras <see cref="PartidaCartasLauncher.IsActive"/> está
    /// activo o mediante <see cref="PartidaCartasSetup.RecompensaVictoria"/>), descarga <c>PartidaCartas</c> y al
    /// cerrar <c>Recompensa</c> vuelve directamente a la escena desde la que empezó la partida, sin mostrar un frame
    /// intermedio ni alterar su estado.
    /// </summary>
    public sealed class RewardSceneLauncher : MonoBehaviour
    {
        public const string SCENE_NAME = "Recompensa";

        private static RewardSceneLauncher _instance;

        /// <summary>Indica si la escena de recompensa está activa o en transición.</summary>
        public static bool IsActive { get; private set; }

        /// <summary>Configuración pendiente que consume <see cref="RewardSceneController"/> al arrancar la escena.</summary>
        public static RewardSetup PendingSetup { get; private set; }

        /// <summary>Fotograma en el que se cerró la escena de recompensa (evita rebotes en el mismo frame).</summary>
        public static int ClosedFrame { get; private set; } = -1;

        /// <summary>True durante el mismo fotograma en que se acaba de cerrar la escena de recompensa.</summary>
        public static bool ClosedThisFrame => ClosedFrame == Time.frameCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _instance = null;
            IsActive = false;
            PendingSetup = null;
            ClosedFrame = -1;
        }

        private readonly List<Camera> _disabledCameras = new List<Camera>();
        private readonly List<AudioListener> _disabledAudioListeners = new List<AudioListener>();
        private readonly List<AudioSource> _pausedAudioSources = new List<AudioSource>();
        private readonly List<EventSystem> _disabledEventSystems = new List<EventSystem>();
        private readonly List<Canvas> _disabledRootCanvases = new List<Canvas>();
        private readonly List<Renderer> _disabledRenderers = new List<Renderer>();
        private readonly List<Light> _disabledLights = new List<Light>();
        private readonly List<(ObjectOutline outline, bool wasVisible)> _hiddenOutlines = new List<(ObjectOutline, bool)>();
        private readonly List<(Animator animator, float previousSpeed)> _frozenAnimators = new List<(Animator, float)>();
        private readonly List<ParticleSystem> _pausedParticles = new List<ParticleSystem>();
        private readonly List<RigidbodySnapshot> _frozenRigidbodies = new List<RigidbodySnapshot>();

        private struct RigidbodySnapshot
        {
            public Rigidbody Body;
            public Vector3 LinearVelocity;
            public Vector3 AngularVelocity;
        }

        private Scene _returnScene;
        private Action<IReadOnlyList<CardData>> _onCompleted;
        private Action _afterRestoreCallback;
        private bool _isTransitioning;

        private static RewardSceneLauncher EnsureInstance()
        {
            if (_instance != null) return _instance;

            var go = new GameObject("[RewardSceneLauncher]");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<RewardSceneLauncher>();
            return _instance;
        }

        /// <summary>
        /// Abre la escena <c>Recompensa</c> en modo aditivo con la configuración indicada.
        /// Si actualmente hay una partida de cartas abierta (<see cref="PartidaCartasLauncher.IsActive"/>),
        /// realiza un relevo directo descargando <c>PartidaCartas</c> y devolviendo el control al cerrar a la
        /// escena desde la que se lanzó la partida.
        /// </summary>
        public static void Launch(RewardSetup setup)
        {
            if (IsActive)
            {
                Debug.LogWarning("[RewardSceneLauncher] Ya hay una escena de recompensa abierta.");
                return;
            }

            RewardSetup effectiveSetup = setup ?? RewardSetup.CreateCardChoice();

            // Si nos llaman directamente mientras PartidaCartas sigue abierta, hacemos relevo limpio sin pasar por el mapa
            if (PartidaCartasLauncher.IsActive)
            {
                PartidaCartasLauncher.HandoffToReward(effectiveSetup);
                return;
            }

            var launcher = EnsureInstance();
            launcher.BeginLaunch(effectiveSetup, SceneManager.GetActiveScene(), afterRestoreCallback: null);
        }

        /// <summary>
        /// Punto de entrada interno usado por <see cref="PartidaCartasLauncher"/> tras ganar una partida para
        /// transicionar directamente de <c>PartidaCartas</c> a <c>Recompensa</c> manteniendo la escena origen
        /// oculta y congelada hasta que el jugador recoja su recompensa.
        /// </summary>
        internal static void LaunchFromMatchHandoff(
            RewardSetup setup,
            Scene originScene,
            Action afterRestoreCallback)
        {
            if (IsActive)
            {
                Debug.LogWarning("[RewardSceneLauncher] Ya hay una escena de recompensa abierta durante el relevo de partida.");
                afterRestoreCallback?.Invoke();
                return;
            }

            var launcher = EnsureInstance();
            launcher.BeginLaunch(setup ?? RewardSetup.CreateCardChoice(), originScene, afterRestoreCallback);
        }

        /// <summary>
        /// Cierra la escena <c>Recompensa</c>, restaura la escena origen exactamente como estaba y entrega
        /// las cartas elegidas al callback configurado.
        /// </summary>
        public static void Complete(IReadOnlyList<CardData> grantedCards)
        {
            if (!IsActive || _instance == null)
            {
                Debug.LogWarning("[RewardSceneLauncher] No hay ninguna escena previa a la que volver (¿abriste Recompensa directamente?).");
                return;
            }

            _instance.StartCoroutine(_instance.CloseRoutine(grantedCards ?? Array.Empty<CardData>()));
        }

        private void BeginLaunch(RewardSetup setup, Scene returnScene, Action afterRestoreCallback)
        {
            if (_isTransitioning) return;

            _isTransitioning = true;
            IsActive = true;
            PendingSetup = setup;
            _onCompleted = setup.OnCompleted;
            _afterRestoreCallback = afterRestoreCallback;
            _returnScene = returnScene;

            // Congelar síncronamente antes del siguiente render para garantizar 0 frames de parpadeo
            FreezeBackgroundScenes();

            StartCoroutine(LoadRewardSceneRoutine());
        }

        private IEnumerator LoadRewardSceneRoutine()
        {
            Scene rewardScene = SceneManager.GetSceneByName(SCENE_NAME);
            if (!rewardScene.isLoaded)
            {
                AsyncOperation loadOp = SceneManager.LoadSceneAsync(SCENE_NAME, LoadSceneMode.Additive);
                if (loadOp == null)
                {
                    Debug.LogError($"[RewardSceneLauncher] No se pudo cargar la escena '{SCENE_NAME}'. Verifica que esté añadida en Build Settings.");
                    FinishImmediatelyOnFailure();
                    yield break;
                }

                while (!loadOp.isDone)
                {
                    yield return null;
                }

                rewardScene = SceneManager.GetSceneByName(SCENE_NAME);
            }

            if (rewardScene.IsValid() && rewardScene.isLoaded)
            {
                SceneManager.SetActiveScene(rewardScene);
                EnsureSingleAudioListener(rewardScene);
            }

            _isTransitioning = false;
        }

        private IEnumerator CloseRoutine(IReadOnlyList<CardData> grantedCards)
        {
            if (_isTransitioning) yield break;
            _isTransitioning = true;

            Scene rewardScene = SceneManager.GetSceneByName(SCENE_NAME);
            if (rewardScene.IsValid() && rewardScene.isLoaded && SceneManager.sceneCount > 1)
            {
                AsyncOperation unloadOp = SceneManager.UnloadSceneAsync(rewardScene);
                if (unloadOp != null)
                {
                    while (!unloadOp.isDone)
                    {
                        yield return null;
                    }
                }
            }

            if (_returnScene.IsValid() && _returnScene.isLoaded)
            {
                SceneManager.SetActiveScene(_returnScene);
            }

            RestoreBackgroundScenes();

            PendingSetup = null;
            ClosedFrame = Time.frameCount;
            IsActive = false;
            _isTransitioning = false;

            Action<IReadOnlyList<CardData>> completedCallback = _onCompleted;
            Action afterRestore = _afterRestoreCallback;
            _onCompleted = null;
            _afterRestoreCallback = null;

            // Si veníamos de un relevo desde PartidaCartas, primero restauramos el estado del launcher de partida
            try
            {
                afterRestore?.Invoke();
            }
            catch (Exception e)
            {
                Debug.LogException(e, this);
            }

            try
            {
                completedCallback?.Invoke(grantedCards);
            }
            catch (Exception e)
            {
                Debug.LogException(e, this);
            }
        }

        private void FinishImmediatelyOnFailure()
        {
            RestoreBackgroundScenes();
            PendingSetup = null;
            IsActive = false;
            _isTransitioning = false;

            Action<IReadOnlyList<CardData>> completedCallback = _onCompleted;
            Action afterRestore = _afterRestoreCallback;
            _onCompleted = null;
            _afterRestoreCallback = null;

            try { afterRestore?.Invoke(); } catch (Exception e) { Debug.LogException(e, this); }
            try { completedCallback?.Invoke(Array.Empty<CardData>()); } catch (Exception e) { Debug.LogException(e, this); }
        }

        private void FreezeBackgroundScenes()
        {
            ClearSnapshots();

            var cameras = FindObjectsByType<Camera>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < cameras.Length; i++)
            {
                Camera cam = cameras[i];
                if (cam != null && cam.enabled && cam.gameObject.scene.name != SCENE_NAME)
                {
                    cam.enabled = false;
                    _disabledCameras.Add(cam);
                }
            }

            var audioSources = FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < audioSources.Length; i++)
            {
                AudioSource source = audioSources[i];
                if (source != null &&
                    source.isPlaying &&
                    source.gameObject.scene.name != SCENE_NAME &&
                    !SfxPlayer.Owns(source) &&
                    !MusicPlayer.Owns(source))
                {
                    source.Pause();
                    _pausedAudioSources.Add(source);
                }
            }

            var eventSystems = FindObjectsByType<EventSystem>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < eventSystems.Length; i++)
            {
                EventSystem es = eventSystems[i];
                if (es != null && es.enabled && es.gameObject.scene.name != SCENE_NAME)
                {
                    es.enabled = false;
                    _disabledEventSystems.Add(es);
                }
            }

            var canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < canvases.Length; i++)
            {
                Canvas canvas = canvases[i];
                if (canvas != null && canvas.enabled && canvas.isRootCanvas && canvas.gameObject.scene.name != SCENE_NAME)
                {
                    canvas.enabled = false;
                    _disabledRootCanvases.Add(canvas);
                }
            }

            var outlines = FindObjectsByType<ObjectOutline>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < outlines.Length; i++)
            {
                ObjectOutline outline = outlines[i];
                if (outline != null && outline.gameObject.scene.name != SCENE_NAME)
                {
                    _hiddenOutlines.Add((outline, outline.Visible));
                    outline.Visible = false;
                }
            }

            var renderers = FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r != null && r.enabled && r.gameObject.scene.name != SCENE_NAME)
                {
                    r.enabled = false;
                    _disabledRenderers.Add(r);
                }
            }

            var lights = FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
            {
                Light light = lights[i];
                if (light != null && light.enabled && light.gameObject.scene.name != SCENE_NAME)
                {
                    light.enabled = false;
                    _disabledLights.Add(light);
                }
            }

            var animators = FindObjectsByType<Animator>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < animators.Length; i++)
            {
                Animator anim = animators[i];
                if (anim != null && anim.enabled && anim.gameObject.scene.name != SCENE_NAME)
                {
                    _frozenAnimators.Add((anim, anim.speed));
                    anim.speed = 0f;
                }
            }

            var particles = FindObjectsByType<ParticleSystem>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < particles.Length; i++)
            {
                ParticleSystem ps = particles[i];
                if (ps != null && ps.isPlaying && ps.gameObject.scene.name != SCENE_NAME)
                {
                    ps.Pause(withChildren: false);
                    _pausedParticles.Add(ps);
                }
            }

            var bodies = FindObjectsByType<Rigidbody>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < bodies.Length; i++)
            {
                Rigidbody rb = bodies[i];
                if (rb != null && !rb.isKinematic && rb.gameObject.scene.name != SCENE_NAME)
                {
                    _frozenRigidbodies.Add(new RigidbodySnapshot
                    {
                        Body = rb,
                        LinearVelocity = rb.linearVelocity,
                        AngularVelocity = rb.angularVelocity
                    });
                    rb.isKinematic = true;
                }
            }
        }

        // Apaga AudioListeners de fondo solo si la escena Recompensa tiene uno propio activo (para no quedarnos sin audio).
        private void EnsureSingleAudioListener(Scene rewardScene)
        {
            var listeners = FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            bool rewardHasListener = false;
            for (int i = 0; i < listeners.Length; i++)
            {
                if (listeners[i] != null && listeners[i].enabled && listeners[i].gameObject.scene == rewardScene)
                {
                    rewardHasListener = true;
                    break;
                }
            }

            if (!rewardHasListener) return;

            for (int i = 0; i < listeners.Length; i++)
            {
                AudioListener listener = listeners[i];
                if (listener != null && listener.enabled && listener.gameObject.scene != rewardScene)
                {
                    listener.enabled = false;
                    _disabledAudioListeners.Add(listener);
                }
            }
        }

        private void RestoreBackgroundScenes()
        {
            for (int i = 0; i < _frozenRigidbodies.Count; i++)
            {
                var snap = _frozenRigidbodies[i];
                if (snap.Body != null)
                {
                    snap.Body.isKinematic = false;
                    snap.Body.linearVelocity = snap.LinearVelocity;
                    snap.Body.angularVelocity = snap.AngularVelocity;
                }
            }

            for (int i = 0; i < _pausedParticles.Count; i++)
            {
                if (_pausedParticles[i] != null) _pausedParticles[i].Play(withChildren: false);
            }

            for (int i = 0; i < _frozenAnimators.Count; i++)
            {
                var (anim, speed) = _frozenAnimators[i];
                if (anim != null) anim.speed = speed;
            }

            for (int i = 0; i < _disabledLights.Count; i++)
            {
                if (_disabledLights[i] != null) _disabledLights[i].enabled = true;
            }

            for (int i = 0; i < _disabledRenderers.Count; i++)
            {
                if (_disabledRenderers[i] != null) _disabledRenderers[i].enabled = true;
            }

            for (int i = 0; i < _hiddenOutlines.Count; i++)
            {
                var (outline, wasVisible) = _hiddenOutlines[i];
                if (outline != null) outline.Visible = wasVisible;
            }

            for (int i = 0; i < _disabledRootCanvases.Count; i++)
            {
                if (_disabledRootCanvases[i] != null) _disabledRootCanvases[i].enabled = true;
            }

            for (int i = 0; i < _disabledEventSystems.Count; i++)
            {
                if (_disabledEventSystems[i] != null) _disabledEventSystems[i].enabled = true;
            }

            for (int i = 0; i < _pausedAudioSources.Count; i++)
            {
                if (_pausedAudioSources[i] != null) _pausedAudioSources[i].UnPause();
            }

            for (int i = 0; i < _disabledAudioListeners.Count; i++)
            {
                if (_disabledAudioListeners[i] != null) _disabledAudioListeners[i].enabled = true;
            }

            for (int i = 0; i < _disabledCameras.Count; i++)
            {
                if (_disabledCameras[i] != null) _disabledCameras[i].enabled = true;
            }

            ClearSnapshots();
        }

        private void ClearSnapshots()
        {
            _disabledCameras.Clear();
            _disabledAudioListeners.Clear();
            _pausedAudioSources.Clear();
            _disabledEventSystems.Clear();
            _disabledRootCanvases.Clear();
            _disabledRenderers.Clear();
            _disabledLights.Clear();
            _hiddenOutlines.Clear();
            _frozenAnimators.Clear();
            _pausedParticles.Clear();
            _frozenRigidbodies.Clear();
        }
    }
}
