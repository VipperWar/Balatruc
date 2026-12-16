using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// KING_GOKU_INSTINCT: Goku · Super Saiyan (Rey pasivo).
    /// Cuando al rival le quedan menos de 3 garbanzos para ganar (Target - puntosRival &lt; 3),
    /// todas tus cartas suben 2 niveles (+20).
    /// </summary>
    public sealed class GokuInstinctModifier : CardModifierBase
    {
        public const string CardId = "KING_GOKU_INSTINCT";
        public const int BonusPower = 2 * TrucPowerTable.PowerPerLevel;
        public const int RemainingThreshold = 3;

        public GokuInstinctModifier() : base(
            CardId,
            "Goku · Super Saiyan",
            "Rey pasivo: cuando al rival le quedan menos de 3 garbanzos para ganar, todas tus cartas suben 2 niveles.")
        {
        }

        public static bool IsActiveFor(int selfSide, TrucContext context)
        {
            if (context?.ScoreBoard == null) return false;
            int opponentSide = 1 - selfSide;
            int remaining = context.ScoreBoard.Target - context.ScoreBoard.GetScore(opponentSide);
            return remaining < RemainingThreshold;
        }

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrucContext context, int currentPower)
        {
            if (IsActiveFor(selfSide, context))
            {
                return currentPower + BonusPower;
            }

            return currentPower;
        }
    }
}
