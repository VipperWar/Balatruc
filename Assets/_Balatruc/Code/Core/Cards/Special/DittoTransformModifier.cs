using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// SPC_DITTO_TRANSFORM: Copia la fuerza de la carta del rival en esta baza. En caso de empate, se aplican las reglas normales del Truc.
    /// </summary>
    public sealed class DittoTransformModifier : CardModifierBase
    {
        public const string CardId = "SPC_DITTO_TRANSFORM";

        public DittoTransformModifier() : base(
            CardId,
            "Ditto · Transformación",
            "Copia la fuerza de la carta normal del rival en esta baza. En caso de empate, se aplican las reglas normales del Truc.")
        {
        }

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, int currentPower)
        {
            if (opponentCard == null) return 0;
            return TrickPowerTable.GetPower(opponentCard);
        }

        public override void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
            int copiedPower = opponentCard != null ? TrickPowerTable.GetPower(opponentCard) : 0;
            result = new TrickResult(result.Winner, result.IsTie, $"Ditto copia fuerza {copiedPower}.");
        }
    }
}
