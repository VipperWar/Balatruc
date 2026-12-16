using System;
using CraftCards;

namespace Balatruc.Deck
{
    /// <summary>
    /// Elección de una carta del mazo activo en la gestión de mazo (DeckManagementLauncher.LaunchToPick), como la del
    /// Rotulador permanente. La gestión de mazo pone el aviso, deja pulsar solo las cartas que admite
    /// <see cref="CanPick"/> y llama a <see cref="Choose"/> con la pulsada; Choose avisa con true si la elección ha
    /// terminado (y la gestión se cierra) o con false para elegir otra.
    /// </summary>
    public sealed class DeckCardPick
    {
        /// <summary>Aviso arriba de la pantalla mientras se elige.</summary>
        public string Prompt = "";

        /// <summary>Aviso si ninguna carta del mazo se puede elegir (entonces se sale sin más).</summary>
        public string NothingToPick = "";

        /// <summary>Al terminar, antes de cerrarse sola.</summary>
        public string Done = "";

        /// <summary>Pregunta al salir sin elegir («Si sales, pierdes...»), con sus dos botones.</summary>
        public string ExitWarning = "";
        public string ExitYes = "Salir";
        public string ExitNo = "Seguir eligiendo";

        /// <summary>Qué cartas del mazo se pueden elegir.</summary>
        public Func<CardData, bool> CanPick = _ => true;

        /// <summary>Carta pulsada y su posición en el mazo; el tercer parámetro avisa de si ha terminado.</summary>
        public Action<CardData, int, Action<bool>> Choose;

        /// <summary>Se sale sin elegir (después de confirmarlo).</summary>
        public Action Abandoned;
    }
}
