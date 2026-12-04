using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// SPC_UNO_REVERSE: Invierte la comparación de fuerza en esa baza: gana la carta de menor fuerza.
    /// </summary>
    public sealed class UnoReverseModifier : CardModifierBase
    {
        public const string CardId = "SPC_UNO_REVERSE";

        public UnoReverseModifier() : base(
            CardId,
            "UNO Reverse · Cambio de papeles",
            "Al jugarla, se invierte la comparación de fuerza en esa baza: gana la carta de menor fuerza.")
        {
        }

        public override void BeforeTrickComparison(CardModel self, CardModel opponentCard, int selfSide, TrickContext context)
        {
            if (context != null)
            {
                context.InvertPowerComparison = true;
            }
        }

        public override void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
            if (context != null)
            {
                result = new TrickResult(result.Winner, result.IsTie, "UNO Reverse: ¡ahora gana la carta más débil!");
            }
        }
    }
}
