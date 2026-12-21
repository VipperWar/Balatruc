using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// KING_SUBARU_NATSUKI: Rey pasivo de un solo uso. Si el rival alcanza los 15 tantos para ganar el duelo,
    /// Subaru resucita al jugador ajustando el marcador a 14-14 y desaparece del mazo del jugador.
    /// </summary>
    public sealed class SubaruNatsukiModifier : CardModifierBase
    {
        public const string CardId = "KING_SUBARU_NATSUKI";

        public SubaruNatsukiModifier() : base(
            CardId,
            "Subaru Natsuki · Regreso por muerte",
            "Rey pasivo (1 uso): al confirmarse la derrota en un duelo, resucita al jugador dejando el marcador en 14-14 y desaparece del mazo.")
        {
            IsAvailable = true;
        }

        public bool IsAvailable { get; private set; }

        public bool TryReturnByDeath(ScoreBoard scoreBoard)
        {
            if (!IsAvailable || scoreBoard == null || !scoreBoard.IsFinished) return false;

            IsAvailable = false;
            scoreBoard.Reset();
            scoreBoard.Add(ScoreBoard.Player, 14);
            scoreBoard.Add(ScoreBoard.Opponent, 14);
            return true;
        }

        public void ResetForNewRun()
        {
            IsAvailable = true;
        }
    }
}
