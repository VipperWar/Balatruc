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

        public override void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
            if (context == null) return;

            bool isCara = context.Rng.Next(2) == 0;
            if (isCara)
            {
                if (context.ScoreBoard != null)
                {
                    context.ScoreBoard.SetInstantWin(selfSide);
                }
                result = new TrickResult(selfSide, false, "¡Cara! Victoria instantánea.", instantMatchOver: true, matchWinner: selfSide);
            }
            else
            {
                int opponentSide = 1 - selfSide;
                if (context.ScoreBoard != null)
                {
                    context.ScoreBoard.SetInstantLoss(selfSide);
                }
                result = new TrickResult(opponentSide, false, "Cruz. La expedición ha terminado.", instantMatchOver: true, matchWinner: opponentSide);
            }
        }
    }
}
