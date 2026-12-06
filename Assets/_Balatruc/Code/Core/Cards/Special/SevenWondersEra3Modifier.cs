using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// JM_7WONDERS_EPOCA3: 7 Wonders · Época III.
    /// Al jugarla gana +10 de fuerza. Si completaste la secuencia Época I -> Época II, gana +30 y escudo contra reducciones,
    /// consumiendo la cadena de hitos.
    /// </summary>
    public sealed class SevenWondersEra3Modifier : CardModifierBase
    {
        public const string CardId = "JM_7WONDERS_EPOCA3";
        public const int BaseBonus = 10;
        public const int FullChainBonus = 30;

        public SevenWondersEra3Modifier() : base(
            CardId,
            "7 Wonders · Época III",
            "Gana +10 de fuerza (+30 y escudo contra reducciones si completaste antes Época I -> Época II en este duelo).")
        {
        }

        public override void BeforeTrickComparison(CardModel self, CardModel opponentCard, int selfSide, TrickContext context)
        {
            if (context != null && context.HasCompletedEra2(selfSide))
            {
                context.GrantPenaltyShield(selfSide);
            }
        }

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, int currentPower)
        {
            bool hasFullChain = context != null && context.HasCompletedEra2(selfSide);
            return currentPower + (hasFullChain ? FullChainBonus : BaseBonus);
        }

        public override void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
            if (context != null && context.HasCompletedEra2(selfSide))
            {
                context.ConsumeSevenWondersChain(selfSide);
                result = new TrickResult(result.Winner, result.IsTie, "7 Wonders · ¡Maravilla de Época III culminada! (+30 fuerza y escudo).");
            }
        }
    }
}
