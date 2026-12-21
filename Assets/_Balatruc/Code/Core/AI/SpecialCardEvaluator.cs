using System;
using System.Collections.Generic;
using Balatruc.Core.Cards;
using Balatruc.Core.Cards.Special;
using Balatruc.Core.Truc;

namespace Balatruc.Core.AI
{
    /// <summary>
    /// Evalúa el poder efectivo, el potencial planificado y el momento táctico óptimo
    /// de las cartas especiales (y bonos/penalizaciones de <see cref="TrucContext"/>) sin mutar
    /// el estado real de la mano ni espiar cartas ocultas del rival.
    /// </summary>
    internal static class SpecialCardEvaluator
    {
        /// <summary>
        /// Devuelve true si la mano actual, la carta en mesa o el contexto contienen
        /// cartas especiales o bonos/penalizaciones pendientes que requieran evaluación condicional.
        /// </summary>
        public static bool HasRelevantSpecialContext(
            IReadOnlyList<CardModel> myCards,
            CardModel enemyPlayedCardInTruc,
            TrucHand hand,
            int selfSide)
        {
            if (enemyPlayedCardInTruc != null && enemyPlayedCardInTruc.IsSpecial)
                return true;

            if (myCards != null)
            {
                for (int i = 0; i < myCards.Count; i++)
                {
                    if (myCards[i] != null && (myCards[i].IsSpecial || myCards[i].Modifier != null))
                        return true;
                }
            }

            if (hand?.Context != null)
            {
                int enemySide = 1 - selfSide;
                if (hand.Context.GetPendingPowerBonus(selfSide) > 0 ||
                    hand.Context.GetPendingPowerPenalty(selfSide) > 0 ||
                    hand.Context.GetPendingPowerBonus(enemySide) > 0 ||
                    hand.Context.GetPendingPowerPenalty(enemySide) > 0)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Calcula el poder efectivo real de jugar <paramref name="card"/> en la baza ACTUAL,
        /// teniendo en cuenta sus condiciones de modificador y los bonos/penalizaciones pendientes.
        /// </summary>
        public static int GetImmediateEffectivePower(
            CardModel card,
            CardModel enemyPlayedCardInTruc,
            TrucHand hand,
            NpcDecisionContext context,
            int selfSide)
        {
            if (card == null) return 0;

            int trucIndex = hand.TrucWinners.Count;
            int myScore = context.GetScore(selfSide);
            int enemyScore = context.GetScore(1 - selfSide);
            bool isLosingMatch = myScore < enemyScore;
            bool lostLastTruc = hand.Context != null &&
                                 hand.Context.LastTrucWinner >= 0 &&
                                 hand.Context.LastTrucWinner != selfSide;

            int power = TrucPowerTable.GetPower(card);
            bool ignoresOwnPenalty = false;
            string modId = card.Modifier?.Id;

            if (!string.IsNullOrEmpty(modId))
            {
                switch (modId)
                {
                    case AlcarazReturnModifier.CardId:
                        if (enemyPlayedCardInTruc != null)
                            power += AlcarazReturnModifier.ReturnBonus;
                        break;

                    case AlonsoPitstopModifier.CardId:
                        if (trucIndex == 0)
                            power = 0;
                        break;

                    case BilesRoutineModifier.CardId:
                        power = BilesRoutineModifier.PerfectPower;
                        break;

                    case DittoTransformModifier.CardId:
                        power = enemyPlayedCardInTruc != null
                            ? GetEnemyEffectivePowerOnTable(enemyPlayedCardInTruc, card, hand, context, 1 - selfSide)
                            : 0;
                        break;

                    case JordanClutchModifier.CardId:
                        if (trucIndex >= 2)
                            power += JordanClutchModifier.BonusPower;
                        break;

                    case LeeroyJenkinsModifier.CardId:
                        if (trucIndex == 0)
                            power += LeeroyJenkinsModifier.BonusPower;
                        break;

                    case LuffyGearFifthModifier.CardId:
                        power = Math.Max(power, GetHighestNormalPlayedPower(hand, selfSide));
                        break;

                    case MessiComebackModifier.CardId:
                        if (isLosingMatch)
                            power = MessiComebackModifier.AutoWinPower;
                        break;

                    case NadalComebackModifier.CardId:
                        if (lostLastTruc)
                        {
                            power += NadalComebackModifier.BonusPower;
                            ignoresOwnPenalty = true;
                        }
                        break;

                    case QuetzalcoatlRenewalModifier.CardId:
                        if (trucIndex >= 2 || isLosingMatch)
                            power += QuetzalcoatlRenewalModifier.BonusPower;
                        break;

                    case UnoReverseModifier.CardId:
                        // UNO Reverse invierte la comparación; con poder 0 vence a cualquier carta con poder > 0
                        if (enemyPlayedCardInTruc != null)
                        {
                            int enemyEff = GetEnemyEffectivePowerOnTable(enemyPlayedCardInTruc, card, hand, context, 1 - selfSide);
                            return enemyEff > 0 ? Math.Max(105, enemyEff + 5) : 0;
                        }
                        return 105;

                    default:
                        // Fallback seguro para modificadores puros adicionales (sin mutar hand.Context real)
                        if (card.Modifier != null)
                        {
                            TrucContext probe = CreateReadOnlyProbeContext(hand, context);
                            power = card.Modifier.ModifyPower(card, enemyPlayedCardInTruc, selfSide, probe, power);
                        }
                        break;
                }
            }

            // Aplicar penalizaciones y bonos pendientes del contexto (excepto cartas sacrificio de poder 0 que no se benefician)
            if (hand.Context != null)
            {
                if (!ignoresOwnPenalty)
                {
                    int penalty = hand.Context.GetPendingPowerPenalty(selfSide);
                    if (penalty > 0)
                    {
                        power = Math.Max(0, power - penalty);
                    }
                }

                int bonus = hand.Context.GetPendingPowerBonus(selfSide);
                if (bonus > 0)
                {
                    power += bonus;
                }
            }

            return power;
        }

        /// <summary>
        /// Calcula el poder efectivo real de la carta que el oponente ya colocó en la mesa en esta baza.
        /// </summary>
        public static int GetEnemyEffectivePowerOnTable(
            CardModel enemyCard,
            CardModel ourResponseCard,
            TrucHand hand,
            NpcDecisionContext context,
            int enemySide)
        {
            if (enemyCard == null) return 0;

            int trucIndex = hand.TrucWinners.Count;
            int enemyScore = context.GetScore(enemySide);
            int myScore = context.GetScore(1 - enemySide);
            bool enemyLosingMatch = enemyScore < myScore;
            bool enemyLostLastTruc = hand.Context != null &&
                                      hand.Context.LastTrucWinner >= 0 &&
                                      hand.Context.LastTrucWinner != enemySide;

            int power = TrucPowerTable.GetPower(enemyCard);
            bool ignoresPenalty = false;
            string modId = enemyCard.Modifier?.Id;

            if (!string.IsNullOrEmpty(modId))
            {
                switch (modId)
                {
                    case AlonsoPitstopModifier.CardId:
                        if (trucIndex == 0) power = 0;
                        break;
                    case BilesRoutineModifier.CardId:
                        power = BilesRoutineModifier.PerfectPower;
                        break;
                    case JordanClutchModifier.CardId:
                        if (trucIndex >= 2) power += JordanClutchModifier.BonusPower;
                        break;
                    case LeeroyJenkinsModifier.CardId:
                        if (trucIndex == 0) power += LeeroyJenkinsModifier.BonusPower;
                        break;
                    case LuffyGearFifthModifier.CardId:
                        power = Math.Max(power, GetHighestNormalPlayedPower(hand, enemySide));
                        break;
                    case MessiComebackModifier.CardId:
                        if (enemyLosingMatch) power = MessiComebackModifier.AutoWinPower;
                        break;
                    case NadalComebackModifier.CardId:
                        if (enemyLostLastTruc)
                        {
                            power += NadalComebackModifier.BonusPower;
                            ignoresPenalty = true;
                        }
                        break;
                    case QuetzalcoatlRenewalModifier.CardId:
                        if (trucIndex >= 2 || enemyLosingMatch) power += QuetzalcoatlRenewalModifier.BonusPower;
                        break;
                }
            }

            if (hand.Context != null)
            {
                if (!ignoresPenalty)
                {
                    int penalty = hand.Context.GetPendingPowerPenalty(enemySide);
                    if (penalty > 0) power = Math.Max(0, power - penalty);
                }

                // Ladrón de Catán anula el bono pendiente del rival
                bool blockedByCatan = ourResponseCard?.Modifier?.Id == LadronCatanModifier.CardId;
                if (!blockedByCatan)
                {
                    int bonus = hand.Context.GetPendingPowerBonus(enemySide);
                    if (bonus > 0) power += bonus;
                }
            }

            return power;
        }

        /// <summary>
        /// Evalúa si jugar <paramref name="ourCard"/> contra <paramref name="enemyCard"/> gana (1), empata (0) o pierde (-1) la baza.
        /// Tiene en cuenta UNO Reverse, Ditto, Ladrón de Catán, bonos y penalizaciones pendientes.
        /// </summary>
        public static int ComparePlayOutcome(
            CardModel ourCard,
            CardModel enemyCard,
            TrucHand hand,
            NpcDecisionContext context,
            int selfSide)
        {
            bool inverted = (ourCard?.Modifier?.Id == UnoReverseModifier.CardId) ||
                            (enemyCard?.Modifier?.Id == UnoReverseModifier.CardId);

            if (inverted)
            {
                // Con UNO Reverse gana el poder real más bajo (sin sustituir UNO Reverse por 105)
                int ourRaw = GetRawComparisonPower(ourCard, enemyCard, hand, context, selfSide);
                int enemyRaw = GetEnemyEffectivePowerOnTable(enemyCard, ourCard, hand, context, 1 - selfSide);
                if (ourRaw == enemyRaw) return 0;
                return ourRaw < enemyRaw ? 1 : -1;
            }

            // Ditto en segundo lugar iguala exactamente el poder del rival (salvo bonos/penalizaciones propios)
            int ourPower = GetImmediateEffectivePower(ourCard, enemyCard, hand, context, selfSide);
            int enemyPower = GetEnemyEffectivePowerOnTable(enemyCard, ourCard, hand, context, 1 - selfSide);
            return ourPower.CompareTo(enemyPower);
        }

        /// <summary>
        /// Estima el poder PLANIFICADO de <paramref name="card"/> considerando que la IA puede
        /// jugarla en su baza óptima o tras preparar el combo (ej. guardar Jordan/Quetzalcóatl para baza 3,
        /// cargar Luffy con otra carta normal de la mano, o usar Ditto tras ganar la 1ª).
        /// </summary>
        public static int GetPlannedCardPower(
            CardModel card,
            IReadOnlyList<CardModel> myHand,
            TrucHand hand,
            NpcDecisionContext context,
            int selfSide,
            double planningSkill)
        {
            if (card == null) return 0;

            int immediate = GetImmediateEffectivePower(card, enemyPlayedCardInTruc: null, hand, context, selfSide);
            int trucIndex = hand.TrucWinners.Count;
            int myWins = selfSide == ScoreBoard.Player ? hand.PlayerTrucWins : hand.OpponentTrucWins;
            int enemyScore = context.GetScore(1 - selfSide);
            int myScore = context.GetScore(selfSide);
            bool isLosingMatch = myScore < enemyScore;
            string modId = card.Modifier?.Id;

            if (string.IsNullOrEmpty(modId))
            {
                return immediate;
            }

            int potential = immediate;

            switch (modId)
            {
                case JordanClutchModifier.CardId:
                    // Si aún podemos guardarlo para baza 3, su valor planificado se acerca a 100
                    if (trucIndex < 2 && myHand.Count >= 2)
                    {
                        potential = Math.Max(potential, TrucPowerTable.GetPower(card) + JordanClutchModifier.BonusPower - 3);
                    }
                    break;

                case QuetzalcoatlRenewalModifier.CardId:
                    // Si aún podemos guardarlo para baza 3 (o ya perdemos), vale 120
                    if (isLosingMatch)
                    {
                        potential = Math.Max(potential, TrucPowerTable.GetPower(card) + QuetzalcoatlRenewalModifier.BonusPower);
                    }
                    else if (trucIndex < 2 && myHand.Count >= 2)
                    {
                        potential = Math.Max(potential, TrucPowerTable.GetPower(card) + QuetzalcoatlRenewalModifier.BonusPower - 4);
                    }
                    break;

                case LuffyGearFifthModifier.CardId:
                    // Si tenemos cartas normales fuertes en mano que podemos jugar antes, Luffy copiará ese poder
                    int bestPlayableNormal = Math.Max(
                        GetHighestNormalPlayedPower(hand, selfSide),
                        GetHighestNormalInHandPower(myHand, card));
                    if (bestPlayableNormal > potential && myHand.Count >= 2)
                    {
                        // Pequeño descuento porque requiere jugarse después de la carta normal
                        potential = Math.Max(potential, bestPlayableNormal - 2);
                    }
                    break;

                case AlcarazReturnModifier.CardId:
                    // En promedio tiene buenas opciones de jugarse en 2º lugar (+10)
                    potential = Math.Max(potential, TrucPowerTable.GetPower(card) + 6);
                    break;

                case DittoTransformModifier.CardId:
                    // Si ya ganamos la 1ª baza, Ditto en 2º lugar empata y gana la mano -> valor equivalente a brava alta
                    if (myWins >= 1)
                        potential = Math.Max(potential, TrucPowerTable.SevenEspadasPower);
                    else if (myHand.Count >= 2)
                        potential = Math.Max(potential, 78);
                    break;

                case NadalComebackModifier.CardId:
                    // Si todavía puede activarse tras perder una baza
                    if (trucIndex < 2)
                        potential = Math.Max(potential, TrucPowerTable.GetPower(card) + 5);
                    break;

                case BlackLotusModifier.CardId:
                case CreeperExplosionModifier.CardId:
                case UnoPlusFourModifier.CardId:
                case AlonsoPitstopModifier.CardId:
                    // Cartas de sacrificio/setup: tienen valor si todavía quedan bazas después para aprovechar el +15/-20
                    if (trucIndex < 2 && myHand.Count >= 2)
                    {
                        int setupMagnitude = GetSetupBonusOrPenaltyMagnitude(modId);
                        // Si ya ganamos 1ª baza, sacrificar la 2ª para entrar con +15/-20 en la 3ª es fuertísimo
                        if (trucIndex == 1 && myWins >= 1)
                            potential = Math.Max(potential, 75 + setupMagnitude / 2);
                        else if (trucIndex == 0)
                            potential = Math.Max(potential, 55 + setupMagnitude / 2);
                    }
                    break;

                case UnoPlusTwoModifier.CardId:
                case VioletLetterModifier.CardId:
                case DullahanMarkModifier.CardId:
                    // Cartas que además de pelear la baza dejan un +10 / -10 / -25 para la siguiente
                    if (trucIndex < 2 && myHand.Count >= 2)
                    {
                        potential = Math.Max(potential, immediate + 6);
                    }
                    break;

                case BlueShellModifier.CardId:
                    // Si vamos perdiendo por >= 3, quitar 2 puntos al rival vale bastante aunque pierda la baza
                    if (enemyScore - myScore >= 3 && (trucIndex == 0 || (trucIndex == 1 && myWins >= 1)))
                    {
                        potential = Math.Max(potential, 72);
                    }
                    break;
            }

            // Interpolar entre poder inmediato y planificado según la habilidad de la IA
            double weight = Math.Max(0.0, Math.Min(1.0, planningSkill));
            return (int)Math.Round(immediate + (potential - immediate) * weight);
        }

        /// <summary>
        /// Evalúa un ajuste de prioridad táctica para elegir QUÉ carta jugar AHORA (positivo = jugar ahora,
        /// negativo = guardar para más adelante). Permite que la IA media-alta planifique combos y condiciones.
        /// </summary>
        public static double GetCardPlayTimingScore(
            CardModel card,
            IReadOnlyList<CardModel> myHand,
            CardModel enemyPlayedCardInTruc,
            TrucHand hand,
            NpcDecisionContext context,
            int selfSide)
        {
            if (card == null) return 0.0;

            int trucIndex = hand.TrucWinners.Count;
            int myWins = selfSide == ScoreBoard.Player ? hand.PlayerTrucWins : hand.OpponentTrucWins;
            int enemyWins = selfSide == ScoreBoard.Player ? hand.OpponentTrucWins : hand.PlayerTrucWins;
            bool firstWasParda = trucIndex >= 1 && hand.TrucWinners[0] == -1;
            bool losingThisTrucLosesHand = enemyWins >= 1 || firstWasParda || trucIndex == 2;
            bool winningThisTrucWinsHand = myWins >= 1 || firstWasParda || trucIndex == 2;
            bool isResponding = enemyPlayedCardInTruc != null;

            int myScore = context.GetScore(selfSide);
            int enemyScore = context.GetScore(1 - selfSide);
            bool isLosingMatch = myScore < enemyScore;
            bool lostLastTruc = hand.Context != null &&
                                 hand.Context.LastTrucWinner >= 0 &&
                                 hand.Context.LastTrucWinner != selfSide;

            double score = 0.0;
            string modId = card.Modifier?.Id;

            // Si tenemos a Luffy Gear Fifth en mano (y aún no hemos jugado una carta normal alta),
            // priorizar jugar nuestra carta normal más alta ANTES que Luffy para cargarlo.
            if (!card.IsSpecial && HasCardWithModifier(myHand, LuffyGearFifthModifier.CardId))
            {
                int alreadyPlayedNormal = GetHighestNormalPlayedPower(hand, selfSide);
                int cardBase = TrucPowerTable.GetPower(card);
                if (cardBase > alreadyPlayedNormal && trucIndex < 2)
                {
                    score += (cardBase >= 90 ? 35.0 : 18.0);
                }
            }

            // Si tenemos un bono pendiente (+10/+15), no malgastarlo en cartas de sacrificio de poder 0
            if (hand.Context != null && hand.Context.GetPendingPowerBonus(selfSide) > 0)
            {
                if (IsZeroPowerSacrificeCard(modId, trucIndex))
                {
                    score -= 40.0;
                }
                else
                {
                    score += 8.0;
                }
            }

            if (string.IsNullOrEmpty(modId))
            {
                return score;
            }

            switch (modId)
            {
                case LeeroyJenkinsModifier.CardId:
                    // Leeroy brilla en baza 1 (+15 -> 95); después baja a 80
                    if (trucIndex == 0) score += 32.0;
                    break;

                case JordanClutchModifier.CardId:
                    // Guardar Jordan para baza 3 (+20 -> 100), salvo que haga falta ganar esta baza decisiva
                    if (trucIndex < 2 && !losingThisTrucLosesHand)
                        score -= 28.0;
                    else if (trucIndex >= 2)
                        score += 25.0;
                    break;

                case QuetzalcoatlRenewalModifier.CardId:
                    // Si ya vamos perdiendo el duelo vale 120 ya; si no, intentar guardarlo para baza 3 (+20)
                    if (!isLosingMatch && trucIndex < 2 && !losingThisTrucLosesHand)
                        score -= 24.0;
                    else if (trucIndex >= 2 || isLosingMatch)
                        score += 20.0;
                    break;

                case LuffyGearFifthModifier.CardId:
                    int playedNormal = GetHighestNormalPlayedPower(hand, selfSide);
                    int inHandNormal = GetHighestNormalInHandPower(myHand, card);
                    if (playedNormal < inHandNormal && myHand.Count >= 2)
                    {
                        // Aún no hemos jugado la carta normal fuerte que lo carga -> ¡esperar!
                        score -= 55.0;
                    }
                    else if (playedNormal >= 80)
                    {
                        // Ya está cargado con una carta fuerte -> listo para usarse
                        score += 18.0;
                    }
                    break;

                case AlcarazReturnModifier.CardId:
                    if (isResponding)
                        score += 20.0; // Aprovecha el +10 al resto
                    else if (myHand.Count >= 2)
                        score -= 16.0; // Evitar abrir con Alcaraz si hay otra opción
                    break;

                case DittoTransformModifier.CardId:
                    if (!isResponding)
                    {
                        // Abrir con Ditto vale 0 -> evitar siempre que quede otra carta
                        score -= 60.0;
                    }
                    else if (myWins >= 1)
                    {
                        // Empatar tras ganar baza 1 gana la mano al instante (incluso contra As o Nadal)
                        score += 65.0;
                    }
                    else if (trucIndex == 0 && GetEnemyEffectivePowerOnTable(enemyPlayedCardInTruc, card, hand, context, 1 - selfSide) >= 97)
                    {
                        // Empatar baza 1 contra una brava del jugador sin gastar nuestra brava es excelente
                        score += 30.0;
                    }
                    else if (enemyWins >= 1)
                    {
                        // Si perdimos la 1ª, empatar pierde la mano -> evitar Ditto
                        score -= 40.0;
                    }
                    break;

                case NadalComebackModifier.CardId:
                    if (lostLastTruc || (hand.Context != null && hand.Context.GetPendingPowerPenalty(selfSide) > 0))
                    {
                        score += 28.0; // Aprovecha +10 y limpia penalizaciones
                    }
                    else if (trucIndex == 0 && myHand.Count >= 2)
                    {
                        // Pequeña preferencia por conservarlo por si perdemos una baza o nos meten debuff
                        score -= 6.0;
                    }
                    break;

                case LadronCatanModifier.CardId:
                    if (hand.Context != null && hand.Context.GetPendingPowerBonus(1 - selfSide) > 0)
                    {
                        score += 38.0; // Neutraliza el bono pendiente del jugador
                    }
                    break;

                case UnoReverseModifier.CardId:
                    if (isResponding)
                    {
                        int enemyPower = GetEnemyEffectivePowerOnTable(enemyPlayedCardInTruc, card, hand, context, 1 - selfSide);
                        // Fantástica contra cartas fuertes del jugador (>= 80)
                        if (enemyPower >= 90) score += 40.0;
                        else if (enemyPower >= 80) score += 22.0;
                        else if (enemyPower == 0) score -= 30.0;
                    }
                    else if (winningThisTrucWinsHand || losingThisTrucLosesHand)
                    {
                        score += 20.0;
                    }
                    break;

                case BlackLotusModifier.CardId:
                case CreeperExplosionModifier.CardId:
                case UnoPlusFourModifier.CardId:
                case AlonsoPitstopModifier.CardId:
                    if (losingThisTrucLosesHand || trucIndex >= 2)
                    {
                        // Sacrificar aquí pierde la mano o no deja siguiente baza -> evitar al máximo
                        score -= 70.0;
                    }
                    else if (trucIndex == 1 && myWins >= 1)
                    {
                        // ¡Jugada maestra! Ganamos 1ª, sacrificamos 2ª para entrar con +15/-20 en la 3ª decisiva
                        score += 68.0;
                    }
                    else if (trucIndex == 0)
                    {
                        // En baza 1 solo merece la pena sacrificar si tenemos 2 buenas cartas detrás (o vamos a perder baza 1 igual)
                        bool hasTwoStrongFollowUps = CountRemainingCardsAtLeast(myHand, card, 80) >= 2;
                        score += hasTwoStrongFollowUps ? 20.0 : -12.0;
                    }
                    break;

                case UnoPlusTwoModifier.CardId:
                case VioletLetterModifier.CardId:
                case DullahanMarkModifier.CardId:
                    // Dejan buff/debuff para la baza siguiente: mejor en baza 1 o baza 2 que en baza 3
                    if (trucIndex < 2)
                        score += 14.0;
                    else
                        score -= 6.0;
                    break;

                case BlueShellModifier.CardId:
                    if (enemyScore - myScore >= 3 && !losingThisTrucLosesHand)
                        score += 34.0; // Quita 2 tantos al rival sin perder la mano todavía
                    else
                        score -= 45.0; // Si no perdemos por >= 3 (o nos hace perder la mano), solo es un 0
                    break;

                case CoinFlipModifier.CardId:
                    // Todo o nada (decide la mano): útil para remontar una mano cuesta arriba, evitar si vamos ganando la mano
                    if (losingThisTrucLosesHand || (hand.TrucWinners.Count > 0 && myWins < enemyWins))
                        score += 18.0;
                    else if (myWins > enemyWins)
                        score -= 45.0;
                    else
                        score -= 12.0;
                    break;

                case RelojArenaModifier.CardId:
                    // Cuenta atrás de 2 bazas persistente entre manos: buena jugada de preparación si no hay ya uno corriendo
                    if (hand.Context == null || hand.Context.GetHourglassRemaining(selfSide) <= 0)
                        score += 14.0;
                    break;
            }

            return score;
        }

        /// <summary>
        /// Indica si la carta gana valor al ESPERAR a una baza o turno posterior (p. ej. Jordan/Quetzalcóatl para baza 3,
        /// Luffy hasta jugar una normal fuerte, Alcaraz/Ditto para jugar en 2º lugar), a diferencia de las cartas de
        /// setup/sacrificio cuyo valor requiere jugarlas antes de la última baza.
        /// </summary>
        public static bool NeedsToWaitForFutureBonus(
            CardModel card,
            IReadOnlyList<CardModel> myHand,
            TrucHand hand,
            NpcDecisionContext context,
            int selfSide)
        {
            string modId = card?.Modifier?.Id;
            if (string.IsNullOrEmpty(modId)) return false;

            int trucIndex = hand.TrucWinners.Count;
            bool isLosingMatch = context.GetScore(selfSide) < context.GetScore(1 - selfSide);

            return modId switch
            {
                JordanClutchModifier.CardId => trucIndex < 2,
                QuetzalcoatlRenewalModifier.CardId => trucIndex < 2 && !isLosingMatch,
                LuffyGearFifthModifier.CardId => GetHighestNormalPlayedPower(hand, selfSide) < GetHighestNormalInHandPower(myHand, card),
                AlcarazReturnModifier.CardId => true,
                DittoTransformModifier.CardId => true,
                _ => false
            };
        }

        public static bool IsZeroPowerSacrificeCard(string modId, int trucIndex)
        {
            if (string.IsNullOrEmpty(modId)) return false;
            return modId == BlackLotusModifier.CardId ||
                   modId == CreeperExplosionModifier.CardId ||
                   modId == UnoPlusFourModifier.CardId ||
                   modId == BlueShellModifier.CardId ||
                   (modId == AlonsoPitstopModifier.CardId && trucIndex == 0);
        }

        private static int GetSetupBonusOrPenaltyMagnitude(string modId) => modId switch
        {
            UnoPlusFourModifier.CardId => UnoPlusFourModifier.PenaltyValue,
            BlackLotusModifier.CardId => BlackLotusModifier.BonusPower,
            CreeperExplosionModifier.CardId => CreeperExplosionModifier.PenaltyValue,
            AlonsoPitstopModifier.CardId => AlonsoPitstopModifier.BonusPower,
            _ => 10
        };

        private static int GetRawComparisonPower(
            CardModel card,
            CardModel opponentCard,
            TrucHand hand,
            NpcDecisionContext context,
            int selfSide)
        {
            if (card?.Modifier?.Id == UnoReverseModifier.CardId)
            {
                int power = TrucPowerTable.GetPower(card);
                if (hand.Context != null)
                {
                    int penalty = hand.Context.GetPendingPowerPenalty(selfSide);
                    if (penalty > 0) power = Math.Max(0, power - penalty);
                    int bonus = hand.Context.GetPendingPowerBonus(selfSide);
                    if (bonus > 0) power += bonus;
                }
                return power;
            }

            return GetImmediateEffectivePower(card, opponentCard, hand, context, selfSide);
        }

        private static int GetHighestNormalPlayedPower(TrucHand hand, int side)
        {
            if (hand?.Context == null) return 0;
            IReadOnlyList<CardModel> played = hand.Context.GetPlayedCards(side);
            if (played == null || played.Count == 0) return 0;

            int highest = 0;
            for (int i = 0; i < played.Count; i++)
            {
                CardModel c = played[i];
                if (c != null && !c.IsSpecial)
                {
                    int p = TrucPowerTable.GetPower(c);
                    if (p > highest) highest = p;
                }
            }
            return highest;
        }

        private static int GetHighestNormalInHandPower(IReadOnlyList<CardModel> myHand, CardModel excludeCard)
        {
            if (myHand == null) return 0;
            int highest = 0;
            for (int i = 0; i < myHand.Count; i++)
            {
                CardModel c = myHand[i];
                if (c == null || ReferenceEquals(c, excludeCard) || c.IsSpecial) continue;
                int p = TrucPowerTable.GetPower(c);
                if (p > highest) highest = p;
            }
            return highest;
        }

        private static bool HasCardWithModifier(IReadOnlyList<CardModel> myHand, string modId)
        {
            if (myHand == null || string.IsNullOrEmpty(modId)) return false;
            for (int i = 0; i < myHand.Count; i++)
            {
                if (myHand[i]?.Modifier?.Id == modId) return true;
            }
            return false;
        }

        private static int CountRemainingCardsAtLeast(IReadOnlyList<CardModel> myHand, CardModel excludeCard, int minPower)
        {
            int count = 0;
            for (int i = 0; i < myHand.Count; i++)
            {
                CardModel c = myHand[i];
                if (c == null || ReferenceEquals(c, excludeCard)) continue;
                if (TrucPowerTable.GetPower(c) >= minPower) count++;
            }
            return count;
        }

        private static TrucContext CreateReadOnlyProbeContext(TrucHand hand, NpcDecisionContext context)
        {
            var probeBoard = new ScoreBoard(context.TargetScore);
            if (context.PlayerScore > 0) probeBoard.Add(ScoreBoard.Player, Math.Min(context.PlayerScore, context.TargetScore - 1));
            if (context.OpponentScore > 0) probeBoard.Add(ScoreBoard.Opponent, Math.Min(context.OpponentScore, context.TargetScore - 1));

            var probe = new TrucContext(probeBoard)
            {
                CurrentTrucIndex = hand.TrucWinners.Count,
                LastTrucWinner = hand.Context != null ? hand.Context.LastTrucWinner : -1
            };

            if (hand.Context != null)
            {
                var pCards = hand.Context.GetPlayedCards(ScoreBoard.Player);
                for (int i = 0; i < pCards.Count; i++) probe.RecordCardPlayed(ScoreBoard.Player, pCards[i]);
                var oCards = hand.Context.GetPlayedCards(ScoreBoard.Opponent);
                for (int i = 0; i < oCards.Count; i++) probe.RecordCardPlayed(ScoreBoard.Opponent, oCards[i]);
            }

            return probe;
        }
    }
}
