using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// JM_7WONDERS_EPOCA2: 7 Wonders · Época II.
    /// Al jugarla gana +10 de fuerza (+20 si ya completaste Época I en este duelo) y registra Época II si I estaba completada.
    /// </summary>
    public sealed class SevenWondersEra2Modifier : CardModifierBase
    {
        public const string CardId = "JM_7WONDERS_EPOCA2";
        public const int BaseBonus = 10;
        public const int ChainedBonus = 20;

        public SevenWondersEra2Modifier() : base(
            CardId,
            "7 Wonders · Época II",
            "Sube 1 nivel en esta baza (sube 2 niveles si ya completaste Época I en este duelo) y habilita Época III.")
        {
        }

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrucContext context, int currentPower)
        {
            bool hasEra1 = context != null && context.HasCompletedEra1(selfSide);
            return currentPower + (hasEra1 ? ChainedBonus : BaseBonus);
        }

        public override void OnTrucResolved(CardModel self, CardModel opponentCard, int selfSide, TrucContext context, ref TrucResult result)
        {
            if (context != null && context.HasCompletedEra1(selfSide))
            {
                context.CompleteEra2(selfSide);
                result = new TrucResult(result.Winner, result.IsTie, "7 Wonders · Época II encadenada (+20 fuerza): ¡Época III desbloqueada!");
            }
        }
    }
}
