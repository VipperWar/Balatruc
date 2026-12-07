using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// KING_MAGNUS_CARLSEN: Rey pasivo. Al jugar de segundo en una baza, anticipa la jugada rival con +5 de fuerza contra cartas bravas.
    /// </summary>
    public sealed class MagnusCarlsenModifier : CardModifierBase
    {
        public const string CardId = "KING_MAGNUS_CARLSEN";
        public const int BonusGrandmaster = 5;

        public MagnusCarlsenModifier() : base(
            CardId,
            "Magnus Carlsen · Una jugada por delante",
            "Rey pasivo: al jugar de segundo en la baza, otorga +5 de fuerza contra cartas bravas.")
        {
        }

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrucContext context, int currentPower)
        {
            if (opponentCard != null && opponentCard.BasePower >= 80)
            {
                return currentPower + BonusGrandmaster;
            }

            return currentPower;
        }

        public override void OnTrucResolved(CardModel self, CardModel opponentCard, int selfSide, TrucContext context, ref TrucResult result)
        {
            if (opponentCard != null && opponentCard.BasePower >= 80)
            {
                result = new TrucResult(result.Winner, result.IsTie, "Magnus Carlsen: ¡jaque mate anunciado!");
            }
        }
    }
}
