namespace Balatruc.Core.Truc
{
    using Balatruc.Core.Cards;

    /// <summary>
    /// Resuelve una baza (incluida la parda) y decide el ganador de la mano.
    /// </summary>
    public static class TrickResolver
    {
        /// <summary>
        /// Resuelve una baza de dos cartas. Si tienen la misma fuerza, la baza es parda.
        /// </summary>
        public static TrickResult Resolve(CardModel firstCard, int firstSide, CardModel secondCard, int secondSide)
        {
            ValidateSide(firstSide);
            ValidateSide(secondSide);

            int comparison = TrickPowerTable.Compare(firstCard, secondCard);
            if (comparison == 0) return TrickResult.Tie;

            return comparison > 0
                ? new TrickResult(firstSide, false)
                : new TrickResult(secondSide, false);
        }

        private static void ValidateSide(int side)
        {
            if (side != ScoreBoard.Player && side != ScoreBoard.Opponent)
                throw new System.ArgumentOutOfRangeException(nameof(side));
        }
    }

    public readonly struct TrickResult
    {
        public TrickResult(int winner, bool isTie)
        {
            Winner = winner;
            IsTie = isTie;
        }

        public int Winner { get; }
        public bool IsTie { get; }
        public static TrickResult Tie => new TrickResult(-1, true);
    }
}
