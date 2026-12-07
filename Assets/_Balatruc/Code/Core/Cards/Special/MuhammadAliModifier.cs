using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// KING_MUHAMMAD_ALI: Rey Pasivo. Cada vez que pierdes una baza en una mano, tu siguiente carta jugada en esa mano gana +10 de fuerza.
    /// </summary>
    public sealed class MuhammadAliModifier : CardModifierBase
    {
        public const string CardId = "KING_MUHAMMAD_ALI";
        public const int CounterPunchBonus = 10;

        public MuhammadAliModifier() : base(
            CardId,
            "Muhammad Ali · Encajar y responder",
            "Pasivo: cada vez que pierdes una baza en la mano, tu siguiente carta gana +10 de fuerza.")
        {
        }

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrucContext context, int currentPower)
        {
            if (context != null && context.LastTrucWinner >= 0 && context.LastTrucWinner != selfSide)
            {
                return currentPower + CounterPunchBonus;
            }

            return currentPower;
        }

        public override void OnTrucResolved(CardModel self, CardModel opponentCard, int selfSide, TrucContext context, ref TrucResult result)
        {
            if (context != null && context.LastTrucWinner >= 0 && context.LastTrucWinner != selfSide)
            {
                result = new TrucResult(result.Winner, result.IsTie, "Muhammad Ali: ¡flota como mariposa, pica como avispa! (+10 fuerza por baza perdida).");
            }
        }
    }
}
