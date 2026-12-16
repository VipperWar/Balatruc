using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    public enum ChessQueenMode
    {
        BoostSelf = 0,
        ShieldPenalty = 1,
        AssistNextCard = 2
    }

    /// <summary>
    /// JM_REINA_AJEDREZ: Reina de ajedrez · Libertad de movimiento.
    /// Al jugarla, elige un modo: +10 de fuerza esta baza, escudo contra la primera reducción rival
    /// o preparar +10 de fuerza para la siguiente carta de esta mano.
    /// </summary>
    public sealed class ReinaAjedrezModifier : CardModifierBase
    {
        public const string CardId = "JM_REINA_AJEDREZ";
        public const int BonusPower = 10;

        public ReinaAjedrezModifier() : base(
            CardId,
            "Reina de ajedrez · Libertad de movimiento",
            "Al jugarla elige: subir 1 nivel en esta baza, escudo frente a bajadas de nivel rivales o hacer que tu siguiente carta suba 1 nivel.")
        {
            Mode = ChessQueenMode.BoostSelf;
        }

        public ChessQueenMode Mode { get; set; }

        public override void BeforeTrucComparison(CardModel self, CardModel opponentCard, int selfSide, TrucContext context)
        {
            if (context != null && Mode == ChessQueenMode.ShieldPenalty)
            {
                context.GrantPenaltyShield(selfSide);
            }
        }

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrucContext context, int currentPower)
        {
            return Mode == ChessQueenMode.BoostSelf ? currentPower + BonusPower : currentPower;
        }

        public override void OnTrucResolved(CardModel self, CardModel opponentCard, int selfSide, TrucContext context, ref TrucResult result)
        {
            if (context != null && Mode == ChessQueenMode.AssistNextCard)
            {
                context.SetPendingPowerBonus(selfSide, BonusPower);
                result = new TrucResult(result.Winner, result.IsTie, "Reina de ajedrez: asistencia táctica (+10 fuerza a la próxima carta).");
            }
        }
    }
}
