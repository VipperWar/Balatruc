using UnityEngine;

namespace Balatruc.Presentation.Audio
{
    /// <summary>
    /// Qué música suena en cada parte del juego y qué pasos tiene el niño. Vive en Resources/AudioLibrary.asset:
    /// para cambiar una pista basta arrastrar otro clip aquí. La usan MusicPlayer y ChibiFootsteps.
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

        [Tooltip("Segundos del fundido entre dos pistas.")]
        [Min(0f)] public float crossfade = 1.5f;

        [Header("Pasos del niño (uno al azar por pisada)")]
        [Tooltip("Dentro de casa: la habitación del menú (Audio/SFX/Casa).")]
        public AudioClip[] indoorSteps = System.Array.Empty<AudioClip>();

        [Tooltip("Suelo de madera: el mapa y el sueño (Audio/SFX/Madera).")]
        public AudioClip[] woodSteps = System.Array.Empty<AudioClip>();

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
