using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// SPC_MESSI_COMEBACK: Si vas perdiendo el duelo, esta carta gana automáticamente la baza al jugarla.
    /// </summary>
    public sealed class MessiComebackModifier : CardModifierBase
    {
        public const string CardId = "SPC_MESSI_COMEBACK";
        public const int AutoWinPower = 999;

        public MessiComebackModifier() : base(
            CardId,
            "Messi · El minuto 90",
            "Si vas perdiendo el duelo, esta carta gana automáticamente la baza al jugarla.")
        {
        }

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, int currentPower)
        {
            if (context != null && context.IsSideLosing(selfSide))
            {
                return AutoWinPower;
            }

            return currentPower;
        }

        public override void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
            if (context != null && context.IsSideLosing(selfSide))
            {
                result = new TrickResult(selfSide, false, "Messi: ¡remontada en el minuto 90!");
            }
        }
    }
}
