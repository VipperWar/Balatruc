using System;
using System.Collections.Generic;
using Balatruc.Core.Cards.Special;
using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards
{
    /// <summary>
    /// Envit: dos cartas del mismo palo = 20 + suma; con tres del mismo palo, las dos más altas; si no, la carta más alta. El As vale 1.
    /// Ignora cartas que no cuenten para el envit según las especificaciones de cartas especiales. Cuenta el palo del envit
    /// de cada carta (CardModel.EnvitSuit), que solo difiere del real si se ha pintado con el Rotulador permanente.
    /// También soporta el cálculo efectivo teniendo en cuenta cartas especiales y Reyes pasivos activos.
    /// </summary>
    public static class EnvitCalculator
    {
        public static int Calculate(params CardModel[] hand) => Calculate((IReadOnlyList<CardModel>)hand);

        public static int Calculate(IReadOnlyList<CardModel> hand)
        {
            if (hand == null) throw new ArgumentNullException(nameof(hand));
            if (hand.Count == 0) throw new ArgumentException("El envit necesita al menos una carta.", nameof(hand));

            return CalculateBase(hand, treatAllAsSameSuit: false);
        }

        /// <summary>
        /// Calcula el Envit efectivo de un bando aplicando todos los efectos pasivos de Reyes
        /// (ej. Arceus, Quesito Trivial) y efectos de cartas especiales activas en la mano
        /// (ej. Quetzalcóatl, Edward Elric, Camaleón, Dementor) así como deltas pendientes en <paramref name="context"/>.
        /// </summary>
        public static int CalculateEffective(
            IReadOnlyList<CardModel> hand,
            int side,
            TrucContext context,
            IReadOnlyList<CardModel> opponentHand = null)
        {
            if (hand == null) throw new ArgumentNullException(nameof(hand));
            if (hand.Count == 0) throw new ArgumentException("El envit necesita al menos una carta.", nameof(hand));

            bool kingsDisabled = context != null && context.IsKingDisabled(side);
            IReadOnlyList<CardModel> kings = (!kingsDisabled && context != null)
                ? context.GetActiveKings(side)
                : Array.Empty<CardModel>();

            bool hasArceus = false;
            int deportesEnvitBonus = 0;
            for (int i = 0; i < kings.Count; i++)
            {
                if (kings[i] == null) continue;
                if (string.Equals(kings[i].Id, ArceusMultitypeModifier.CardId, StringComparison.OrdinalIgnoreCase))
                {
                    hasArceus = true;
                }
                else if (string.Equals(kings[i].Id, SeleccionEspanolaModifier.CardId, StringComparison.OrdinalIgnoreCase))
                {
                    deportesEnvitBonus += SeleccionEspanolaModifier.DeportesEnvitBonus;
                }
            }

            int total = CalculateBase(hand, treatAllAsSameSuit: hasArceus, deportesEnvitBonus: deportesEnvitBonus);

            // Modificadores de Envit de las cartas propias de la mano
            for (int i = 0; i < hand.Count; i++)
            {
                CardModel card = hand[i];
                if (card?.Modifier == null) continue;
                // Dementor reduce el Envit del rival, no el del dueño.
                if (card.Modifier is DementorDrainModifier) continue;

                total = card.Modifier.ModifyEnvitPoints(card, side, context, total);
            }

            // Modificadores de Envit de los Reyes pasivos activos de este bando
            for (int i = 0; i < kings.Count; i++)
            {
                CardModel king = kings[i];
                if (king?.Modifier == null) continue;

                if (king.Modifier is QuesitoTrivialModifier)
                {
                    var uniqueFamilies = new HashSet<CardFamily>();
                    IReadOnlyList<CardModel> played = context?.GetPlayedCards(side);
                    if (played != null && played.Count > 0)
                    {
                        for (int p = 0; p < played.Count; p++)
                            if (played[p] != null) uniqueFamilies.Add(played[p].Family);
                    }
                    else
                    {
                        for (int h = 0; h < hand.Count; h++)
                            if (hand[h] != null) uniqueFamilies.Add(hand[h].Family);
                    }

                    if (uniqueFamilies.Count > 0)
                        total += uniqueFamilies.Count * QuesitoTrivialModifier.BonusPerFamily;
                }
                else
                {
                    total = king.Modifier.ModifyEnvitPoints(king, side, context, total);
                }
            }

            // Efecto de drenaje de Dementor si el rival lo tiene activo en su mano
            if (opponentHand != null)
            {
                int opponentSide = 1 - side;
                for (int i = 0; i < opponentHand.Count; i++)
                {
                    if (opponentHand[i]?.Modifier is DementorDrainModifier dementor &&
                        dementor.IsDrainActivated &&
                        !dementor.HasAppliedPendingDelta)
                    {
                        total = dementor.ModifyEnvitPoints(opponentHand[i], opponentSide, context, total);
                    }
                }
            }

            // Deltas pendientes acumulados en el contexto (ej. ActivateBeforeEnvit)
            if (context != null)
            {
                total += context.GetPendingEnvitDelta(side);
            }

            return Math.Max(0, total);
        }

        private static int CalculateBase(IReadOnlyList<CardModel> hand, bool treatAllAsSameSuit, int deportesEnvitBonus = 0)
        {
            if (treatAllAsSameSuit)
            {
                int count = 0;
                int highest = 0;
                int second = 0;
                for (int i = 0; i < hand.Count; i++)
                {
                    if (hand[i] == null || !hand[i].CountsForEnvit) continue;
                    count++;
                    int value = GetEffectiveEnvitValue(hand[i], deportesEnvitBonus);
                    if (value >= highest) { second = highest; highest = value; }
                    else if (value > second) second = value;
                }

                if (count >= 2) return 20 + highest + second;
                return highest;
            }

            int best = 0;
            foreach (Suit suit in Enum.GetValues(typeof(Suit)))
            {
                int count = 0;
                int highest = 0;
                int second = 0;
                for (int i = 0; i < hand.Count; i++)
                {
                    CardModel card = hand[i];
                    if (card == null || !card.CountsForEnvit) continue;

                    Suit? effectiveSuit = GetEffectiveEnvitSuit(card);
                    if (!effectiveSuit.HasValue || effectiveSuit.Value != suit) continue;

                    count++;
                    int value = GetEffectiveEnvitValue(card, deportesEnvitBonus);
                    if (value >= highest) { second = highest; highest = value; }
                    else if (value > second) second = value;
                }

                if (count >= 2) best = Math.Max(best, 20 + highest + second);
            }

            if (best > 0) return best;
            int highCard = 0;
            for (int i = 0; i < hand.Count; i++)
            {
                if (hand[i] != null && hand[i].CountsForEnvit)
                {
                    highCard = Math.Max(highCard, GetEffectiveEnvitValue(hand[i], deportesEnvitBonus));
                }
            }
            return highCard;
        }

        private static int GetEffectiveEnvitValue(CardModel card, int deportesEnvitBonus)
        {
            int value = card.EnvitValue;
            if (deportesEnvitBonus > 0 && card.Family == CardFamily.Deportes)
            {
                value += deportesEnvitBonus;
            }
            return value;
        }

        private static Suit? GetEffectiveEnvitSuit(CardModel card)
        {
            if (card.Modifier is CamaleonSuitModifier camaleon && camaleon.CopiedSuit.HasValue)
            {
                return camaleon.CopiedSuit.Value;
            }

            return card.HasSuit ? card.EnvitSuit : (Suit?)null;
        }

        public static int Winner(int playerEnvit, int opponentEnvit, int mano)
        {
            if (mano != 0 && mano != 1) throw new ArgumentOutOfRangeException(nameof(mano));
            if (playerEnvit == opponentEnvit) return mano;
            return playerEnvit > opponentEnvit ? 0 : 1;
        }
    }
}
