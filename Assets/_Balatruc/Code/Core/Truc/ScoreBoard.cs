namespace Balatruc.Core.Truc
{
    /// <summary>
    /// Pedres de cada lado; objetivo configurable por combate.
    /// </summary>
    public sealed class ScoreBoard
    {
        public const int Player = 0;
        public const int Opponent = 1;

        private readonly int target;
        private readonly int[] scores = new int[2];

        public ScoreBoard(int target = 15)
        {
            if (target <= 0) throw new System.ArgumentOutOfRangeException(nameof(target));
            this.target = target;
        }

        public int Target => target;
        public int PlayerScore => scores[Player];
        public int OpponentScore => scores[Opponent];
        public bool IsFinished => Winner >= 0;

        /// <summary>0 = jugador, 1 = rival, -1 = todavía no hay ganador.</summary>
        public int Winner
        {
            get
            {
                if (scores[Player] >= target) return Player;
                if (scores[Opponent] >= target) return Opponent;
                return -1;
            }
        }

        public int GetScore(int side) => GetSide(side) >= 0 ? scores[side] : throw InvalidSide();

        public bool Add(int side, int points)
        {
            if (GetSide(side) < 0) throw InvalidSide();
            if (points < 0) throw new System.ArgumentOutOfRangeException(nameof(points));
            if (IsFinished || points == 0) return false;

            scores[side] = System.Math.Min(target, scores[side] + points);
            return true;
        }

        public bool Subtract(int side, int points)
        {
            if (GetSide(side) < 0) throw InvalidSide();
            if (points < 0) throw new System.ArgumentOutOfRangeException(nameof(points));
            if (points == 0) return false;

            scores[side] = System.Math.Max(0, scores[side] - points);
            return true;
        }

        public void SetInstantWin(int winningSide)
        {
            if (GetSide(winningSide) < 0) throw InvalidSide();
            scores[winningSide] = target;
        }

        public void SetInstantLoss(int losingSide)
        {
            if (GetSide(losingSide) < 0) throw InvalidSide();
            int otherSide = 1 - losingSide;
            scores[otherSide] = target;
        }

        public void Reset()
        {
            scores[Player] = 0;
            scores[Opponent] = 0;
        }

        private static int GetSide(int side) => side == Player || side == Opponent ? side : -1;
        private static System.ArgumentOutOfRangeException InvalidSide() =>
            new System.ArgumentOutOfRangeException("side", "El lado debe ser Player (0) u Opponent (1).");
    }
}
