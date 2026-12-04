using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// KING_SONIC_RING: Una vez por expedición, si pierdes un duelo, repítelo desde 0–0 contra el mismo rival.
    /// Funciona como Rey pasivo / intervención de rescate.
    /// </summary>
    public sealed class SonicRingModifier : CardModifierBase
    {
        public const string CardId = "KING_SONIC_RING";

        public SonicRingModifier() : base(
            CardId,
            "Sonic · Último anillo",
            "¡Aún te queda un anillo! Una vez por expedición, si pierdes un duelo, repítelo desde 0–0 contra el mismo rival.")
        {
            IsAvailable = true;
        }

        public bool IsAvailable { get; private set; }

        public bool TryRescue(ScoreBoard scoreBoard)
        {
            if (!IsAvailable || scoreBoard == null) return false;

            IsAvailable = false;
            scoreBoard.Reset();
            return true;
        }

        public void ResetForNewRun()
        {
            IsAvailable = true;
        }
    }
}
