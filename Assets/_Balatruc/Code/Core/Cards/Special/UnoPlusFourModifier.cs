using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// JM_UNO_PLUS4: Pierdes esta baza con fuerza 0, pero la siguiente carta del rival recibe una penalización de −4 de fuerza (−20 puntos de poder).
    /// </summary>
    public sealed class UnoPlusFourModifier : CardModifierBase
    {
        public const string CardId = "JM_UNO_PLUS4";
        public const int PenaltyValue = 20; // 4 escalones de jerarquía

        public UnoPlusFourModifier() : base(
            CardId,
            "UNO +4 · Comer 4",
            "Pierdes esta baza, pero la siguiente carta del rival recibe −4 de fuerza (−20 puntos).")
        {
        }

        public override void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
            if (context != null)
            {
                int opponentSide = 1 - selfSide;
                context.SetPendingPowerPenalty(opponentSide, PenaltyValue);
                result = new TrickResult(result.Winner, result.IsTie, "UNO +4: ¡el rival come 4! Próxima carta: −20 fuerza.");
            }
        }
    }
}
