using System;
using System.Collections.Generic;
using Balatruc.Core.Cards;

namespace Balatruc.Data
{
    /// <summary>
    /// La partida de Truc en curso, vista desde los objetos: lo que los acompañantes (GDD 9.4) pueden leer y pedir
    /// dentro del duelo. La da IItemContext.CurrentDuel (null fuera de un duelo). La implementa la mesa de Truc
    /// (Combat/DuelCompanionSession), así los efectos no dependen de la escena PartidaCartas.
    /// </summary>
    public interface IDuelSession
    {
        /// <summary>
        /// Ventana válida para intervenir (GDD 9.4): hay una mano en juego y le toca decidir al jugador (jugar carta o
        /// responder a una apuesta), sin animaciones de reparto ni turno del rival en marcha.
        /// </summary>
        bool PlayerCanAct { get; }

        int PlayerScore { get; }
        int RivalScore { get; }
        int TargetScore { get; }

        /// <summary>Cartas que le quedan al jugador en esta mano (sin las ya jugadas).</summary>
        IReadOnlyList<CardModel> PlayerHand { get; }

        /// <summary>
        /// Cartas que le quedan al rival en esta mano. Solo para objetos: la IA nunca mira las del jugador (GDD 5.3).
        /// </summary>
        IReadOnlyList<CardModel> RivalHand { get; }

        /// <summary>¿Se puede apartar ahora una carta del jugador (SetAsideCardForNextHand)? Le toca jugar carta y no hay ya una apartada.</summary>
        bool CanSetAsideCard { get; }

        /// <summary>
        /// Aparta la carta <paramref name="playerHandIndex"/> (índice de PlayerHand): en su lugar el jugador roba otra
        /// del mazo, y la apartada vuelve en el próximo reparto en lugar de una de las robadas. false si no se puede.
        /// </summary>
        bool SetAsideCardForNextHand(int playerHandIndex);

        /// <summary>Muestra un mensaje en la mesa unos segundos (lo que dice el acompañante).</summary>
        void Announce(string message);

        /// <summary>
        /// Pide al jugador que elija una de <paramref name="cards"/>. <paramref name="onChosen"/> recibe su índice, o
        /// -1 si cancela. Mientras elige, la partida espera.
        /// </summary>
        void ChooseCard(string prompt, IReadOnlyList<CardModel> cards, Action<int> onChosen);
    }
}
