namespace Balatruc.Core.Truc
{
    using Balatruc.Core.Cards;

    /// <summary>
    /// Resuelve una baza (incluida la parda) y decide el ganador de la mano.
    /// Soporta reglas estándar del Truc valencià y resolución de efectos de cartas especiales.
    /// </summary>
    public static class TrucResolver
    {
        /// <summary>
        /// Resuelve una baza de dos cartas estándar. Si tienen la misma fuerza, la baza es parda.
        /// </summary>
        public static TrucResult Resolve(CardModel firstCard, int firstSide, CardModel secondCard, int secondSide)
        {
            return Resolve(firstCard, firstSide, secondCard, secondSide, null);
        }

        /// <summary>
        /// Resuelve una baza de dos cartas teniendo en cuenta el contexto del combate y cartas especiales.
        /// </summary>
        public static TrucResult Resolve(CardModel firstCard, int firstSide, CardModel secondCard, int secondSide, TrucContext context)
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

            // Hook BeforeTrucComparison (ej. UNO Reverse, Musashi, Gato Explosivo) + Reyes activos
            firstCard?.Modifier?.BeforeTrucComparison(firstCard, secondCard, firstSide, context);
            secondCard?.Modifier?.BeforeTrucComparison(secondCard, firstCard, secondSide, context);
            InvokeActiveKingsBeforeComparison(firstCard, secondCard, firstSide, context);
            InvokeActiveKingsBeforeComparison(secondCard, firstCard, secondSide, context);

            // Obtener poderes base
            int firstBasePower = TrucPowerTable.GetPower(firstCard);
            int secondBasePower = TrucPowerTable.GetPower(secondCard);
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

                // Modificaciones de Reyes pasivos activos (ej. Muhammad Ali, Siren Head, Magnus Carlsen, Tony Hawk, Jörmungandr)
                firstPower = ApplyActiveKingsPower(firstCard, secondCard, firstSide, context, firstPower);
                secondPower = ApplyActiveKingsPower(secondCard, firstCard, secondSide, context, secondPower);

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

            TrucResult result = comparison == 0
                ? TrucResult.Tie
                : (comparison > 0 ? new TrucResult(firstSide, false) : new TrucResult(secondSide, false));

            // Pasar bomba de Gato Explosivo si el portador ganó la baza
            context?.PassBombOnTrickWin(result.Winner);

            // Tick del Reloj de Arena antes de nuevos efectos de esta baza
            context?.TickHourglass(firstSide);
            context?.TickHourglass(secondSide);

            // Hook OnTrucResolved (respetando aplazamiento de Dio Brando si procede) + Reyes activos
            InvokeOnTrucResolved(firstCard, secondCard, firstSide, context, ref result);
            InvokeOnTrucResolved(secondCard, firstCard, secondSide, context, ref result);
            InvokeActiveKingsOnResolved(firstCard, secondCard, firstSide, context, ref result);
            InvokeActiveKingsOnResolved(secondCard, firstCard, secondSide, context, ref result);

            if (context != null)
            {
                context.LastTrucWinner = result.Winner;
            }

            return result;
        }

        private static void InvokeActiveKingsBeforeComparison(CardModel card, CardModel opponentCard, int side, TrucContext context)
        {
            if (context == null || context.IsKingDisabled(side)) return;
            var kings = context.GetActiveKings(side);
            for (int i = 0; i < kings.Count; i++)
            {
                kings[i]?.Modifier?.BeforeTrucComparison(card, opponentCard, side, context);
            }
        }

        private static int ApplyActiveKingsPower(CardModel card, CardModel opponentCard, int side, TrucContext context, int power)
        {
            if (context == null || context.IsKingDisabled(side)) return power;
            var kings = context.GetActiveKings(side);
            for (int i = 0; i < kings.Count; i++)
            {
                if (kings[i]?.Modifier != null)
                {
                    power = kings[i].Modifier.ModifyPower(card, opponentCard, side, context, power);
                }
            }
            return power;
        }

        private static void InvokeActiveKingsOnResolved(CardModel card, CardModel opponentCard, int side, TrucContext context, ref TrucResult result)
        {
            if (context == null || context.IsKingDisabled(side)) return;
            var kings = context.GetActiveKings(side);
            for (int i = 0; i < kings.Count; i++)
            {
                kings[i]?.Modifier?.OnTrucResolved(card, opponentCard, side, context, ref result);
            }
        }

        private static int ApplyPendingModifiers(CardModel card, int side, int power, TrucContext context)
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

        private static void InvokeOnTrucResolved(CardModel self, CardModel opponent, int side, TrucContext context, ref TrucResult result)
        {
            if (self?.Modifier == null) return;
            if (context != null && context.ConsumeDelayedEffect(side))
            {
                result = new TrucResult(result.Winner, result.IsTie, "El Mundo Detenido: efecto rival aplazado por Dio Brando.", result.InstantMatchOver, result.MatchWinner);
                return;
            }

            self.Modifier.OnTrucResolved(self, opponent, side, context, ref result);
        }

        private static void ValidateSide(int side)
        {
            if (side != ScoreBoard.Player && side != ScoreBoard.Opponent)
                throw new System.ArgumentOutOfRangeException(nameof(side));
        }
    }

    public readonly struct TrucResult
    {
        public TrucResult(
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

        public static TrucResult Tie => new TrucResult(-1, true);

        /// <summary>0 = jugador, 1 = rival, -1 = parda.</summary>
        public int Winner { get; }
        public bool IsTie { get; }
        public string SpecialMessage { get; }
        public bool InstantMatchOver { get; }
        public int MatchWinner { get; }
    }
}
