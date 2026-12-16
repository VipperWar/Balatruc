using Balatruc.Run;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Balatruc.Presentation.Audio
{
    /// <summary>
    /// Música del juego. Se crea sola al arrancar (si existe Resources/AudioLibrary) y sobrevive a los cambios de
    /// escena. Elige la pista según las escenas cargadas, de más a menos prioridad: combate (Combat o PartidaCartas,
    /// que van encima del mapa), tutorial (Tutorial*), menú (MainMenu) y exploración (Map). Si no hay ninguna de
    /// esas, sigue la que sonaba. Cambia de pista con un fundido cruzado, y el volumen es el general por el de la
    /// música (GameplaySettings) por el de normalización de cada pista (AudioLibrary), al momento. Los fundidos usan el tiempo real: siguen con el juego en pausa.
    /// </summary>
    public sealed class MusicPlayer : MonoBehaviour
    {
        private static MusicPlayer instance;

        private AudioLibrary library;
        private AudioSource current, previous;
        // 0 → 1 mientras entra la pista nueva (la anterior sale a la vez).
        private float fade = 1f;

        /// <summary>La pista que suena ahora (null si ninguna).</summary>
        public static AudioClip CurrentClip => instance != null && instance.current != null ? instance.current.clip : null;

        /// <summary>Indica si el AudioSource pertenece a MusicPlayer (para que los launchers aditivos no lo pausen).</summary>
        public static bool Owns(AudioSource source)
        {
            return instance != null && source != null && source.gameObject == instance.gameObject;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (instance != null || AudioLibrary.Instance == null) return;
            var go = new GameObject("~MusicPlayer");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<MusicPlayer>();
        }

        private void Awake()
        {
            library = AudioLibrary.Instance;
            current = NewSource();
            previous = NewSource();
        }

        private AudioSource NewSource()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.priority = 0; // la música no se corta aunque haya muchos sonidos
            source.volume = 0f;
            return source;
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
            ChooseTrack();
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => ChooseTrack();

        // Al descargar Combat se vuelve a la del mapa (sceneUnloaded llega con la escena aún en la lista).
        private void OnSceneUnloaded(Scene scene) => ChooseTrack(ignore: scene);

        private void ChooseTrack(Scene ignore = default)
        {
            if (library == null) return;
            bool reward = false, combat = false, tutorial = false, menu = false, map = false;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded || scene == ignore) continue;
                string name = scene.name;
                if (name == "Recompensa") reward = true;
                else if (name == "Combat" || name == "PartidaCartas" || name == "PartidaCartasTutorial" || name == "Sandbox_Combat") combat = true;
                else if (name.StartsWith("Tutorial")) tutorial = true;
                else if (name == "MainMenu") menu = true;
                else if (name == "Map" || name == "Sandbox_Map") map = true;
            }

            AudioClip clip = reward && library.rewardMusic != null ? library.rewardMusic
                           : combat ? library.combatMusic
                           : tutorial ? library.tutorialMusic
                           : menu ? library.menuMusic
                           : map ? library.explorationMusic
                           : null;
            if (clip != null) Play(clip);
        }

        private void Play(AudioClip clip)
        {
            if (current.clip == clip) return;
            // La que sonaba pasa a salir; la nueva entra desde cero.
            (current, previous) = (previous, current);
            current.clip = clip;
            current.volume = 0f;
            current.Play();
            fade = library.crossfade > 0f ? 0f : 1f;
            ApplyVolume();
        }

        private void Update()
        {
            if (fade < 1f)
            {
                fade = Mathf.Min(1f, fade + Time.unscaledDeltaTime / Mathf.Max(0.01f, library.crossfade));
                if (fade >= 1f) previous.Stop();
            }
            ApplyVolume();
        }

        private void ApplyVolume()
        {
            // Cada pista lleva además su volumen de normalización (AudioLibrary), para que todas suenen igual.
            float volume = GameplaySettings.MasterVolume * GameplaySettings.MusicVolume;
            current.volume = volume * library.MusicVolumeOf(current.clip) * fade;
            previous.volume = previous.isPlaying ? volume * library.MusicVolumeOf(previous.clip) * (1f - fade) : 0f;
        }
    }
}
