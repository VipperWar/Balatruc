namespace Balatruc.Core.Truc
{
    using Balatruc.Core.Cards;

    /// <summary>
    /// Resuelve una baza (incluida la parda) y decide el ganador de la mano.
    /// Soporta reglas estándar del Truc valencià y resolución de efectos de cartas especiales.
    /// </summary>
    public static class TrickResolver
    {
        /// <summary>
        /// Resuelve una baza de dos cartas estándar. Si tienen la misma fuerza, la baza es parda.
        /// </summary>
        public static TrickResult Resolve(CardModel firstCard, int firstSide, CardModel secondCard, int secondSide)
        {
            return Resolve(firstCard, firstSide, secondCard, secondSide, null);
        }

        /// <summary>
        /// Resuelve una baza de dos cartas teniendo en cuenta el contexto del combate y cartas especiales.
        /// </summary>
        public static TrickResult Resolve(CardModel firstCard, int firstSide, CardModel secondCard, int secondSide, TrickContext context)
        {
            ValidateSide(firstSide);
            ValidateSide(secondSide);

            // Registrar cartas jugadas en el contexto
            context?.RecordCardPlayed(firstSide, firstCard);
            context?.RecordCardPlayed(secondSide, secondCard);

            // Hook BeforeTrickComparison
            firstCard?.Modifier?.BeforeTrickComparison(firstCard, secondCard, firstSide, context);
            secondCard?.Modifier?.BeforeTrickComparison(secondCard, firstCard, secondSide, context);

            // Obtener poderes base
            int firstPower = TrickPowerTable.GetPower(firstCard);
            int secondPower = TrickPowerTable.GetPower(secondCard);

            // Modificaciones específicas de carta
            if (firstCard?.Modifier != null)
            {
                firstPower = firstCard.Modifier.ModifyPower(firstCard, secondCard, firstSide, context, firstPower);
            }

            if (secondCard?.Modifier != null)
            {
                secondPower = secondCard.Modifier.ModifyPower(secondCard, firstCard, secondSide, context, secondPower);
            }

            // Aplicar penalizaciones y bonificaciones pendientes de turnos previos (ej. Creeper, Loto Negro)
            if (context != null)
            {
                int penaltyFirst = context.GetPendingPowerPenalty(firstSide);
                if (penaltyFirst > 0)
                {
                    firstPower = System.Math.Max(0, firstPower - penaltyFirst);
                    context.ConsumePowerPenalty(firstSide);
                }

                int bonusFirst = context.GetPendingPowerBonus(firstSide);
                if (bonusFirst > 0)
                {
                    firstPower += bonusFirst;
                    context.ConsumePowerBonus(firstSide);
                }

                int penaltySecond = context.GetPendingPowerPenalty(secondSide);
                if (penaltySecond > 0)
                {
                    secondPower = System.Math.Max(0, secondPower - penaltySecond);
                    context.ConsumePowerPenalty(secondSide);
                }

                int bonusSecond = context.GetPendingPowerBonus(secondSide);
                if (bonusSecond > 0)
                {
                    secondPower += bonusSecond;
                    context.ConsumePowerBonus(secondSide);
                }
            }

            // Comparar fuerzas
            int comparison;
            if (firstPower == secondPower)
            {
                comparison = 0;
            }
            else
            {
                comparison = firstPower.CompareTo(secondPower);
                if (context != null && context.InvertPowerComparison)
                {
                    comparison = -comparison;
                }
            }

            TrickResult result = comparison == 0
                ? TrickResult.Tie
                : (comparison > 0 ? new TrickResult(firstSide, false) : new TrickResult(secondSide, false));

            // Hook OnTrickResolved
            firstCard?.Modifier?.OnTrickResolved(firstCard, secondCard, firstSide, context, ref result);
            secondCard?.Modifier?.OnTrickResolved(secondCard, firstCard, secondSide, context, ref result);

            if (context != null)
            {
                context.LastTrickWinner = result.Winner;
            }

            return result;
        }

        private static void ValidateSide(int side)
        {
            if (side != ScoreBoard.Player && side != ScoreBoard.Opponent)
                throw new System.ArgumentOutOfRangeException(nameof(side));
        }
    }

    public readonly struct TrickResult
    {
        public TrickResult(
            int winner,
            bool isTie,
            string specialMessage = null,
            bool instantMatchOver = false,
            int matchWinner = -1)
        {
            Winner = winner;
            IsTie = isTie;
            SpecialMessage = specialMessage;
            InstantMatchOver = instantMatchOver;
            MatchWinner = matchWinner;
        }

        public int Winner { get; }
        public bool IsTie { get; }
        public string SpecialMessage { get; }
        public bool InstantMatchOver { get; }
        public int MatchWinner { get; }
        public static TrickResult Tie => new TrickResult(-1, true);
    }
}
