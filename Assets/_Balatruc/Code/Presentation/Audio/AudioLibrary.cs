using UnityEngine;

namespace Balatruc.Presentation.Audio
{
    /// <summary>
    /// Qué música suena en cada parte del juego, qué pasos tiene el niño y los efectos de sonido (interfaz, cartas,
    /// resultados de partida, la puerta, la sala secreta). Vive en Resources/AudioLibrary.asset:
    /// para cambiar una pista o efecto basta arrastrar otro clip aquí. La usan MusicPlayer, SfxPlayer y ChibiFootsteps.
    /// </summary>
    [CreateAssetMenu(fileName = "AudioLibrary", menuName = "Balatruc/Audio/Biblioteca de audio")]
    public sealed class AudioLibrary : ScriptableObject
    {
        /// <summary>Ruta dentro de Resources.</summary>
        public const string ResourcePath = "AudioLibrary";

        [Header("Música (en bucle)")]
        [Tooltip("Menú principal (la habitación).")]
        public AudioClip menuMusic;

        [Tooltip("Tutorial (el sueño del Truc).")]
        public AudioClip tutorialMusic;

        [Tooltip("Exploración del mapa (salas y pasillos).")]
        public AudioClip explorationMusic;

        [Tooltip("Combate (la mesa de Truc).")]
        public AudioClip combatMusic;

        [Tooltip("Pantalla de recompensa (elección de cartas y apertura de sobres).")]
        public AudioClip rewardMusic;

        [Tooltip("Segundos del fundido entre dos pistas.")]
        [Min(0f)] public float crossfade = 1.5f;

        // Volumen propio de cada pista para que todas suenen igual de fuertes (normalización sin tocar los WAV).
        // Medido en RMS: menú −17,7 dBFS, combate −20,4 y tutorial −21,0; se igualan a la del tutorial.
        // Si se cambia una pista, hay que volver a medirla y ajustar su valor aquí.
        [Header("Normalización de la música (0–1)")]
        [Tooltip("Volumen de la pista del menú. 0,68 ≈ −3,3 dB.")]
        [Range(0f, 1f)] public float menuMusicVolume = 0.68f;

        [Tooltip("Volumen de la pista del tutorial.")]
        [Range(0f, 1f)] public float tutorialMusicVolume = 1f;

        [Tooltip("Volumen de la pista de exploración.")]
        [Range(0f, 1f)] public float explorationMusicVolume = 1f;

        [Tooltip("Volumen de la pista de combate. 0,93 ≈ −0,6 dB.")]
        [Range(0f, 1f)] public float combatMusicVolume = 0.93f;

        [Tooltip("Volumen de la pista de recompensa.")]
        [Range(0f, 1f)] public float rewardMusicVolume = 0.72f;

        [Header("Pasos del niño (uno al azar por pisada)")]
        [Tooltip("Dentro de casa: la habitación del menú (Audio/SFX/Casa).")]
        public AudioClip[] indoorSteps = System.Array.Empty<AudioClip>();

        [Tooltip("Suelo de madera: el mapa y el sueño (Audio/SFX/Madera).")]
        public AudioClip[] woodSteps = System.Array.Empty<AudioClip>();

        [Header("Efectos")]
        [Tooltip("La puerta de la habitación al abrirse en la cinemática de nueva partida (NewRunCinematic).")]
        public AudioClip doorOpen;

        [Tooltip("Volumen de la puerta (antes del de Opciones).")]
        [Range(0f, 1f)] public float doorOpenVolume = 0.8f;

        [Tooltip("Al descubrir una sala secreta (Lentes de la verdad): suena cuando su pared falsa se abre. Vacío: nada.")]
        public AudioClip secretRoomDiscovered;

        [Tooltip("Volumen de la sala secreta descubierta (antes del de Opciones).")]
        [Range(0f, 1f)] public float secretRoomDiscoveredVolume = 0.8f;

        // Todos los SFX de interfaz y cartas están normalizados a ≈ −19 dBFS (RMS activo), igual que door_open y los pasos.
        [Header("Interfaz")]
        [Tooltip("Clic de botón (apuestas, salir, diálogos y tutorial).")]
        public AudioClip buttonClick;

        [Tooltip("Volumen del clic de botón (antes del de Opciones).")]
        [Range(0f, 1f)] public float buttonClickVolume = 0.75f;

        [Header("Cartas y gestión de mazo")]
        [Tooltip("Barajar el mazo al empezar partida o rebarajar la baraja.")]
        public AudioClip cardShuffle;

        [Tooltip("Volumen al barajar (antes del de Opciones).")]
        [Range(0f, 1f)] public float cardShuffleVolume = 0.8f;

        [Tooltip("Repartir una carta a la mano o abrir/cerrar desplegables en Gestión de Mazo.")]
        public AudioClip dealCard;

        [Tooltip("Volumen al repartir carta o mover desplegables (antes del de Opciones).")]
        [Range(0f, 1f)] public float dealCardVolume = 0.8f;

        [Tooltip("Lanzar una carta a la mesa, seleccionarla o confirmar un intercambio en Gestión de Mazo.")]
        public AudioClip tossCard;

        [Tooltip("Volumen al lanzar o colocar carta (antes del de Opciones).")]
        [Range(0f, 1f)] public float tossCardVolume = 0.8f;

        [Header("Resultados de partida")]
        [Tooltip("Ganar una mano (ronda).")]
        public AudioClip handVictory;

        [Tooltip("Volumen al ganar una mano (antes del de Opciones).")]
        [Range(0f, 1f)] public float handVictoryVolume = 0.8f;

        [Tooltip("Perder una mano (ronda).")]
        public AudioClip handDefeat;

        [Tooltip("Volumen al perder una mano (antes del de Opciones).")]
        [Range(0f, 1f)] public float handDefeatVolume = 0.8f;

        [Tooltip("Ganar la partida completa (15 garbanzos).")]
        public AudioClip matchVictory;

        [Tooltip("Volumen al ganar la partida (antes del de Opciones).")]
        [Range(0f, 1f)] public float matchVictoryVolume = 0.8f;

        [Tooltip("Perder la partida completa (el rival llega a 15 garbanzos).")]
        public AudioClip matchDefeat;

        [Tooltip("Volumen al perder la partida (antes del de Opciones).")]
        [Range(0f, 1f)] public float matchDefeatVolume = 0.8f;

        /// <summary>Volumen de normalización de una pista de música (1 si no es ninguna de las de arriba).</summary>
        public float MusicVolumeOf(AudioClip clip)
        {
            if (clip == null) return 1f;
            if (clip == rewardMusic) return rewardMusicVolume;
            if (clip == combatMusic) return combatMusicVolume;
            if (clip == tutorialMusic) return tutorialMusicVolume;
            if (clip == menuMusic) return menuMusicVolume;
            if (clip == explorationMusic) return explorationMusicVolume;
            return 1f;
        }

        private static AudioLibrary loaded;

        /// <summary>La biblioteca de Resources (null si falta).</summary>
        public static AudioLibrary Instance
        {
            get
            {
                if (loaded == null) loaded = Resources.Load<AudioLibrary>(ResourcePath);
                return loaded;
            }
        }
    }
}
