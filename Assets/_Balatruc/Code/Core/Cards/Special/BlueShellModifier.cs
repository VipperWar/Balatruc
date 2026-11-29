using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// SPC_BLUE_SHELL: Si el rival te aventaja por 3 o más tantos, le restas 2 tantos. Después pierdes esta baza.
    /// </summary>
    public sealed class BlueShellModifier : CardModifierBase
    {
        public const string CardId = "SPC_BLUE_SHELL";

        public BlueShellModifier() : base(
            CardId,
            "Mario Kart · Caparazón azul",
            "Si el rival te aventaja por 3 o más tantos, le restas 2 tantos. Después pierdes esta baza.")
        {
        }

        public override void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
            if (context != null && context.GetScoreDifference(selfSide) >= 3)
            {
                int opponentSide = 1 - selfSide;
                context.ScoreBoard?.Subtract(opponentSide, 2);
                result = new TrickResult(result.Winner, result.IsTie, "Caparazón azul: el rival pierde 2 tantos.");
            }
        }
    }
}
