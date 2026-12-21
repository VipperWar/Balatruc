namespace Balatruc.Core.Truc
{
    using System;
    using Balatruc.Core.Cards;
    using Balatruc.Core.Cards.Special;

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

            bool firstOwnSilenced = context != null && context.ConsumeSilenceNextCard(firstSide);
            bool secondOwnSilenced = context != null && context.ConsumeSilenceNextCard(secondSide);

            // Pikachu saliendo primero anula los efectos propios de la carta rival en esta misma baza
            if (!firstOwnSilenced && firstCard?.Modifier is PikachuShockModifier)
            {
                secondOwnSilenced = true;
            }

            // Hook BeforeTrucComparison (ej. UNO Reverse, Musashi, Gato Explosivo) + Reyes activos
            if (!firstOwnSilenced)
            {
                firstCard?.Modifier?.BeforeTrucComparison(firstCard, secondCard, firstSide, context);
            }
            if (!secondOwnSilenced)
            {
                secondCard?.Modifier?.BeforeTrucComparison(secondCard, firstCard, secondSide, context);
            }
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
                int firstEffectCount = 0;
                int secondEffectCount = 0;

                // Modificaciones específicas de carta
                if (!firstOwnSilenced && firstCard?.Modifier != null)
                {
                    int updated = firstCard.Modifier.ModifyPower(firstCard, secondCard, firstSide, context, firstPower);
                    if (updated != firstPower) firstEffectCount++;
                    firstPower = updated;
                }

                if (!secondOwnSilenced && secondCard?.Modifier != null)
                {
                    int updated = secondCard.Modifier.ModifyPower(secondCard, firstCard, secondSide, context, secondPower);
                    if (updated != secondPower) secondEffectCount++;
                    secondPower = updated;
                }

                // Modificaciones de Reyes pasivos activos (excluyendo Balatro, que se evalúa tras contar efectos)
                firstPower = ApplyActiveKingsPower(firstCard, secondCard, firstSide, context, firstPower, ref firstEffectCount);
                secondPower = ApplyActiveKingsPower(secondCard, firstCard, secondSide, context, secondPower, ref secondEffectCount);

                // Aplicar penalizaciones y bonificaciones pendientes de turnos previos
                if (context != null)
                {
                    firstPower = ApplyPendingModifiers(firstCard, firstSide, firstPower, context, ref firstEffectCount);
                    secondPower = ApplyPendingModifiers(secondCard, secondSide, secondPower, context, ref secondEffectCount);
                }

                // Rey Balatro: +1 nivel por cada efecto a partir del 2.º (sin contarse a sí mismo)
                firstPower = ApplyBalatroKingBonus(firstSide, context, firstPower, firstEffectCount);
                secondPower = ApplyBalatroKingBonus(secondSide, context, secondPower, secondEffectCount);

                // Ike: duplica los efectos sobre sí mismo y divide a la mitad los efectos sobre el rival
                bool firstIsIke = !firstOwnSilenced && firstCard?.Modifier is IkeAetherModifier;
                bool secondIsIke = !secondOwnSilenced && secondCard?.Modifier is IkeAetherModifier;
                if (firstIsIke || secondIsIke)
                {
                    float firstMult = (firstIsIke ? IkeAetherModifier.SelfEffectMultiplier : 1f) *
                                      (secondIsIke ? IkeAetherModifier.OpponentEffectMultiplier : 1f);
                    float secondMult = (secondIsIke ? IkeAetherModifier.SelfEffectMultiplier : 1f) *
                                       (firstIsIke ? IkeAetherModifier.OpponentEffectMultiplier : 1f);

                    int firstDelta = firstPower - firstBasePower;
                    int secondDelta = secondPower - secondBasePower;

                    firstPower = Math.Max(0, firstBasePower + (int)Math.Round(firstDelta * firstMult, MidpointRounding.AwayFromZero));
                    secondPower = Math.Max(0, secondBasePower + (int)Math.Round(secondDelta * secondMult, MidpointRounding.AwayFromZero));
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
            string hourglassMessage = TickHourglassesWithMessage(context, firstSide, secondSide);

            // Hook OnTrucResolved (respetando aplazamiento de Dio Brando y anulación de Pikachu) + Reyes activos
            if (!firstOwnSilenced)
            {
                InvokeOnTrucResolved(firstCard, secondCard, firstSide, context, ref result);
            }
            if (!secondOwnSilenced)
            {
                InvokeOnTrucResolved(secondCard, firstCard, secondSide, context, ref result);
            }
            InvokeActiveKingsOnResolved(firstCard, secondCard, firstSide, context, ref result);
            InvokeActiveKingsOnResolved(secondCard, firstCard, secondSide, context, ref result);

            if (!string.IsNullOrEmpty(hourglassMessage))
            {
                AppendSpecialMessage(ref result, hourglassMessage);
            }

            if (context != null)
            {
                context.LastTrucWinner = result.Winner;
            }

            return result;
        }

        private static string TickHourglassesWithMessage(TrucContext context, int firstSide, int secondSide)
        {
            if (context == null) return null;

            string msg1 = TickSingleHourglass(context, firstSide);
            string msg2 = secondSide != firstSide ? TickSingleHourglass(context, secondSide) : null;

            if (!string.IsNullOrEmpty(msg1) && !string.IsNullOrEmpty(msg2))
                return $"{msg1} | {msg2}";
            return !string.IsNullOrEmpty(msg1) ? msg1 : msg2;
        }

        private static string TickSingleHourglass(TrucContext context, int side)
        {
            int before = context.GetHourglassRemaining(side);
            if (before <= 0) return null;

            bool completed = context.TickHourglass(side, RelojArenaModifier.CompletionBonus);
            int remaining = context.GetHourglassRemaining(side);
            string actor = side == ScoreBoard.Player ? "Reloj de arena" : "Reloj de arena (Rival)";

            if (completed)
            {
                return side == ScoreBoard.Player
                    ? $"{actor}: ¡cuenta atrás completada! Tu siguiente carta sube +2 niveles."
                    : $"{actor}: ¡cuenta atrás completada! Su siguiente carta sube +2 niveles.";
            }

            string bazaWord = remaining == 1 ? "baza" : "bazas";
            return $"{actor}: falta {(remaining == 1 ? "1 baza" : $"{remaining} {bazaWord}")} para +2 niveles.";
        }

        private static void AppendSpecialMessage(ref TrucResult result, string extra)
        {
            if (string.IsNullOrWhiteSpace(extra)) return;
            string combined = string.IsNullOrWhiteSpace(result.SpecialMessage)
                ? extra
                : $"{result.SpecialMessage} | {extra}";
            result = new TrucResult(
                result.Winner,
                result.IsTie,
                combined,
                result.InstantMatchOver,
                result.MatchWinner,
                result.InstantHandOver,
                result.HandWinner);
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

        private static int ApplyActiveKingsPower(CardModel card, CardModel opponentCard, int side, TrucContext context, int power, ref int effectCount)
        {
            if (context == null || context.IsKingDisabled(side)) return power;
            var kings = context.GetActiveKings(side);
            for (int i = 0; i < kings.Count; i++)
            {
                ICardModifier mod = kings[i]?.Modifier;
                if (mod == null || mod is BalatroComboModifier) continue;

                int updated = mod.ModifyPower(card, opponentCard, side, context, power);
                if (updated != power) effectCount++;
                power = updated;
            }
            return power;
        }

        private static int ApplyBalatroKingBonus(int side, TrucContext context, int power, int effectCount)
        {
            if (context == null || context.IsKingDisabled(side)) return power;
            var kings = context.GetActiveKings(side);
            for (int i = 0; i < kings.Count; i++)
            {
                if (kings[i]?.Modifier is BalatroComboModifier)
                {
                    power += BalatroComboModifier.CalculateBonus(effectCount);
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

        private static int ApplyPendingModifiers(CardModel card, int side, int power, TrucContext context, ref int effectCount)
        {
            // Comprobar marca de palo debilitado (Dullahan / Basilisco)
            var markedSuit = context.GetMarkedWeakSuit(side);
            if (markedSuit.HasValue && card != null && card.HasSuit && card.Suit == markedSuit.Value)
            {
                context.ConsumeMarkedWeakSuit(side);
                if (!context.ConsumePenaltyShield(side))
                {
                    power = System.Math.Max(0, power - 10);
                    effectCount++;
                }
            }

            int penalty = context.GetPendingPowerPenalty(side);
            if (penalty > 0)
            {
                context.ConsumePowerPenalty(side);
                if (!context.ConsumePenaltyShield(side))
                {
                    power = System.Math.Max(0, power - penalty);
                    effectCount++;
                }
            }

            int bonus = context.GetPendingPowerBonus(side);
            if (bonus > 0)
            {
                power += bonus;
                effectCount++;
                context.ConsumePowerBonus(side);
            }

            if (context.TryGetPendingFamilyPowerBonus(side, out CardFamily requiredFamily, out int familyBonus))
            {
                context.ConsumePendingFamilyPowerBonus(side);
                if (card != null && card.Family == requiredFamily && familyBonus > 0)
                {
                    power += familyBonus;
                    effectCount++;
                }
            }

            return power;
        }

        private static void InvokeOnTrucResolved(CardModel self, CardModel opponent, int side, TrucContext context, ref TrucResult result)
        {
            if (self?.Modifier == null) return;
            if (result.InstantMatchOver) return;
            if (result.InstantHandOver && self.Modifier is CoinFlipModifier) return;

            if (context != null && context.ConsumeDelayedEffect(side))
            {
                result = new TrucResult(
                    result.Winner,
                    result.IsTie,
                    "El Mundo Detenido: efecto rival aplazado por Dio Brando.",
                    result.InstantMatchOver,
                    result.MatchWinner,
                    result.InstantHandOver,
                    result.HandWinner);
                return;
            }

            TrucResult prev = result;
            self.Modifier.OnTrucResolved(self, opponent, side, context, ref result);

            // Proteger fines instantáneos de duelo o mano frente a modificadores posteriores que reconstruyan TrucResult
            if (prev.InstantMatchOver && !result.InstantMatchOver)
            {
                result = new TrucResult(
                    prev.Winner,
                    prev.IsTie,
                    !string.IsNullOrWhiteSpace(prev.SpecialMessage) ? prev.SpecialMessage : result.SpecialMessage,
                    instantMatchOver: true,
                    matchWinner: prev.MatchWinner,
                    instantHandOver: prev.InstantHandOver,
                    handWinner: prev.HandWinner);
            }
            else if (prev.InstantHandOver && !result.InstantMatchOver && !result.InstantHandOver)
            {
                result = new TrucResult(
                    prev.Winner,
                    prev.IsTie,
                    !string.IsNullOrWhiteSpace(prev.SpecialMessage) ? prev.SpecialMessage : result.SpecialMessage,
                    instantMatchOver: false,
                    matchWinner: -1,
                    instantHandOver: true,
                    handWinner: prev.HandWinner);
            }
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
            int matchWinner = -1,
            bool instantHandOver = false,
            int handWinner = -1)
        {
            Winner = winner;
            IsTie = isTie;
            SpecialMessage = specialMessage;
            InstantMatchOver = instantMatchOver;
            MatchWinner = matchWinner;
            InstantHandOver = instantHandOver;
            HandWinner = handWinner;
        }

        public static TrucResult Tie => new TrucResult(-1, true);

        /// <summary>0 = jugador, 1 = rival, -1 = parda.</summary>
        public int Winner { get; }
        public bool IsTie { get; }
        public string SpecialMessage { get; }
        public bool InstantMatchOver { get; }
        public int MatchWinner { get; }
        public bool InstantHandOver { get; }
        public int HandWinner { get; }
    }
}
