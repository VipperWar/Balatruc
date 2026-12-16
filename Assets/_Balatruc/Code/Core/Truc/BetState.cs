namespace Balatruc.Core.Truc
{
    /// <summary>
    /// Nivel de apuesta actual y quién tiene derecho a subir.
    /// </summary>
    public sealed class BetState
    {
        private int openingSide;
        private TrucLevel pendingLevel;
        private int lastCallerSide = -1;

        public BetState(int openingSide = ScoreBoard.Player)
        {
            ValidateSide(openingSide);
            this.openingSide = openingSide;
            Turn = openingSide;
        }

        public TrucLevel Level { get; private set; } = TrucLevel.None;
        public TrucLevel PendingLevel => pendingLevel;
        public int Turn { get; private set; }
        public int Proposer { get; private set; } = -1;
        public int Responder => Proposer < 0 ? -1 : 1 - Proposer;
        /// <summary>Lado que cantó el último nivel de Truc. Solo el otro lado (-1 si nadie ha cantado aún) puede subir la apuesta.</summary>
        public int LastCallerSide => lastCallerSide;
        public int NextRaiserSide => lastCallerSide < 0 ? -1 : 1 - lastCallerSide;
        public bool WaitingForResponse => pendingLevel != TrucLevel.None;
        public bool CanRaise => !WaitingForResponse && Level != TrucLevel.JocFora;

        public bool CanSideRaise(int side)
        {
            if (side != ScoreBoard.Player && side != ScoreBoard.Opponent) return false;
            if (!CanRaise) return false;
            return lastCallerSide < 0 || lastCallerSide != side;
        }

        /// <summary>Indica si <paramref name="side"/> puede responder a la oferta pendiente subiendo directamente a <paramref name="nextLevel"/>.</summary>
        public bool CanRaiseFromPending(int side, TrucLevel nextLevel)
        {
            if (side != ScoreBoard.Player && side != ScoreBoard.Opponent) return false;
            return WaitingForResponse && side == Responder && IsNext(pendingLevel, nextLevel);
        }

        public bool Offer(int side, TrucLevel level)
        {
            ValidateSide(side);
            if (!CanSideRaise(side) || !IsNext(Level, level)) return false;

            Turn = side;
            pendingLevel = level;
            Proposer = side;
            lastCallerSide = side;
            return true;
        }

        public bool Accept(int side)
        {
            ValidateSide(side);
            if (!WaitingForResponse || side != Responder) return false;

            Level = pendingLevel;
            pendingLevel = TrucLevel.None;
            Turn = Proposer;
            Proposer = -1;
            return true;
        }

        /// <summary>
        /// Rechazar termina la apuesta actual. El llamador recibe el valor anterior
        /// (mínimo un tanto), por lo que el marcador puede usar ReturnedPoints.
        /// </summary>
        public BetDecision Reject(int side)
        {
            ValidateSide(side);
            if (!WaitingForResponse || side != Responder) return BetDecision.Invalid;

            int winner = Proposer;
            int points = Level == TrucLevel.None ? 1 : PointsFor(Level);
            ClearPending();
            return new BetDecision(true, winner, points);
        }

        /// <summary>Conceder sin que haya una subida pendiente concede la apuesta aceptada.</summary>
        public BetDecision Fold(int side)
        {
            ValidateSide(side);
            if (WaitingForResponse || side != Turn) return BetDecision.Invalid;

            int winner = 1 - side;
            int points = PointsFor(Level);
            return new BetDecision(true, winner, points);
        }

        /// <summary>
        /// Concede la apuesta aceptada sin depender de <see cref="Turn"/> (para uso desde <see cref="TrucHand"/>,
        /// que ya valida el turno real de juego de cartas).
        /// </summary>
        public BetDecision Concede(int side)
        {
            ValidateSide(side);
            if (WaitingForResponse) return BetDecision.Invalid;

            int winner = 1 - side;
            int points = PointsFor(Level);
            return new BetDecision(true, winner, points);
        }

        public void Reset(int nextOpeningSide)
        {
            ValidateSide(nextOpeningSide);
            openingSide = nextOpeningSide;
            Level = TrucLevel.None;
            lastCallerSide = -1;
            ClearPending();
            Turn = nextOpeningSide;
        }

        private void ClearPending()
        {
            pendingLevel = TrucLevel.None;
            Proposer = -1;
            Turn = openingSide;
        }

        private static int PointsFor(TrucLevel level) => level switch
        {
            TrucLevel.None => 1,
            TrucLevel.Truc => 2,
            TrucLevel.Retruc => 3,
            TrucLevel.QuatreVal => 4,
            TrucLevel.JocFora => 4,
            _ => 1
        };

        private static bool IsNext(TrucLevel current, TrucLevel next) =>
            (current == TrucLevel.None && next == TrucLevel.Truc) ||
            (current == TrucLevel.Truc && next == TrucLevel.Retruc) ||
            (current == TrucLevel.Retruc && next == TrucLevel.QuatreVal) ||
            (current == TrucLevel.QuatreVal && next == TrucLevel.JocFora);

        private static void ValidateSide(int side)
        {
            if (side != ScoreBoard.Player && side != ScoreBoard.Opponent)
                throw new System.ArgumentOutOfRangeException(nameof(side));
        }
    }

    public readonly struct BetDecision
    {
        public BetDecision(bool resolved, int winner, int points)
        {
            Resolved = resolved;
            Winner = winner;
            Points = points;
        }

        public bool Resolved { get; }
        public int Winner { get; }
        public int Points { get; }
        public static BetDecision Invalid => new BetDecision(false, -1, 0);
    }
}
