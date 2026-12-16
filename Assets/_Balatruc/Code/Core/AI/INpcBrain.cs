using Balatruc.Core.Cards;
using Balatruc.Core.Truc;

namespace Balatruc.Core.AI
{
    /// <summary>
    /// Decide la siguiente PlayerAction del NPC a partir de la información observable del combate.
    /// </summary>
    public interface INpcBrain
    {
        NpcPersonality Personality { get; }

        PlayerAction Decide(NpcDecisionContext context);

        /// <summary>Registra una carta jugada públicamente en la mesa (para conteo de cartas y lectura del rival).</summary>
        void ObserveCardPlayed(int side, CardModel card);

        /// <summary>Registra el cierre de una mano (solo información pública ya revelada) para memoria intra-combate.</summary>
        void ObserveHandFinished(TrucHand finishedHand);
    }
}
