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
            "Al jugarla elige uno: +10 de fuerza esta baza, escudo contra la primera reducción rival o +10 para tu siguiente carta de la mano.")
        {
            Mode = ChessQueenMode.BoostSelf;
        }

        public ChessQueenMode Mode { get; set; }

        public override void BeforeTrickComparison(CardModel self, CardModel opponentCard, int selfSide, TrickContext context)
        {
            if (context != null && Mode == ChessQueenMode.ShieldPenalty)
            {
                context.GrantPenaltyShield(selfSide);
            }
        }

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, int currentPower)
        {
            return Mode == ChessQueenMode.BoostSelf ? currentPower + BonusPower : currentPower;
        }

        public override void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
            if (context != null && Mode == ChessQueenMode.AssistNextCard)
            {
                context.SetPendingPowerBonus(selfSide, BonusPower);
                result = new TrickResult(result.Winner, result.IsTie, "Reina de ajedrez: asistencia táctica (+10 fuerza a la próxima carta).");
            }
        }
    }
}
