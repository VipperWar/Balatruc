using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// JM_7WONDERS_EPOCA1: 7 Wonders · Época I.
    /// Tras jugarla, prepara +10 de fuerza para tu siguiente carta de esta mano y registra Época I durante este duelo.
    /// </summary>
    public sealed class SevenWondersEra1Modifier : CardModifierBase
    {
        public const string CardId = "JM_7WONDERS_EPOCA1";
        public const int AssistBonus = 10;

        public SevenWondersEra1Modifier() : base(
            CardId,
            "7 Wonders · Época I",
            "Tras jugarla, prepara +10 de fuerza para tu siguiente carta de esta mano y registra Época I completada durante el duelo.")
        {
        }

        public override void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
            if (context != null)
            {
                context.CompleteEra1(selfSide);
                context.SetPendingPowerBonus(selfSide, AssistBonus);
                result = new TrickResult(result.Winner, result.IsTie, "7 Wonders · Época I completada: +10 fuerza a tu siguiente carta.");
            }
        }
    }
}
