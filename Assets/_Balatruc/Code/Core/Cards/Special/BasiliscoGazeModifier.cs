using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// MON_BASILISCO_GAZE: Basilisco · Mirada petrificante.
    /// Tras jugarlo, petrifica el orden rival (marca bloqueo de orden) y debilita en -10 la siguiente carta rival
    /// si coincide con el palo de la carta rival jugada en esta baza.
    /// </summary>
    public sealed class BasiliscoGazeModifier : CardModifierBase
    {
        public const string CardId = "MON_BASILISCO_GAZE";

        public BasiliscoGazeModifier() : base(
            CardId,
            "Basilisco · Mirada petrificante",
            "Tras jugarlo, petrifica una carta rival revelada impidiendo jugarla en la siguiente acción y marca su palo con -10 de fuerza.")
        {
        }

        public override void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
            if (context == null) return;

            int opponentSide = 1 - selfSide;
            context.SetOrderBlocked(opponentSide, true);
            if (opponentCard != null && opponentCard.HasSuit)
            {
                context.SetMarkedWeakSuit(opponentSide, opponentCard.Suit);
            }

            result = new TrickResult(result.Winner, result.IsTie, "Basilisco: ¡mirada petrificante! Orden rival bloqueado y palo debilitado (-10).");
        }
    }
}
