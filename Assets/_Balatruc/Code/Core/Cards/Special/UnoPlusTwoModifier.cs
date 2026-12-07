using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// JM_UNO_PLUS2: ¡Uno! +2. Al jugarse, aplica una penalización de -10 de fuerza a la siguiente carta del rival.
    /// </summary>
    public sealed class UnoPlusTwoModifier : CardModifierBase
    {
        public const string CardId = "JM_UNO_PLUS2";
        public const int Penalty = 10;

        public UnoPlusTwoModifier() : base(
            CardId,
            "¡Uno! +2 · Robo Forzado",
            "Toma Dos: Al jugarse, desconcierta al rival aplicando una penalización de -10 de fuerza a su próxima carta.")
        {
        }

        public override void OnTrucResolved(CardModel self, CardModel opponentCard, int selfSide, TrucContext context, ref TrucResult result)
        {
            if (context != null)
            {
                int opponentSide = 1 - selfSide;
                context.SetPendingPowerPenalty(opponentSide, Penalty);
                result = new TrucResult(result.Winner, result.IsTie, "¡Uno! +2: ¡Roba 2 cartas! El rival sufre -10 de fuerza en la siguiente baza.");
            }
        }
    }
}
