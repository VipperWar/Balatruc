using System;
using System.Collections;
using System.Collections.Generic;
using Balatruc.Combat;
using Balatruc.Presentation.Audio;
using Balatruc.Presentation.Vfx;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace Balatruc.Deck
{
    /// <summary>
    /// Servicio encargado de abrir la escena 2D <c>GestionMazo</c> de forma aditiva encima de la escena actual
    /// (<c>MainMenu</c>, <c>Map</c>, <c>Sandbox_Map</c>, <c>Tutorial</c>, <c>Tutorial_PruebaModelos</c>),
    /// congelando por completo el estado visual, sonoro, de animaciones, físicas e interacción de la escena
    /// llamante sin desactivar sus objetos raíz (para no disparar <c>OnDisable</c> ni reiniciar animadores)
    /// y manteniendo <c>Time.timeScale</c> intacto para las animaciones 2D/UI de la gestión de mazo.
    /// Al pulsar «Salir», descarga <c>GestionMazo</c> y restaura la escena llamante en el mismo instante exacto.
    /// </summary>
    public sealed class DeckManagementLauncher : MonoBehaviour
    {
        public const string SCENE_NAME = "GestionMazo";

        private static DeckManagementLauncher _instance;

        /// <summary>Indica si la gestión de mazo está activa o en transición.</summary>
        public static bool IsActive { get; private set; }

        /// <summary>Mazo opcional del usuario pasado al abrir la gestión (null = usar mazo español por defecto).</summary>
        public static ParticipantDeckConfig PendingDeck { get; private set; }

        /// <summary>
        /// Elección de una carta del mazo pedida al abrir (Rotulador permanente), o null para la gestión normal. Se
        /// borra al cerrar.
        /// </summary>
        public static DeckCardPick PendingPick { get; private set; }

        /// <summary>Fotograma en el que se cerró la gestión de mazo (evita rebotes en el mismo frame).</summary>
        public static int ClosedFrame { get; private set; } = -1;

        /// <summary>True durante el mismo fotograma en que se acaba de cerrar la gestión de mazo.</summary>
        public static bool ClosedThisFrame => ClosedFrame == Time.frameCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _instance = null;
            IsActive = false;
            PendingDeck = null;
            PendingPick = null;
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

        private Scene _previousActiveScene;
        private Action _onClosed;
        private bool _isTransitioning;

        private static DeckManagementLauncher EnsureInstance()
        {
            if (_instance != null) return _instance;

            var go = new GameObject("[DeckManagementLauncher]");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<DeckManagementLauncher>();
            return _instance;
        }

        /// <summary>
        /// Abre la escena <c>GestionMazo</c> en modo aditivo congelando la escena actual.
        /// Al cerrar con <see cref="Close"/>, restaura la escena y ejecuta <paramref name="onClosed"/>.
        /// </summary>
        public static void Launch(Action onClosed = null)
        {
            Launch(null, onClosed);
        }

        /// <summary>
        /// Abre la escena <c>GestionMazo</c> mostrando el mazo <paramref name="mazoUsuario"/> (o la baraja española
        /// por defecto si es null o está vacío) y congelando la escena actual.
        /// </summary>
        public static void Launch(ParticipantDeckConfig mazoUsuario, Action onClosed = null)
        {
            if (IsActive)
            {
                Debug.LogWarning("[DeckManagementLauncher] La gestión de mazo ya está abierta.");
                return;
            }

            var launcher = EnsureInstance();
            launcher.StartCoroutine(launcher.LaunchRoutine(mazoUsuario, onClosed));
        }

        /// <summary>
        /// Abre <c>GestionMazo</c> para elegir una carta del mazo activo (<paramref name="pick"/>): solo se pueden pulsar
        /// las cartas que admite, sin intercambios, y se cierra sola al terminar la elección.
        /// </summary>
        public static void LaunchToPick(DeckCardPick pick, Action onClosed = null)
        {
            if (IsActive)
            {
                Debug.LogWarning("[DeckManagementLauncher] La gestión de mazo ya está abierta.");
                return;
            }

            PendingPick = pick;
            Launch(null, onClosed);
        }

        /// <summary>
        /// Cierra <c>GestionMazo</c> y devuelve el control a la escena llamante en el mismo momento y posición.
        /// </summary>
        public static void Close()
        {
            if (!IsActive || _instance == null)
            {
                Debug.LogWarning("[DeckManagementLauncher] No hay ninguna escena previa a la que volver (¿abriste GestionMazo directamente?).");
                return;
            }

            _instance.StartCoroutine(_instance.CloseRoutine());
        }

        private IEnumerator LaunchRoutine(ParticipantDeckConfig mazoUsuario, Action onClosed)
        {
            if (_isTransitioning) yield break;
            _isTransitioning = true;
            IsActive = true;
            PendingDeck = mazoUsuario;
            _onClosed = onClosed;

            _previousActiveScene = SceneManager.GetActiveScene();

            FreezeBackgroundScenes();

            Scene deckScene = SceneManager.GetSceneByName(SCENE_NAME);
            if (!deckScene.isLoaded)
            {
                AsyncOperation loadOp = SceneManager.LoadSceneAsync(SCENE_NAME, LoadSceneMode.Additive);
                if (loadOp == null)
                {
                    Debug.LogError($"[DeckManagementLauncher] No se pudo cargar la escena '{SCENE_NAME}'. Verifica que esté añadida en Build Settings.");
                    RestoreBackgroundScenes();
                    PendingDeck = null;
                    IsActive = false;
                    _isTransitioning = false;
                    Action failedCallback = _onClosed;
                    _onClosed = null;
                    failedCallback?.Invoke();
                    yield break;
                }

                while (!loadOp.isDone)
                {
                    yield return null;
                }

                deckScene = SceneManager.GetSceneByName(SCENE_NAME);
            }

            if (deckScene.IsValid() && deckScene.isLoaded)
            {
                SceneManager.SetActiveScene(deckScene);
            }

            _isTransitioning = false;
        }

        private IEnumerator CloseRoutine()
        {
            if (_isTransitioning) yield break;
            _isTransitioning = true;

            Scene deckScene = SceneManager.GetSceneByName(SCENE_NAME);
            if (deckScene.IsValid() && deckScene.isLoaded && SceneManager.sceneCount > 1)
            {
                AsyncOperation unloadOp = SceneManager.UnloadSceneAsync(deckScene);
                if (unloadOp != null)
                {
                    while (!unloadOp.isDone)
                    {
                        yield return null;
                    }
                }
            }

            if (_previousActiveScene.IsValid() && _previousActiveScene.isLoaded)
            {
                SceneManager.SetActiveScene(_previousActiveScene);
            }

            RestoreBackgroundScenes();

            PendingDeck = null;
            PendingPick = null;
            ClosedFrame = Time.frameCount;
            IsActive = false;
            _isTransitioning = false;

            Action callback = _onClosed;
            _onClosed = null;
            try
            {
                callback?.Invoke();
            }
            catch (Exception e)
            {
                Debug.LogException(e, this);
            }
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

            var listeners = FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < listeners.Length; i++)
            {
                AudioListener listener = listeners[i];
                if (listener != null && listener.enabled && listener.gameObject.scene.name != SCENE_NAME)
                {
                    listener.enabled = false;
                    _disabledAudioListeners.Add(listener);
                }
            }

            var audioSources = FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < audioSources.Length; i++)
            {
                AudioSource source = audioSources[i];
                if (source != null && source.isPlaying && source.gameObject.scene.name != SCENE_NAME && !SfxPlayer.Owns(source))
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
