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

            if (context != null)
            {
                context.TrickLeaderSide = firstSide;
                context.IgnoreTemporaryPowerModifiers = false;
                context.InvertPowerComparison = false;
                context.RecordCardPlayed(firstSide, firstCard);
                context.RecordCardPlayed(secondSide, secondCard);
            }

            // Hook BeforeTrickComparison (ej. UNO Reverse, Musashi, Gato Explosivo)
            firstCard?.Modifier?.BeforeTrickComparison(firstCard, secondCard, firstSide, context);
            secondCard?.Modifier?.BeforeTrickComparison(secondCard, firstCard, secondSide, context);

            // Obtener poderes base
            int firstBasePower = TrickPowerTable.GetPower(firstCard);
            int secondBasePower = TrickPowerTable.GetPower(secondCard);
            int firstPower = firstBasePower;
            int secondPower = secondBasePower;

            bool ignoreTemp = context != null && context.IgnoreTemporaryPowerModifiers;

            if (!ignoreTemp)
            {
                // Modificaciones específicas de carta
                if (firstCard?.Modifier != null)
                {
                    firstPower = firstCard.Modifier.ModifyPower(firstCard, secondCard, firstSide, context, firstPower);
                }

                if (secondCard?.Modifier != null)
                {
                    secondPower = secondCard.Modifier.ModifyPower(secondCard, firstCard, secondSide, context, secondPower);
                }

                // Aplicar penalizaciones y bonificaciones pendientes de turnos previos
                if (context != null)
                {
                    firstPower = ApplyPendingModifiers(firstCard, firstSide, firstPower, context);
                    secondPower = ApplyPendingModifiers(secondCard, secondSide, secondPower, context);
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

            // Pasar bomba de Gato Explosivo si el portador ganó la baza
            context?.PassBombOnTrickWin(result.Winner);

            // Tick del Reloj de Arena antes de nuevos efectos de esta baza
            context?.TickHourglass(firstSide);
            context?.TickHourglass(secondSide);

            // Hook OnTrickResolved (respetando aplazamiento de Dio Brando si procede)
            InvokeOnTrickResolved(firstCard, secondCard, firstSide, context, ref result);
            InvokeOnTrickResolved(secondCard, firstCard, secondSide, context, ref result);

            if (context != null)
            {
                context.LastTrickWinner = result.Winner;
            }

            return result;
        }

        private static int ApplyPendingModifiers(CardModel card, int side, int power, TrickContext context)
        {
            // Comprobar marca de palo debilitado (Dullahan / Basilisco)
            var markedSuit = context.GetMarkedWeakSuit(side);
            if (markedSuit.HasValue && card != null && card.HasSuit && card.Suit == markedSuit.Value)
            {
                context.ConsumeMarkedWeakSuit(side);
                if (!context.ConsumePenaltyShield(side))
                {
                    power = System.Math.Max(0, power - 10);
                }
            }

            int penalty = context.GetPendingPowerPenalty(side);
            if (penalty > 0)
            {
                context.ConsumePowerPenalty(side);
                if (!context.ConsumePenaltyShield(side))
                {
                    power = System.Math.Max(0, power - penalty);
                }
            }

            int bonus = context.GetPendingPowerBonus(side);
            if (bonus > 0)
            {
                power += bonus;
                context.ConsumePowerBonus(side);
            }

            return power;
        }

        private static void InvokeOnTrickResolved(CardModel self, CardModel opponent, int side, TrickContext context, ref TrickResult result)
        {
            if (self?.Modifier == null) return;
            if (context != null && context.ConsumeDelayedEffect(side))
            {
                result = new TrickResult(result.Winner, result.IsTie, "El Mundo Detenido: efecto rival aplazado por Dio Brando.", result.InstantMatchOver, result.MatchWinner);
                return;
            }

            self.Modifier.OnTrickResolved(self, opponent, side, context, ref result);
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

        public static TrickResult Tie => new TrickResult(-1, true);

        /// <summary>0 = jugador, 1 = rival, -1 = parda.</summary>
        public int Winner { get; }
        public bool IsTie { get; }
        public string SpecialMessage { get; }
        public bool InstantMatchOver { get; }
        public int MatchWinner { get; }
    }
}
