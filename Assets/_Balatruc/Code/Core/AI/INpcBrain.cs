using Balatruc.Core.Cards;
using Balatruc.Core.Truc;

namespace Balatruc.Core.AI
{
    /// <summary>
    /// Decide la siguiente PlayerAction del NPC a partir de la información que puede ver.
    /// </summary>
    public interface INpcBrain
    {
        PlayerAction Decide(TrucHand hand, CardModel opponentPlayedCardInTrick = null);
    }
}
