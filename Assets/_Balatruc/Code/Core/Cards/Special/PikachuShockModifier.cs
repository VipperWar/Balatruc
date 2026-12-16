using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// MON_PIKACHU_SHOCK: Pikachu · Onda Trueno.
    /// Anula los efectos propios de la siguiente carta del rival en esta mano:
    /// si Pikachu va primero, silencia la carta rival de esta misma baza;
    /// si Pikachu va segundo, silencia la siguiente carta rival en la próxima baza de esta misma mano.
    /// No afecta a manos posteriores.
    /// </summary>
    public sealed class PikachuShockModifier : CardModifierBase
    {
        public const string CardId = "MON_PIKACHU_SHOCK";

        public PikachuShockModifier() : base(
            CardId,
            "Pikachu · Onda Trueno",
            "Anula los efectos propios de la siguiente carta rival en esta mano (esta baza si sales primero, o la siguiente si vas segundo).")
        {
        }

        public override void OnTrucResolved(CardModel self, CardModel opponentCard, int selfSide, TrucContext context, ref TrucResult result)
        {
            if (context == null) return;

            int opponentSide = 1 - selfSide;
            if (context.TrickLeaderSide == selfSide)
            {
                result = new TrucResult(
                    result.Winner,
                    result.IsTie,
                    "Pikachu: ¡Onda Trueno! Efectos propios de la carta rival anulados en esta baza.",
                    result.InstantMatchOver,
                    result.MatchWinner);
            }
            else
            {
                context.SetSilenceNextCard(opponentSide, true);
                result = new TrucResult(
                    result.Winner,
                    result.IsTie,
                    "Pikachu: ¡Onda Trueno! La siguiente carta rival de esta mano tendrá sus efectos propios anulados.",
                    result.InstantMatchOver,
                    result.MatchWinner);
            }
        }
    }
}
