using System;
using System.Collections;
using System.Collections.Generic;
using Balatruc.Core.AI;
using Balatruc.Deck;
using Balatruc.Presentation.Hud;
using Balatruc.Presentation.Vfx;
using Balatruc.Rewards;
using Balatruc.Run;
using CraftCards;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Balatruc.Combat
{
    /// <summary>
    /// Servicio encargado de lanzar la escena <c>PartidaCartas</c> de forma aditiva encima de las escenas
    /// de mazmorra (<c>Map</c>, <c>Sandbox_Map</c>, <c>Tutorial</c>), pasarle los mazos (incluyendo los reyes)
    /// de ambos participantes (usuario y rival) con fallback automático a la baraja española si no se especifican,
    /// y al terminar la partida descargar <c>PartidaCartas</c>, volver a la mazmorra y devolver el resultado
    /// (<c>true</c> = Victoria, <c>false</c> = Derrota).
    /// Depuración (solo en el editor y en builds de desarrollo, GameplaySettings.DebugToolsAvailable): con
    /// GameplaySettings.DebugAutoWinDuels los duelos se ganan al instante sin cargar la partida, y durante una partida
    /// F9 la gana.
    /// </summary>
    public sealed class PartidaCartasLauncher : MonoBehaviour
    {
        public const string SCENE_NAME = "PartidaCartas";
        public const string TUTORIAL_SCENE_NAME = "PartidaCartasTutorial";

        /// <summary>Tecla de depuración que gana la partida en curso.</summary>
        public const Key DebugWinKey = Key.F9;

        private static PartidaCartasLauncher _instance;
        private string _activeSceneName = SCENE_NAME;

        /// <summary>Configuración pendiente que consume <see cref="PartidaCartasManager"/> al arrancar la escena.</summary>
        public static PartidaCartasSetup PendingSetup { get; private set; }

        /// <summary>Indica si actualmente hay una partida de cartas activa o cargándose sobre la mazmorra.</summary>
        public static bool IsActive { get; private set; }

        /// <summary>La partida se está cargando o cerrando (incluido el anuncio final).</summary>
        public static bool IsTransitioning => _instance != null && _instance._isTransitioning;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _instance = null;
            PendingSetup = null;
            IsActive = false;
        }

        private readonly List<Camera> _disabledCameras = new List<Camera>();
        private readonly List<AudioListener> _disabledAudioListeners = new List<AudioListener>();
        private readonly List<EventSystem> _disabledEventSystems = new List<EventSystem>();
        private readonly List<Canvas> _disabledOverlayCanvases = new List<Canvas>();
        private readonly List<Renderer> _disabledRenderers = new List<Renderer>();
        private readonly List<(ObjectOutline outline, bool wasVisible)> _hiddenOutlines = new List<(ObjectOutline, bool)>();
        private Scene _previousActiveScene;
        private bool _isTransitioning;

        private static PartidaCartasLauncher EnsureInstance()
        {
            if (_instance != null) return _instance;

            var go = new GameObject("[PartidaCartasLauncher]");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<PartidaCartasLauncher>();
            return _instance;
        }

        /// <summary>
        /// Lanza la escena <c>PartidaCartas</c> con los mazos y reyes opcionales del jugador y del rival.
        /// Si alguno no se especifica (o sus listas están vacías), <see cref="PartidaCartasManager"/> usa la baraja española.
        /// Al acabar la partida vuelve a la mazmorra e invoca <paramref name="onPartidaTerminada"/> con <c>true</c> (Victoria) o <c>false</c> (Derrota).
        /// </summary>
        public static void Launch(
            ParticipantDeckConfig mazoJugador,
            ParticipantDeckConfig mazoRival,
            Action<bool> onPartidaTerminada,
            NpcPersonality personalidadRival = null,
            int? semillaIA = null)
        {
            Launch(new PartidaCartasSetup(mazoJugador, mazoRival, onPartidaTerminada, personalidadRival, semillaIA));
        }

        /// <summary>
        /// Sobrecarga directa pasando listas de cartas y reyes de ambos participantes.
        /// </summary>
        public static void Launch(
            IEnumerable<CardData> cartasJugador,
            IEnumerable<CardData> reyesJugador,
            IEnumerable<CardData> cartasRival,
            IEnumerable<CardData> reyesRival,
            Action<bool> onPartidaTerminada)
        {
            var configJugador = new ParticipantDeckConfig(cartasJugador, reyesJugador);
            var configRival = new ParticipantDeckConfig(cartasRival, reyesRival);
            Launch(new PartidaCartasSetup(configJugador, configRival, onPartidaTerminada));
        }

        /// <summary>
        /// Lanza la escena <c>PartidaCartas</c> con la configuración <paramref name="setup"/>.
        /// </summary>
        public static void Launch(PartidaCartasSetup setup)
        {
            LaunchScene(SCENE_NAME, setup ?? new PartidaCartasSetup());
        }

        /// <summary>
        /// Lanza la escena de partida tutorial guionizada (<c>PartidaCartasTutorial</c>) de forma aditiva.
        /// Sin mazos en el setup: el guion reparte sus propias manos. Con <paramref name="recompensaVictoria"/>, al ganar
        /// pasa a <c>Recompensa</c> como cualquier otro duelo.
        /// </summary>
        public static void LaunchTutorial(Action<bool> onPartidaTerminada = null, RewardSetup recompensaVictoria = null)
        {
            LaunchScene(TUTORIAL_SCENE_NAME, new PartidaCartasSetup(onPartidaTerminada: onPartidaTerminada)
            {
                RecompensaVictoria = recompensaVictoria
            });
        }

        private static void LaunchScene(string sceneName, PartidaCartasSetup setup)
        {
            if (IsActive)
            {
                Debug.LogWarning("[PartidaCartasLauncher] Ya hay una partida de cartas en curso.");
                return;
            }

            var launcher = EnsureInstance();
            launcher._activeSceneName = string.IsNullOrEmpty(sceneName) ? SCENE_NAME : sceneName;
            if (GameplaySettings.DebugAutoWinDuels)
            {
                launcher.StartCoroutine(launcher.DebugWinRoutine(setup));
                return;
            }
            launcher.StartCoroutine(launcher.LaunchRoutine(setup ?? new PartidaCartasSetup()));
        }

        /// <summary>
        /// Depuración: victoria sin jugar. Espera un fotograma (como una partida de verdad, el resultado no llega dentro
        /// de Launch) y mientras tanto cuenta como partida activa, para que no se lance otra.
        /// </summary>
        private IEnumerator DebugWinRoutine(PartidaCartasSetup setup)
        {
            IsActive = true;
            yield return null;
            IsActive = false;
            Debug.Log("[PartidaCartasLauncher] Depuración: duelo ganado sin jugar (Opciones > Jugabilidad).");

            if (setup?.RecompensaVictoria != null)
            {
                RewardSetup reward = setup.RecompensaVictoria;
                Action<IReadOnlyList<CardData>> originalOnCompleted = reward.OnCompleted;
                reward.OnCompleted = cards =>
                {
                    try { originalOnCompleted?.Invoke(cards); }
                    catch (Exception e) { Debug.LogException(e, this); }

                    try { setup.OnPartidaTerminada?.Invoke(true); }
                    catch (Exception e) { Debug.LogException(e, this); }
                };
                RewardSceneLauncher.Launch(reward);
                yield break;
            }

            try
            {
                setup?.OnPartidaTerminada?.Invoke(true);
            }
            catch (Exception e)
            {
                Debug.LogException(e, this);
            }
        }

        // Depuración: F9 gana la partida en curso (una vez cargada; no durante la carga ni la salida).
        private void Update()
        {
            if (Time.timeScale == 0f || !IsActive || _isTransitioning || PendingSetup == null || !GameplaySettings.DebugToolsAvailable || UiLayers.OptionsOpen) return;
            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard[DebugWinKey].wasPressedThisFrame) return;
            Debug.Log($"[PartidaCartasLauncher] Depuración: partida ganada con {DebugWinKey}.");
            CompleteMatch(true, 0.3f);
        }

        /// <summary>
        /// Notifica desde <see cref="PartidaCartasManager"/> que la partida ha finalizado,
        /// espera unos instantes para que el jugador lea el anuncio de Victoria/Derrota,
        /// descarga <c>PartidaCartas</c>, restaura la mazmorra y devuelve el resultado.
        /// Si la partida fue victoria y tiene <see cref="PartidaCartasSetup.RecompensaVictoria"/>,
        /// pasa directamente a <c>Recompensa</c> y vuelve a la escena origen al terminar.
        /// </summary>
        public static void CompleteMatch(bool victoriaJugador, float delayBeforeUnload = 2.0f)
        {
            if (!IsActive || _instance == null)
                return;

            _instance.StartCoroutine(_instance.CompleteRoutine(victoriaJugador, delayBeforeUnload, rewardOverride: null));
        }

        /// <summary>
        /// Permite relevar directamente una partida activa hacia <c>Recompensa</c> (descargando <c>PartidaCartas</c>
        /// y devolviendo el control a la escena que inició la partida al terminar la recompensa).
        /// </summary>
        internal static void HandoffToReward(RewardSetup rewardSetup)
        {
            if (!IsActive || _instance == null)
            {
                RewardSceneLauncher.Launch(rewardSetup);
                return;
            }

            _instance.StartCoroutine(_instance.CompleteRoutine(victoriaJugador: true, delayBeforeUnload: 0f, rewardOverride: rewardSetup));
        }

        private IEnumerator LaunchRoutine(PartidaCartasSetup setup)
        {
            if (_isTransitioning) yield break;
            _isTransitioning = true;
            IsActive = true;

            // Resolver el mazo activo del jugador desde PlayerCardCollection para reflejar siempre
            // los cambios realizados en GestionMazo sin mutar el ParticipantDeckConfig del llamante.
            ParticipantDeckConfig resolvedPlayerDeck = ResolvePlayerDeck(setup?.MazoJugador);
            PendingSetup = new PartidaCartasSetup(
                resolvedPlayerDeck,
                setup?.MazoRival,
                setup?.OnPartidaTerminada,
                setup?.PersonalidadRival,
                setup?.SemillaIA)
            {
                PuntosInicialesJugador = setup?.PuntosInicialesJugador ?? 0,
                PuntosInicialesRival = setup?.PuntosInicialesRival ?? 0,
                CartasPintadasJugador = setup?.CartasPintadasJugador,
                RecompensaVictoria = setup?.RecompensaVictoria
            };

            _previousActiveScene = SceneManager.GetActiveScene();

            // Desactivar cámaras, EventSystems, HUDs y objetos 3D de exploración de la mazmorra mientras se carga y se juega
            // PartidaCartas (los AudioListeners, después de cargarla: ver SuspendBackgroundListeners)
            SuspendBackgroundScenes();

            Scene partidaScene = SceneManager.GetSceneByName(_activeSceneName);
            if (!partidaScene.isLoaded)
            {
                AsyncOperation loadOp = SceneManager.LoadSceneAsync(_activeSceneName, LoadSceneMode.Additive);
                if (loadOp == null)
                {
                    Debug.LogError($"[PartidaCartasLauncher] No se pudo cargar la escena '{_activeSceneName}'. Verifica que esté en Build Settings.");
                    RestoreBackgroundScenes();
                    PendingSetup = null;
                    IsActive = false;
                    _isTransitioning = false;
                    setup?.OnPartidaTerminada?.Invoke(false);
                    yield break;
                }

                while (!loadOp.isDone)
                {
                    yield return null;
                }

                partidaScene = SceneManager.GetSceneByName(_activeSceneName);
            }

            if (partidaScene.IsValid() && partidaScene.isLoaded)
            {
                SceneManager.SetActiveScene(partidaScene);
                SuspendBackgroundListeners(partidaScene);
            }

            _isTransitioning = false;
        }

        // Salir sin resolver el duelo ni disparar recompensas o la secuencia de derrota.
        public static void ExitForAbandon(Action afterUnload)
        {
            if (!IsActive || _instance == null || IsTransitioning) return;
            _instance.StartCoroutine(_instance.CompleteRoutine(false, 0f, null, afterUnload));
        }

        private IEnumerator CompleteRoutine(bool victoriaJugador, float delayBeforeUnload, RewardSetup rewardOverride, Action onAbandon = null)
        {
            if (_isTransitioning) yield break;
            _isTransitioning = true;

            if (delayBeforeUnload > 0f)
            {
                yield return new WaitForSecondsRealtime(delayBeforeUnload);
            }

            PartidaCartasSetup completedSetup = PendingSetup;
            PendingSetup = null;

            RewardSetup victoryReward = rewardOverride ?? (victoriaJugador ? completedSetup?.RecompensaVictoria : null);

            Scene partidaScene = SceneManager.GetSceneByName(_activeSceneName);
            if (partidaScene.IsValid() && partidaScene.isLoaded)
            {
                // Solo descargamos si hay otra escena cargada (p. ej. la mazmorra)
                if (SceneManager.sceneCount > 1)
                {
                    AsyncOperation unloadOp = SceneManager.UnloadSceneAsync(partidaScene);
                    if (unloadOp != null)
                    {
                        while (!unloadOp.isDone)
                        {
                            yield return null;
                        }
                    }
                }
            }

            // Relevo directo a Recompensa: la escena origen sigue oculta hasta que el jugador termine la recompensa.
            if (victoryReward != null)
            {
                Scene originScene = _previousActiveScene;
                RewardSceneLauncher.LaunchFromMatchHandoff(victoryReward, originScene, () =>
                {
                    RestoreBackgroundScenes();
                    if (originScene.IsValid() && originScene.isLoaded)
                    {
                        SceneManager.SetActiveScene(originScene);
                    }

                    IsActive = false;
                    _isTransitioning = false;

                    try
                    {
                        completedSetup?.OnPartidaTerminada?.Invoke(victoriaJugador);
                    }
                    catch (Exception e)
                    {
                        Debug.LogException(e, this);
                    }
                });
                yield break;
            }

            RestoreBackgroundScenes();

            if (_previousActiveScene.IsValid() && _previousActiveScene.isLoaded)
            {
                SceneManager.SetActiveScene(_previousActiveScene);
            }

            IsActive = false;
            _isTransitioning = false;

            try
            {
                if (onAbandon != null) onAbandon();
                else completedSetup?.OnPartidaTerminada?.Invoke(victoriaJugador);
            }
            catch (Exception e)
            {
                Debug.LogException(e, this);
            }
        }

        private static ParticipantDeckConfig ResolvePlayerDeck(ParticipantDeckConfig requestedDeck)
        {
            bool hasExplicitCards = requestedDeck != null && requestedDeck.TieneCartasPersonalizadas;
            bool hasExplicitKings = requestedDeck != null && requestedDeck.TieneReyesPersonalizados;
            if (hasExplicitCards && hasExplicitKings)
            {
                return requestedDeck;
            }

            ParticipantDeckConfig savedPlayerDeck = PlayerCardCollection.GetActiveDeckConfig();
            if (savedPlayerDeck == null)
            {
                return requestedDeck;
            }

            return new ParticipantDeckConfig(
                hasExplicitCards ? requestedDeck.cartas : savedPlayerDeck.cartas,
                hasExplicitKings ? requestedDeck.reyes : savedPlayerDeck.reyes);
        }

        private void SuspendBackgroundScenes()
        {
            _disabledCameras.Clear();
            _disabledAudioListeners.Clear();
            _disabledEventSystems.Clear();
            _disabledOverlayCanvases.Clear();
            _disabledRenderers.Clear();
            _hiddenOutlines.Clear();

            var cameras = FindObjectsByType<Camera>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < cameras.Length; i++)
            {
                Camera cam = cameras[i];
                if (cam != null && cam.enabled && cam.gameObject.scene.name != _activeSceneName)
                {
                    cam.enabled = false;
                    _disabledCameras.Add(cam);
                }
            }

            var eventSystems = FindObjectsByType<EventSystem>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < eventSystems.Length; i++)
            {
                EventSystem es = eventSystems[i];
                if (es != null && es.enabled && es.gameObject.scene.name != _activeSceneName)
                {
                    es.enabled = false;
                    _disabledEventSystems.Add(es);
                }
            }

            var canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < canvases.Length; i++)
            {
                Canvas canvas = canvases[i];
                if (canvas != null && canvas.enabled && canvas.isRootCanvas && canvas.gameObject.scene.name != _activeSceneName)
                {
                    canvas.enabled = false;
                    _disabledOverlayCanvases.Add(canvas);
                }
            }

            // La cámara de la partida pinta todas las capas: lo que quede entre ella y la mesa la taparía.
            var outlines = FindObjectsByType<ObjectOutline>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < outlines.Length; i++)
            {
                ObjectOutline outline = outlines[i];
                if (outline != null && outline.gameObject.scene.name != _activeSceneName)
                {
                    _hiddenOutlines.Add((outline, outline.Visible));
                    outline.Visible = false;
                }
            }

            var renderers = FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r != null && r.enabled && r.gameObject.scene.name != _activeSceneName)
                {
                    r.enabled = false;
                    _disabledRenderers.Add(r);
                }
            }
        }

        // Los AudioListener de fondo solo se apagan si PartidaCartas trae uno propio: hoy no lo tiene y, sin
        // ninguno, no se oía nada (ni la música de combate de MusicPlayer). Con uno propio, se evita tener dos.
        private void SuspendBackgroundListeners(Scene partidaScene)
        {
            var listeners = FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            bool partidaHasListener = false;
            for (int i = 0; i < listeners.Length; i++)
            {
                if (listeners[i] != null && listeners[i].enabled && listeners[i].gameObject.scene == partidaScene)
                    partidaHasListener = true;
            }
            if (!partidaHasListener) return;

            for (int i = 0; i < listeners.Length; i++)
            {
                AudioListener listener = listeners[i];
                if (listener != null && listener.enabled && listener.gameObject.scene != partidaScene)
                {
                    listener.enabled = false;
                    _disabledAudioListeners.Add(listener);
                }
            }
        }

        private void RestoreBackgroundScenes()
        {
            for (int i = 0; i < _disabledCameras.Count; i++)
            {
                if (_disabledCameras[i] != null) _disabledCameras[i].enabled = true;
            }
            _disabledCameras.Clear();

            for (int i = 0; i < _disabledAudioListeners.Count; i++)
            {
                if (_disabledAudioListeners[i] != null) _disabledAudioListeners[i].enabled = true;
            }
            _disabledAudioListeners.Clear();

            for (int i = 0; i < _disabledEventSystems.Count; i++)
            {
                if (_disabledEventSystems[i] != null) _disabledEventSystems[i].enabled = true;
            }
            _disabledEventSystems.Clear();

            for (int i = 0; i < _disabledOverlayCanvases.Count; i++)
            {
                if (_disabledOverlayCanvases[i] != null) _disabledOverlayCanvases[i].enabled = true;
            }
            _disabledOverlayCanvases.Clear();

            for (int i = 0; i < _disabledRenderers.Count; i++)
            {
                if (_disabledRenderers[i] != null) _disabledRenderers[i].enabled = true;
            }
            _disabledRenderers.Clear();

            for (int i = 0; i < _hiddenOutlines.Count; i++)
            {
                if (_hiddenOutlines[i].outline != null) _hiddenOutlines[i].outline.Visible = _hiddenOutlines[i].wasVisible;
            }
            _hiddenOutlines.Clear();
        }
    }
}
