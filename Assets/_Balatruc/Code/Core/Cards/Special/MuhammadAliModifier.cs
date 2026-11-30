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

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, int currentPower)
        {
            if (context != null && context.LastTrickWinner >= 0 && context.LastTrickWinner != selfSide)
            {
                return currentPower + CounterPunchBonus;
            }

            return currentPower;
        }

        public override void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
            if (context != null && context.LastTrickWinner >= 0 && context.LastTrickWinner != selfSide)
            {
                result = new TrickResult(result.Winner, result.IsTie, "Muhammad Ali: ¡flota como mariposa, pica como avispa! (+10 fuerza por baza perdida).");
            }
        }
    }
}
