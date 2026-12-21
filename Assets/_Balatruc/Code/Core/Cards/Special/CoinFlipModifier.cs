using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// SPC_COIN_FLIP: Todo o nada. Lanza una moneda: 50% cara (ganas esta mano al instante) / 50% cruz (pierdes esta mano al instante).
    /// </summary>
    public sealed class CoinFlipModifier : CardModifierBase
    {
        public const string CardId = "SPC_COIN_FLIP";

        public CoinFlipModifier() : base(
            CardId,
            "El 50/50 · Todo o nada",
            "Lanza una moneda. Cara: ganas esta mano al instante. Cruz: pierdes esta mano al instante.")
        {
        }

        public bool? LastFlipWasCara { get; private set; }

        public override void OnTrucResolved(CardModel self, CardModel opponentCard, int selfSide, TrucContext context, ref TrucResult result)
        {
            if (context == null) return;

            bool isCara = context.Rng.Next(2) == 0;
            LastFlipWasCara = isCara;
            int opponentSide = 1 - selfSide;
            int handWinner = isCara ? selfSide : opponentSide;

            string message;
            if (selfSide == ScoreBoard.Player)
            {
                message = isCara
                    ? "El 50/50: ¡Cara! Ganas la mano al instante."
                    : "El 50/50: Cruz. Pierdes la mano al instante.";
            }
            else
            {
                message = isCara
                    ? "El 50/50 (Rival): ¡Cara! El rival gana la mano al instante."
                    : "El 50/50 (Rival): Cruz. ¡Ganas la mano al instante!";
            }

            result = new TrucResult(
                handWinner,
                isTie: false,
                specialMessage: message,
                instantMatchOver: false,
                matchWinner: -1,
                instantHandOver: true,
                handWinner: handWinner);
        }
    }
}
