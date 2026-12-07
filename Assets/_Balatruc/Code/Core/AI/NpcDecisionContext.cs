using System;
using Balatruc.Core.Cards;
using Balatruc.Core.Truc;

namespace Balatruc.Core.AI
{
    /// <summary>
    /// Información observable por la IA para decidir una acción sin acceder a información oculta del jugador.
    /// </summary>
    public readonly struct NpcDecisionContext
    {
        public TrucHand Hand { get; }
        public CardModel OpponentPlayedCardInTruc { get; }
        public int PlayerScore { get; }
        public int OpponentScore { get; }
        public int TargetScore { get; }

        public int GetScore(int side) => side == ScoreBoard.Player ? PlayerScore : OpponentScore;

        public NpcDecisionContext(
            TrucHand hand,
            CardModel opponentPlayedCardInTruc = null,
            int playerScore = 0,
            int opponentScore = 0,
            int targetScore = 0)
        {
            Hand = hand ?? throw new ArgumentNullException(nameof(hand));
            OpponentPlayedCardInTruc = opponentPlayedCardInTruc;
            PlayerScore = Math.Max(0, playerScore);
            OpponentScore = Math.Max(0, opponentScore);
            TargetScore = targetScore > 0 ? targetScore : hand.Rules.TargetScore;
        }

        public static NpcDecisionContext FromScoreBoard(
            TrucHand hand,
            ScoreBoard scoreBoard,
            CardModel opponentPlayedCardInTruc = null)
        {
            if (scoreBoard == null)
            {
                return new NpcDecisionContext(
                    hand,
                    opponentPlayedCardInTruc,
                    playerScore: 0,
                    opponentScore: 0,
                    targetScore: hand?.Rules.TargetScore ?? 15);
            }

            return new NpcDecisionContext(
                hand,
                opponentPlayedCardInTruc,
                scoreBoard.PlayerScore,
                scoreBoard.OpponentScore,
                scoreBoard.Target);
        }
    }
}
