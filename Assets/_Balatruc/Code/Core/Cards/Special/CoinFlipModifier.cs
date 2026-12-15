using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// SPC_COIN_FLIP: Todo o nada. Lanza una moneda: 50% cara (victoria instantánea) / 50% cruz (derrota de expedición).
    /// </summary>
    public sealed class CoinFlipModifier : CardModifierBase
    {
        public const string CardId = "SPC_COIN_FLIP";

        public CoinFlipModifier() : base(
            CardId,
            "El 50/50 · Todo o nada",
            "Lanza una moneda. Cara: ganas el duelo al instante. Cruz: pierdes la expedición.")
        {
        }

        public bool? LastFlipWasCara { get; private set; }

        public override void OnTrucResolved(CardModel self, CardModel opponentCard, int selfSide, TrucContext context, ref TrucResult result)
        {
            if (context == null) return;

            bool isCara = context.Rng.Next(2) == 0;
            LastFlipWasCara = isCara;
            if (isCara)
            {
                if (context.ScoreBoard != null)
                {
                    context.ScoreBoard.SetInstantWin(selfSide);
                }
                result = new TrucResult(selfSide, false, "¡Cara! Victoria instantánea.", instantMatchOver: true, matchWinner: selfSide);
            }
            else
            {
                int opponentSide = 1 - selfSide;
                if (context.ScoreBoard != null)
                {
                    context.ScoreBoard.SetInstantLoss(selfSide);
                }
                result = new TrucResult(opponentSide, false, "Cruz. La expedición ha terminado.", instantMatchOver: true, matchWinner: opponentSide);
            }
        }
    }
}
