using System;
using System.Collections.Generic;
using Balatruc.Core.Cards;

namespace Balatruc.Core.Truc
{
    /// <summary>
    /// Contexto de resolución de baza que proporciona información del duelo,
    /// marcador, historial de la mano y modificadores temporales.
    /// </summary>
    public sealed class TrickContext
    {
        private readonly List<CardModel> playerPlayedCards = new List<CardModel>(3);
        private readonly List<CardModel> opponentPlayedCards = new List<CardModel>(3);
        private readonly int[] pendingPowerPenalty = new int[2];
        private readonly int[] pendingPowerBonus = new int[2];

        public TrickContext(ScoreBoard scoreBoard = null, Random rng = null)
        {
            ScoreBoard = scoreBoard;
            Rng = rng ?? new Random();
            LastTrickWinner = -1;
        }

        public ScoreBoard ScoreBoard { get; }
        public Random Rng { get; }

        public int CurrentTrickIndex { get; set; }
        public bool InvertPowerComparison { get; set; }
        public int LastTrickWinner { get; set; }

        public IReadOnlyList<CardModel> PlayerPlayedCards => playerPlayedCards;
        public IReadOnlyList<CardModel> OpponentPlayedCards => opponentPlayedCards;

        public void RecordCardPlayed(int side, CardModel card)
        {
            if (card == null) return;
            if (side == ScoreBoard.Player) playerPlayedCards.Add(card);
            else if (side == ScoreBoard.Opponent) opponentPlayedCards.Add(card);
        }

        public IReadOnlyList<CardModel> GetPlayedCards(int side)
        {
            return side == ScoreBoard.Player ? playerPlayedCards : opponentPlayedCards;
        }

        public int GetPendingPowerPenalty(int side)
        {
            return (side >= 0 && side < pendingPowerPenalty.Length) ? pendingPowerPenalty[side] : 0;
        }

        public void SetPendingPowerPenalty(int side, int penalty)
        {
            if (side >= 0 && side < pendingPowerPenalty.Length)
            {
                pendingPowerPenalty[side] = Math.Max(0, penalty);
            }
        }

        public void ConsumePowerPenalty(int side)
        {
            if (side >= 0 && side < pendingPowerPenalty.Length)
            {
                pendingPowerPenalty[side] = 0;
            }
        }

        public int GetPendingPowerBonus(int side)
        {
            return (side >= 0 && side < pendingPowerBonus.Length) ? pendingPowerBonus[side] : 0;
        }

        public void SetPendingPowerBonus(int side, int bonus)
        {
            if (side >= 0 && side < pendingPowerBonus.Length)
            {
                pendingPowerBonus[side] = Math.Max(0, bonus);
            }
        }

        public void ConsumePowerBonus(int side)
        {
            if (side >= 0 && side < pendingPowerBonus.Length)
            {
                pendingPowerBonus[side] = 0;
            }
        }

        public bool IsSideLosing(int side)
        {
            if (ScoreBoard == null) return false;
            int otherSide = 1 - side;
            return ScoreBoard.GetScore(side) < ScoreBoard.GetScore(otherSide);
        }

        public int GetScoreDifference(int side)
        {
            if (ScoreBoard == null) return 0;
            int otherSide = 1 - side;
            return ScoreBoard.GetScore(otherSide) - ScoreBoard.GetScore(side);
        }
    }
}
