using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// MON_GLAUCUS_STEAL: Dragón azul (Glaucus atlanticus).
    /// Al jugarlo, roba la bonificación temporal de fuerza pendiente del rival y se la aplica a Glaucus durante esta baza.
    /// </summary>
    public sealed class GlaucusStealModifier : CardModifierBase
    {
        public const string CardId = "MON_GLAUCUS_STEAL";

        public GlaucusStealModifier() : base(
            CardId,
            "Dragón azul · Glaucus atlanticus",
            "Al jugarlo como respuesta, roba la mejora temporal de fuerza pendiente de la carta rival y se la aplica a Glaucus en esta baza.")
        {
        }

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, int currentPower)
        {
            if (context == null) return currentPower;

            int opponentSide = 1 - selfSide;
            int stolenBonus = context.GetPendingPowerBonus(opponentSide);
            if (stolenBonus > 0)
            {
                context.ConsumePowerBonus(opponentSide);
                return currentPower + stolenBonus;
            }

            return currentPower;
        }

        public override void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
            if (result.Winner == selfSide && string.IsNullOrEmpty(result.SpecialMessage))
            {
                result = new TrickResult(result.Winner, result.IsTie, "Glaucus atlanticus: ¡mejora rival absorbida!");
            }
        }
    }
}
