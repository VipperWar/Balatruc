using UnityEngine;

namespace Balatruc.Presentation.Hud
{
    /// <summary>
    /// Orden de las capas de interfaz (sortingOrder de cada Canvas) y estado compartido de los paneles modales.
    ///   · HUD 50–60 · aviso del tutorial y mapa 250 · pausa 300 · diálogo 400 · despertar 450 · fundido 500.
    ///   · Opciones va por encima de todo (Options) y sus diálogos, por encima de Opciones (OptionsDialog).
    /// Secuencias que no se pueden interrumpir (el despertar del tutorial y, cuando exista, la resolución de una baza):
    /// mientras haya alguna, no se abre la pausa ni, por tanto, Opciones. Se marcan con BeginSequence / EndSequence.
    /// </summary>
    public static class UiLayers
    {
        public const int Dialog = 400;
        public const int Options = 30000;
        public const int OptionsDialog = Options + 10;

        private static int sequences;

        /// <summary>Hay un panel de Opciones abierto (solo puede haber uno).</summary>
        public static bool OptionsOpen { get; set; }

        /// <summary>Hay una secuencia en curso que no se puede interrumpir con la pausa ni con Opciones.</summary>
        public static bool InSequence => sequences > 0;

        public static void BeginSequence() => sequences++;

        public static void EndSequence() => sequences = Mathf.Max(0, sequences - 1);

        // Enter Play Mode sin domain reload: los estáticos sobreviven entre Play y Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            sequences = 0;
            OptionsOpen = false;
        }
    }
}
