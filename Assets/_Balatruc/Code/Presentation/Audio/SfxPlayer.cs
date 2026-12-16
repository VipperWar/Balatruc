using Balatruc.Run;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Balatruc.Presentation.Audio
{
    /// <summary>
    /// Reproductor centralizado de efectos de sonido 2D (cartas, interfaz y resultados de partida).
    /// Sobrevive a los cambios y descargas de escena para que las fanfarrias de fin de partida o el clic de «Salir»
    /// no se corten al volver al mapa. Usa un pequeño pool de AudioSource para variar el tono (pitch) de cada carta
    /// sin alterar otros efectos que estén sonando a la vez. Respeta siempre MasterVolume × SfxVolume.
    /// </summary>
    public sealed class SfxPlayer : MonoBehaviour
    {
        private const int PoolSize = 6;

        private static SfxPlayer instance;

        private AudioSource[] pool;
        private int nextIndex;
        private AudioListener fallbackListener;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        private static SfxPlayer EnsureInstance()
        {
            if (!Application.isPlaying) return null;
            if (instance != null) return instance;

            var go = new GameObject("~SfxPlayer");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<SfxPlayer>();
            return instance;
        }

        private void Awake()
        {
            pool = new AudioSource[PoolSize];
            for (int i = 0; i < PoolSize; i++)
            {
                var source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = false;
                source.spatialBlend = 0f;
                source.priority = 64;
                pool[i] = source;
            }
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneChanged;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
            SyncFallbackListener();
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneChanged;
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
        }

        private void OnSceneChanged(Scene _, LoadSceneMode __) => SyncFallbackListener();
        private void OnSceneUnloaded(Scene _) => SyncFallbackListener();

        /// <summary>Indica si el AudioSource pertenece a SfxPlayer (para que DeckManagementLauncher no lo pause).</summary>
        public static bool Owns(AudioSource source)
        {
            return instance != null && source != null && source.gameObject == instance.gameObject;
        }

        /// <summary>Reproduce un efecto 2D con el volumen de Opciones (Master × SFX) y tono opcional.</summary>
        public static void Play(AudioClip clip, float baseVolume = 1f, float pitch = 1f, float pitchJitter = 0f)
        {
            if (!Application.isPlaying || clip == null) return;

            float volume = Mathf.Clamp01(baseVolume * GameplaySettings.MasterVolume * GameplaySettings.SfxVolume);
            if (volume <= 0.0001f) return;

            var player = EnsureInstance();
            if (player == null) return;

            player.PlayInternal(clip, volume, pitch, pitchJitter);
        }

        public static void PlayButtonClick()
        {
            var lib = AudioLibrary.Instance;
            if (lib == null) return;
            Play(lib.buttonClick, lib.buttonClickVolume, pitch: 1f, pitchJitter: 0.02f);
        }

        public static void PlayCardShuffle()
        {
            var lib = AudioLibrary.Instance;
            if (lib == null) return;
            Play(lib.cardShuffle, lib.cardShuffleVolume, pitch: 1f, pitchJitter: 0.03f);
        }

        public static void PlayDealCard(float pitch = 1f, float pitchJitter = 0.04f)
        {
            var lib = AudioLibrary.Instance;
            if (lib == null) return;
            Play(lib.dealCard, lib.dealCardVolume, pitch, pitchJitter);
        }

        public static void PlayTossCard(float pitch = 1f, float pitchJitter = 0.05f, float volumeScale = 1f)
        {
            var lib = AudioLibrary.Instance;
            if (lib == null) return;
            Play(lib.tossCard, lib.tossCardVolume * volumeScale, pitch, pitchJitter);
        }

        public static void PlayHandVictory()
        {
            var lib = AudioLibrary.Instance;
            if (lib == null) return;
            Play(lib.handVictory, lib.handVictoryVolume);
        }

        public static void PlayHandDefeat()
        {
            var lib = AudioLibrary.Instance;
            if (lib == null) return;
            Play(lib.handDefeat, lib.handDefeatVolume);
        }

        public static void PlayMatchVictory()
        {
            var lib = AudioLibrary.Instance;
            if (lib == null) return;
            Play(lib.matchVictory, lib.matchVictoryVolume);
        }

        public static void PlayMatchDefeat()
        {
            var lib = AudioLibrary.Instance;
            if (lib == null) return;
            Play(lib.matchDefeat, lib.matchDefeatVolume);
        }

        private void PlayInternal(AudioClip clip, float volume, float pitch, float pitchJitter)
        {
            SyncFallbackListener();

            AudioSource source = PickSource();
            float finalPitch = pitch + (pitchJitter > 0f ? Random.Range(-pitchJitter, pitchJitter) : 0f);
            source.pitch = Mathf.Clamp(finalPitch, 0.5f, 2f);
            source.volume = volume;
            source.clip = clip;
            source.Play();
        }

        private AudioSource PickSource()
        {
            for (int i = 0; i < pool.Length; i++)
            {
                int idx = (nextIndex + i) % pool.Length;
                if (!pool[idx].isPlaying)
                {
                    nextIndex = (idx + 1) % pool.Length;
                    return pool[idx];
                }
            }

            AudioSource recycled = pool[nextIndex];
            nextIndex = (nextIndex + 1) % pool.Length;
            recycled.Stop();
            return recycled;
        }

        // Si se abre PartidaCartas o PartidaCartasTutorial suelta en el Editor (sin escena de mapa debajo),
        // no hay ningún AudioListener activo; añadimos uno de respaldo y lo apagamos en cuanto exista uno real.
        private void SyncFallbackListener()
        {
            var listeners = FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            bool hasExternalActive = false;
            for (int i = 0; i < listeners.Length; i++)
            {
                var listener = listeners[i];
                if (listener != null && listener != fallbackListener && listener.enabled && listener.gameObject.activeInHierarchy)
                {
                    hasExternalActive = true;
                    break;
                }
            }

            if (hasExternalActive)
            {
                if (fallbackListener != null && fallbackListener.enabled)
                {
                    fallbackListener.enabled = false;
                }
            }
            else
            {
                if (fallbackListener == null)
                {
                    fallbackListener = gameObject.AddComponent<AudioListener>();
                }
                fallbackListener.enabled = true;
            }
        }
    }
}
