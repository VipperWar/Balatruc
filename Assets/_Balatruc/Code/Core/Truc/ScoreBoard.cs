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

        /// <summary>
        /// Aplica la puntuación de una mano terminada respetando el orden oficial del Truc:
        /// primero se puntúa el Envit y después el Truc. Si el ganador del Envit alcanza
        /// el objetivo (<see cref="Target"/>), la partida termina inmediatamente y los puntos
        /// del Truc no se aplican.
        /// </summary>
        public HandScoreSummary ApplyHand(TrucHand hand, bool includeEnvit = true)
        {
            if (hand == null) throw new System.ArgumentNullException(nameof(hand));
            if (hand.Phase != HandPhase.Finished)
                throw new System.InvalidOperationException("Solo se puede puntuar una mano en fase Finished.");

            int envitWinner = -1;
            int envitPointsApplied = 0;
            bool matchEndedByEnvit = false;

            if (includeEnvit && !IsFinished && hand.EnvitResolved && hand.EnvitWinner >= 0 && hand.EnvitPointsAwarded > 0)
            {
                if (Add(hand.EnvitWinner, hand.EnvitPointsAwarded))
                {
                    envitWinner = hand.EnvitWinner;
                    envitPointsApplied = hand.EnvitPointsAwarded;
                    if (IsFinished)
                    {
                        matchEndedByEnvit = true;
                    }
                }
            }

            int trucWinner = -1;
            int trucPointsApplied = 0;

            if (!IsFinished && hand.Winner >= 0 && hand.PointsAwarded > 0)
            {
                if (Add(hand.Winner, hand.PointsAwarded))
                {
                    trucWinner = hand.Winner;
                    trucPointsApplied = hand.PointsAwarded;
                }
            }

            return new HandScoreSummary(
                envitWinner,
                envitPointsApplied,
                trucWinner,
                trucPointsApplied,
                matchEndedByEnvit,
                IsFinished,
                Winner);
        }

        private static int GetSide(int side) => side == Player || side == Opponent ? side : -1;
        private static System.ArgumentOutOfRangeException InvalidSide() =>
            new System.ArgumentOutOfRangeException("side", "El lado debe ser Player (0) u Opponent (1).");
    }

    /// <summary>
    /// Resumen de los puntos efectivamente aplicados al marcador al resolver una mano.
    /// </summary>
    public readonly struct HandScoreSummary
    {
        public HandScoreSummary(
            int envitWinner,
            int envitPointsApplied,
            int trucWinner,
            int trucPointsApplied,
            bool matchEndedByEnvit,
            bool matchFinished,
            int matchWinner)
        {
            EnvitWinner = envitWinner;
            EnvitPointsApplied = envitPointsApplied;
            TrucWinner = trucWinner;
            TrucPointsApplied = trucPointsApplied;
            MatchEndedByEnvit = matchEndedByEnvit;
            MatchFinished = matchFinished;
            MatchWinner = matchWinner;
        }

        public int EnvitWinner { get; }
        public int EnvitPointsApplied { get; }
        public int TrucWinner { get; }
        public int TrucPointsApplied { get; }
        public bool MatchEndedByEnvit { get; }
        public bool MatchFinished { get; }
        public int MatchWinner { get; }

        public int PointsFor(int side)
        {
            int total = 0;
            if (EnvitWinner == side) total += EnvitPointsApplied;
            if (TrucWinner == side) total += TrucPointsApplied;
            return total;
        }
    }
}
