using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    public enum PawnPromotionChoice
    {
        BonusPower = 0,
        PenaltyShield = 1
    }

    /// <summary>
    /// JM_PEON_AJEDREZ: Peón de ajedrez · Coronación.
    /// Si ganas dos bazas con este Peón en el mismo duelo, se corona: en apariciones posteriores elige
    /// +10 de fuerza o un escudo contra la primera reducción rival.
    /// </summary>
    public sealed class PeonAjedrezModifier : CardModifierBase
    {
        public const string CardId = "JM_PEON_AJEDREZ";
        public const int WinsToPromote = 2;
        public const int PromotedBonus = 10;

        public PeonAjedrezModifier() : base(
            CardId,
            "Peón de ajedrez · Coronación",
            "Tras ganar 2 bazas con este Peón en el duelo, se corona: sube 1 nivel o gana escudo frente a bajadas de nivel rivales.")
        {
            PromotionChoice = PawnPromotionChoice.BonusPower;
        }

        public int TrickWinsInDuel { get; private set; }
        public bool IsPromoted => TrickWinsInDuel >= WinsToPromote;
        public PawnPromotionChoice PromotionChoice { get; set; }

        public void ResetForNewDuel() => TrickWinsInDuel = 0;

        public void SetTrickWinsInDuel(int wins) => TrickWinsInDuel = System.Math.Max(0, wins);

        public override void BeforeTrucComparison(CardModel self, CardModel opponentCard, int selfSide, TrucContext context)
        {
            if (IsPromoted && PromotionChoice == PawnPromotionChoice.PenaltyShield && context != null)
            {
                context.GrantPenaltyShield(selfSide);
            }
        }

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrucContext context, int currentPower)
        {
            if (IsPromoted && PromotionChoice == PawnPromotionChoice.BonusPower)
            {
                return currentPower + PromotedBonus;
            }

            return currentPower;
        }

        public override void OnTrucResolved(CardModel self, CardModel opponentCard, int selfSide, TrucContext context, ref TrucResult result)
        {
            if (!result.IsTie && result.Winner == selfSide)
            {
                bool wasPromoted = IsPromoted;
                TrickWinsInDuel++;
                if (!wasPromoted && IsPromoted)
                {
                    result = new TrucResult(result.Winner, result.IsTie, "¡Peón de ajedrez coronado! Obtiene mejoras permanentes para el resto del duelo.");
                }
            }
        }
    }
}
