using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    public enum DoraemonGadget
    {
        SwapCard = 0,
        RevealOpponentCard = 1,
        ProtectFirstCard = 2
    }

    /// <summary>
    /// KING_DORAEMON_POCKET: Rey pasivo. Una vez por duelo, elige una herramienta del bolsillo:
    /// cambiar una carta, revelar una carta rival al azar o proteger tu primera carta de la primera reducción rival de fuerza.
    /// </summary>
    public sealed class DoraemonPocketModifier : CardModifierBase
    {
        public const string CardId = "KING_DORAEMON_POCKET";

        public DoraemonPocketModifier() : base(
            CardId,
            "Doraemon · Bolsillo de herramientas",
            "Rey pasivo (1 vez por duelo): elige robar 1 carta extra, revelar la siguiente carta rival o proteger tu primera carta frente a bajadas de nivel.")
        {
            IsAvailableThisDuel = true;
            SelectedGadget = DoraemonGadget.ProtectFirstCard;
        }

        public bool IsAvailableThisDuel { get; private set; }
        public DoraemonGadget SelectedGadget { get; set; }
        public bool AutoTriggerProtectOnFirstTrick { get; set; } = true;

        public void ResetForNewDuel() => IsAvailableThisDuel = true;

        public bool UseGadget(int selfSide, TrucContext context, DoraemonGadget gadget)
        {
            if (!IsAvailableThisDuel || context == null) return false;

            SelectedGadget = gadget;
            IsAvailableThisDuel = false;

            switch (gadget)
            {
                case DoraemonGadget.SwapCard:
                    context.SetNextDealCardCount(selfSide, 4);
                    break;
                case DoraemonGadget.RevealOpponentCard:
                    context.SetPremonitionTurns(selfSide, System.Math.Max(1, context.GetPremonitionTurns(selfSide)));
                    break;
                case DoraemonGadget.ProtectFirstCard:
                    context.GrantPenaltyShield(selfSide);
                    break;
            }

            return true;
        }

        public override void BeforeTrucComparison(CardModel self, CardModel opponentCard, int selfSide, TrucContext context)
        {
            if (context != null &&
                AutoTriggerProtectOnFirstTrick &&
                IsAvailableThisDuel &&
                context.CurrentTrucIndex == 0 &&
                SelectedGadget == DoraemonGadget.ProtectFirstCard)
            {
                UseGadget(selfSide, context, DoraemonGadget.ProtectFirstCard);
            }
        }
    }
}
