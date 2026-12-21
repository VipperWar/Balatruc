using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// JM_RELOJ_ARENA: Reloj de arena · A su tiempo.
    /// Al jugarlo inicia una cuenta atrás de 2 bazas posteriores (persistente entre manos del duelo).
    /// Tras resolverse esas 2 bazas, prepara +20 de fuerza (+2 niveles) para la siguiente carta que juegues.
    /// </summary>
    public sealed class RelojArenaModifier : CardModifierBase
    {
        public const string CardId = "JM_RELOJ_ARENA";
        public const int CountdownTricks = 2;
        public const int CompletionBonus = 20;

        public RelojArenaModifier() : base(
            CardId,
            "Reloj de arena · A su tiempo",
            "Inicia una cuenta atrás de 2 bazas; al completarse, tu siguiente carta del duelo sube 2 niveles.")
        {
        }

        public override void OnTrucResolved(CardModel self, CardModel opponentCard, int selfSide, TrucContext context, ref TrucResult result)
        {
            if (context != null && context.GetHourglassRemaining(selfSide) <= 0)
            {
                context.StartHourglass(selfSide, CountdownTricks);
                string actor = selfSide == ScoreBoard.Player ? "Reloj de arena" : "Reloj de arena (Rival)";
                string msg = $"{actor}: cuenta atrás iniciada (faltan {CountdownTricks} bazas para +2 niveles).";
                string combined = string.IsNullOrWhiteSpace(result.SpecialMessage)
                    ? msg
                    : $"{result.SpecialMessage} | {msg}";
                result = new TrucResult(
                    result.Winner,
                    result.IsTie,
                    combined,
                    result.InstantMatchOver,
                    result.MatchWinner,
                    result.InstantHandOver,
                    result.HandWinner);
            }
        }
    }
}
