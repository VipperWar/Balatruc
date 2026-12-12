using System;
using System.Collections.Generic;
using Balatruc.Core.Cards;
using Balatruc.Core.Common;
using Balatruc.Core.Truc;

namespace Balatruc.Core.AI
{
    /// <summary>
    /// IA heurística de Truc con apuestas proactivas (Envit, Torne, Truc y subidas),
    /// faroles situacionales coherentes, slow-play, conteo de cartas vistas y lectura
    /// intra-partida del oponente. Mantiene su <see cref="NpcPersonality"/> fija durante todo el combate.
    /// </summary>
    public sealed class HeuristicNpcBrain : INpcBrain
    {
        public const int StandardMinPower = TrucPowerTable.FourPower;
        public const int AceOfSpadesPower = TrucPowerTable.AceEspadasPower;
        public const int StandardPowerSpan = AceOfSpadesPower - StandardMinPower;
        public const double MaxCardQuality = 2.0;
        public const double MaxHandStrength = 2.0;

        private readonly NpcPersonality personality;
        private readonly SeededRng rng;
        private readonly int selfSide;

        // Estado por mano (se reinicia al detectar una nueva instancia de TrucHand)
        private TrucHand trackedHand;
        private double handStrengthJitter;
        private int handEnvitJitter;
        private bool wantsSlowPlay;
        private bool wantsEnvitBluff;
        private bool wantsTrucBluff;
        private int preferredBluffTruc;
        private bool evaluatedEnvitCall;
        private int lastProactiveTrucEvalKey = -1;
        private bool isBluffingTrucThisHand;
        private readonly List<CardModel> enemyPlayedCardsThisHand = new List<CardModel>(3);
        private bool enemyCalledTrucThisHand;
        private bool enemyCalledEnvitThisHand;

        // Memoria intra-combate (solo información pública revelada en manos anteriores)
        private int matchHandsObserved;
        private int enemyTrucCallsInMatch;
        private int enemyEnvitCallsInMatch;
        private int enemyTrucBluffsCaught;
        private int enemyEnvitBluffsCaught;
        private int maxEnemyPowerObservedInMatch = AceOfSpadesPower;

        public NpcPersonality Personality => personality;
        public int Side => selfSide;
        private int EnemySide => 1 - selfSide;
        private bool UsesConditionalCardLogic => personality.CardPlaySkill >= 0.55;

        public HeuristicNpcBrain(
            NpcPersonality personality = null,
            SeededRng rng = null,
            int side = ScoreBoard.Opponent)
        {
            if (side != ScoreBoard.Player && side != ScoreBoard.Opponent)
                throw new ArgumentOutOfRangeException(nameof(side));

            this.personality = personality ?? NpcPersonality.Default;
            this.rng = rng ?? new SeededRng(1337);
            this.selfSide = side;
        }

        public PlayerAction Decide(TrucHand hand, CardModel opponentPlayedCardInTruc = null)
        {
            return Decide(new NpcDecisionContext(hand, opponentPlayedCardInTruc));
        }

        public PlayerAction Decide(NpcDecisionContext context)
        {
            TrucHand hand = context.Hand;
            if (hand == null) throw new ArgumentNullException(nameof(context));

            EnsureHandState(hand);
            TrackObservedTrucCard(context.OpponentPlayedCardInTruc);
            TrackEnemyBetSignals(hand);

            IReadOnlyList<CardModel> myCards = hand.GetHand(selfSide);

            if (hand.Phase == HandPhase.AwaitingBetResponse)
            {
                if (hand.WaitingForEnvitResponse && hand.EnvitResponder == selfSide)
                {
                    return DecideEnvitResponse(context);
                }

                if (hand.Bets.Responder == selfSide)
                {
                    return DecideTrucResponse(context, myCards);
                }
            }

            if (hand.Phase == HandPhase.AwaitingAction && hand.Turn == selfSide && myCards.Count > 0)
            {
                PlayerAction proactiveBet = DecideProactiveBet(context, myCards);
                if (proactiveBet != null)
                {
                    return proactiveBet;
                }

                int index = SelectCardIndexInternal(context, myCards);
                return PlayerAction.PlayCard(selfSide, index);
            }

            return null;
        }

        public void ObserveCardPlayed(int side, CardModel card)
        {
            if (card == null || side != EnemySide) return;
            TrackObservedTrucCard(card);
        }

        public void ObserveHandFinished(TrucHand finishedHand)
        {
            if (finishedHand == null) return;
            EnsureHandState(finishedHand);

            matchHandsObserved++;

            if (enemyCalledTrucThisHand)
            {
                enemyTrucCallsInMatch++;

                // Si el enemigo cantó Truc y enseñó cartas (al menos 2 o todas en showdown) sin ninguna carta >= 80,
                // lo contabilizamos como posible farol cazado.
                if (enemyPlayedCardsThisHand.Count >= 2)
                {
                    int maxRevealedPower = 0;
                    for (int i = 0; i < enemyPlayedCardsThisHand.Count; i++)
                    {
                        int p = TrucPowerTable.GetPower(enemyPlayedCardsThisHand[i]);
                        if (p > maxRevealedPower) maxRevealedPower = p;
                    }

                    if (maxRevealedPower < 80)
                    {
                        enemyTrucBluffsCaught++;
                    }
                }
            }

            if (enemyCalledEnvitThisHand)
            {
                enemyEnvitCallsInMatch++;

                // Si el Envit se aceptó, los puntos de envit se revelan al final de la mano:
                // si el enemigo llamó envit con menos de 24 puntos, fue un farol de envit.
                if (finishedHand.EnvitResolved && !finishedHand.EnvitWasRejected)
                {
                    int enemyEnvit = GetEnvit(finishedHand, EnemySide);
                    if (enemyEnvit < 24)
                    {
                        enemyEnvitBluffsCaught++;
                    }
                }
            }
        }

        /// <summary>
        /// Devuelve true si rechazar la apuesta actual de Envit/Torne le daría inmediatamente
        /// los puntos necesarios al oponente para ganar la partida.
        /// </summary>
        public static bool WouldEnvitRejectionLoseMatch(NpcDecisionContext context, int responderSide = ScoreBoard.Opponent)
        {
            TrucHand hand = context.Hand;
            if (hand == null || !hand.WaitingForEnvitResponse || hand.EnvitResponder != responderSide)
                return false;

            int rejectPoints = hand.EnvitLevel == EnvitLevel.None
                ? 1
                : hand.Rules.PointsFor(hand.EnvitLevel);

            int enemyScore = context.GetScore(1 - responderSide);
            return enemyScore + rejectPoints >= context.TargetScore;
        }

        /// <summary>
        /// Devuelve true si rechazar la apuesta actual de Truc/Retruc/QuatreVal/JocFora le daría
        /// al oponente suficientes puntos para ganar la partida (teniendo en cuenta un Envit ya
        /// rechazado en esta misma mano cuyo ganador ya es público).
        /// </summary>
        public static bool WouldTrucRejectionLoseMatch(NpcDecisionContext context, int responderSide = ScoreBoard.Opponent)
        {
            TrucHand hand = context.Hand;
            if (hand == null || !hand.Bets.WaitingForResponse || hand.Bets.Responder != responderSide)
                return false;

            int rejectPoints = hand.Bets.Level == TrucLevel.None
                ? 1
                : hand.Rules.PointsFor(hand.Bets.Level);

            int enemySide = 1 - responderSide;
            int knownPendingEnemyEnvit =
                hand.EnvitResolved && hand.EnvitWasRejected && hand.EnvitWinner == enemySide
                    ? hand.EnvitPointsAwarded
                    : 0;

            int enemyScore = context.GetScore(enemySide);
            return enemyScore + knownPendingEnemyEnvit + rejectPoints >= context.TargetScore;
        }

        /// <summary>
        /// Evalúa la fuerza estimada de la mano del lado indicado tomando el As de espadas como
        /// referencia base (1.0) y admitiendo cartas especiales más fuertes hasta <see cref="MaxHandStrength"/> (2.0).
        /// Para manos con cartas normales del Truc (&lt;= 100), el resultado permanece idéntico en [0, 1].
        /// </summary>
        public double EvaluateHandStrength(TrucHand hand, IReadOnlyList<CardModel> myCards, CardModel enemyPlayedCardInTruc)
        {
            return EvaluateHandStrength(new NpcDecisionContext(hand, enemyPlayedCardInTruc), myCards);
        }

        /// <summary>
        /// Sobrecarga completa que recibe <see cref="NpcDecisionContext"/> (incluyendo marcador) para que
        /// la IA media-alta evalúe también las condiciones y sinergias de cartas especiales.
        /// </summary>
        public double EvaluateHandStrength(NpcDecisionContext context, IReadOnlyList<CardModel> myCards)
        {
            TrucHand hand = context.Hand;
            CardModel enemyPlayedCardInTruc = context.OpponentPlayedCardInTruc;
            if (hand == null || myCards == null || myCards.Count == 0) return 0.0;

            bool useSpecialLogic = UsesConditionalCardLogic &&
                SpecialCardEvaluator.HasRelevantSpecialContext(myCards, enemyPlayedCardInTruc, hand, selfSide);

            bool hasSuperAceCard = useSpecialLogic
                ? HasEffectiveOrPlannedCardAbovePower(myCards, enemyPlayedCardInTruc, hand, context, AceOfSpadesPower)
                : HasCardAbovePower(myCards, AceOfSpadesPower);

            double strengthCap = hasSuperAceCard ? MaxHandStrength : 1.0;
            double guaranteedWinStrength = (hasSuperAceCard || maxEnemyPowerObservedInMatch > AceOfSpadesPower)
                ? MaxHandStrength
                : 1.0;

            int myWins = GetTrucWins(hand, selfSide);
            int enemyWins = GetTrucWins(hand, EnemySide);
            int trucsPlayed = hand.TrucWinners.Count;
            bool firstWasParda = trucsPlayed >= 1 && hand.TrucWinners[0] == -1;
            bool secondWasParda = trucsPlayed >= 2 && hand.TrucWinners[1] == -1;
            bool isMano = hand.OpeningSide == selfSide;

            // Bonus si el oponente ya gastó bravas (o cartas > As) en bazas anteriores (escalado por CardPlaySkill)
            double enemyHighCardsSpent = MeasureEnemyHighCardsSpent(enemyPlayedCardInTruc);
            double spentBonus = enemyHighCardsSpent * 0.055 * personality.CardPlaySkill;

            // Si el enemigo sufre una penalización pendiente (ej. UNO +4 / Creeper / Dullahan), mejora nuestras opciones
            if (useSpecialLogic && hand.Context != null)
            {
                int enemyPendingPenalty = hand.Context.GetPendingPowerPenalty(EnemySide);
                if (enemyPendingPenalty > 0)
                {
                    spentBonus += Math.Min(0.18, enemyPendingPenalty / 160.0) * personality.CardPlaySkill;
                }
            }

            // Caso A: el oponente ya ha tirado carta en esta baza
            if (enemyPlayedCardInTruc != null)
            {
                int enemyPower = useSpecialLogic
                    ? SpecialCardEvaluator.GetEnemyEffectivePowerOnTable(enemyPlayedCardInTruc, null, hand, context, EnemySide)
                    : TrucPowerTable.GetPower(enemyPlayedCardInTruc);

                int bestWinningIdx = -1;
                int lowestWinningPower = int.MaxValue;
                int tyingIdx = -1;

                for (int i = 0; i < myCards.Count; i++)
                {
                    int outcome = useSpecialLogic
                        ? SpecialCardEvaluator.ComparePlayOutcome(myCards[i], enemyPlayedCardInTruc, hand, context, selfSide)
                        : TrucPowerTable.GetPower(myCards[i]).CompareTo(enemyPower);

                    int cardCostPower = useSpecialLogic
                        ? SpecialCardEvaluator.GetPlannedCardPower(myCards[i], myCards, hand, context, selfSide, personality.CardPlaySkill)
                        : TrucPowerTable.GetPower(myCards[i]);

                    if (outcome > 0 && cardCostPower < lowestWinningPower)
                    {
                        lowestWinningPower = cardCostPower;
                        bestWinningIdx = i;
                    }
                    else if (outcome == 0 && tyingIdx < 0)
                    {
                        tyingIdx = i;
                    }
                }

                bool winningThisTrucWinsHand = myWins >= 1 || firstWasParda || trucsPlayed == 2;
                bool losingThisTrucLosesHand = enemyWins >= 1 || firstWasParda || trucsPlayed == 2;

                if (bestWinningIdx >= 0)
                {
                    if (winningThisTrucWinsHand) return guaranteedWinStrength;

                    // Ganamos la baza 1 (pasamos a 1-0); evaluamos nuestras 2 cartas restantes
                    double remStrength = useSpecialLogic
                        ? EvaluateRemainingPlannedPairQuality(myCards, bestWinningIdx, hand, context)
                        : EvaluateRemainingPairQuality(myCards, bestWinningIdx);
                    return ClampStrength(0.46 + 0.44 * remStrength + spentBonus, strengthCap);
                }

                if (tyingIdx >= 0)
                {
                    // Empatar la baza actual:
                    if (myWins >= 1) return guaranteedWinStrength; // Ganamos 1ª + parda = ganamos la mano
                    if (enemyWins >= 1) return 0.0;                // Perdimos 1ª + parda = perdemos la mano
                    if (trucsPlayed == 2)                         // 3 pardas o 1-1 + parda
                        return isMano ? guaranteedWinStrength : 0.0;

                    // Parda en baza 1 (0-0) o baza 2 tras parda en 1ª: decide la carta más fuerte restante
                    double bestRemaining = useSpecialLogic
                        ? GetBestPlannedQualityExcluding(myCards, tyingIdx, hand, context)
                        : GetBestQualityExcluding(myCards, tyingIdx);
                    return ClampStrength(bestRemaining + (isMano ? 0.04 : 0.0) + spentBonus, strengthCap);
                }

                // No podemos ganar ni empatar esta baza
                if (losingThisTrucLosesHand) return 0.0;

                // Perdemos la baza 1 (0-1); necesitamos ganar las 2 siguientes
                int lowestIdx = FindLowestPowerIndex(myCards);
                double remPair = useSpecialLogic
                    ? EvaluateRemainingPlannedPairQuality(myCards, lowestIdx, hand, context)
                    : EvaluateRemainingPairQuality(myCards, lowestIdx);
                return ClampStrength(remPair * 0.72 - 0.10 + spentBonus, strengthCap);
            }

            // Caso B: todavía no hay carta del oponente en esta baza
            double[] q = useSpecialLogic
                ? GetSortedPlannedQualitiesDescending(myCards, hand, context)
                : GetSortedQualitiesDescending(myCards);

            if (trucsPlayed == 0)
            {
                double q0 = q[0];
                double q1 = q.Length > 1 ? q[1] : 0.0;
                double q2 = q.Length > 2 ? q[2] : 0.0;
                double baseStrength = 0.54 * q0 + 0.36 * q1 + 0.10 * q2;
                if (isMano) baseStrength += 0.03;
                return ClampStrength(baseStrength, strengthCap);
            }

            if (trucsPlayed == 1)
            {
                double q0 = q[0];
                double q1 = q.Length > 1 ? q[1] : 0.0;

                if (myWins >= 1)
                {
                    // Ganamos 1ª baza: solo necesitamos una baza más o una parda
                    return ClampStrength(0.38 + 0.48 * q0 + 0.14 * q1 + spentBonus, strengthCap);
                }

                if (firstWasParda)
                {
                    // Parda en 1ª: la 2ª baza casi decide todo
                    return ClampStrength(0.88 * q0 + 0.12 * q1 + (isMano ? 0.03 : 0.0) + spentBonus, strengthCap);
                }

                // Perdimos 1ª baza: necesitamos ganar 2ª y 3ª
                return ClampStrength(0.45 * q0 + 0.55 * q1 - 0.12 + spentBonus, strengthCap);
            }

            // Baza 3 (1 carta restante): 1-1 o doble parda
            double lastQ = q[0];
            double pardaManoBonus = (firstWasParda && secondWasParda && isMano) ? 0.08 : 0.0;
            return ClampStrength(lastQ + pardaManoBonus + spentBonus, strengthCap);
        }

        private PlayerAction DecideProactiveBet(NpcDecisionContext context, IReadOnlyList<CardModel> myCards)
        {
            TrucHand hand = context.Hand;

            // 1. Ventana de Envit (solo primera baza y una evaluación por mano)
            if (hand.CanCallEnvit && !evaluatedEnvitCall)
            {
                evaluatedEnvitCall = true;
                if (ShouldCallEnvit(context))
                {
                    return PlayerAction.CallEnvit(selfSide, EnvitLevel.Envit);
                }
            }

            // 2. Ventana de Truc / subida (si tenemos derecho a cantar/subir y aún no evaluamos este estado)
            if (hand.Bets.CanSideRaise(selfSide))
            {
                int evalKey = (hand.TrucWinners.Count * 10) + (int)hand.Bets.Level;
                if (lastProactiveTrucEvalKey != evalKey)
                {
                    lastProactiveTrucEvalKey = evalKey;
                    PlayerAction trucAction = TryDecideProactiveTruc(context, myCards);
                    if (trucAction != null)
                    {
                        return trucAction;
                    }
                }
            }

            return null;
        }

        private bool ShouldCallEnvit(NpcDecisionContext context)
        {
            TrucHand hand = context.Hand;
            int myEnvit = GetEnvit(hand, selfSide);
            bool isMano = hand.OpeningSide == selfSide;

            int scorePressureAdj = GetScoreEnvitAdjustment(context);
            int valueThreshold = personality.MinEnvitToCall + handEnvitJitter - (isMano ? 1 : 0) - scorePressureAdj;

            // Apuesta por valor real
            if (myEnvit >= valueThreshold)
            {
                return true;
            }

            // Farol de Envit (si está en el plan de mano)
            if (!wantsEnvitBluff) return false;

            // Una IA con buena calidad de farol no farolea Envit si el enemigo está obligado a aceptar para no perder
            bool enemyForcedToAccept = WouldEnemyLoseIfRejectsEnvit(context, rejectPoints: 1);
            if (enemyForcedToAccept && personality.BluffQuality >= 0.5)
            {
                return false;
            }

            // Con buena calidad de farol, busca envit semidecente (>= 20) o ser mano; en novato puede farolear más torpemente
            if (personality.BluffQuality >= 0.5)
            {
                return myEnvit >= 20 || (isMano && myEnvit >= 6 && rng.Chance(0.55));
            }

            return rng.Chance(0.65);
        }

        private PlayerAction TryDecideProactiveTruc(NpcDecisionContext context, IReadOnlyList<CardModel> myCards)
        {
            TrucHand hand = context.Hand;
            TrucLevel nextLevel = GetNextTrucLevel(hand.Bets.Level);
            if (nextLevel == TrucLevel.None) return null;

            double strength = EvaluateHandStrength(context, myCards);
            int trucsPlayed = hand.TrucWinners.Count;

            // Si ya hemos perdido matemáticamente la baza decisiva contra una carta techo en mesa, no cantar.
            // En niveles altos, la IA sabe que el As de espadas (100) no es necesariamente la carta más alta posible.
            int unbeatableTablePower = GetUnbeatableTablePowerThreshold();
            if (strength <= 0.001 && context.OpponentPlayedCardInTruc != null)
            {
                int enemyTablePower = UsesConditionalCardLogic
                    ? SpecialCardEvaluator.GetEnemyEffectivePowerOnTable(context.OpponentPlayedCardInTruc, null, hand, context, EnemySide)
                    : TrucPowerTable.GetPower(context.OpponentPlayedCardInTruc);
                if (enemyTablePower >= unbeatableTablePower)
                {
                    return null;
                }
            }

            // Slow-play / trampa en baza 1: esconder mano fuertísima para provocar que el jugador truque primero
            if (trucsPlayed == 0 && hand.Bets.Level == TrucLevel.None &&
                context.OpponentPlayedCardInTruc == null &&
                wantsSlowPlay && strength >= 0.78)
            {
                return null;
            }

            double scoreAdj = GetScoreStrengthAdjustment(context);
            double superAceCaution = GetObservedSuperAceCaution();
            double baseThreshold = nextLevel == TrucLevel.Truc
                ? personality.MinStrengthToCallTruc
                : personality.MinStrengthToRaiseTruc;

            if (nextLevel == TrucLevel.Retruc) baseThreshold += superAceCaution * 0.45;
            else if (nextLevel == TrucLevel.QuatreVal) baseThreshold += 0.07 + superAceCaution * 0.85;
            else if (nextLevel == TrucLevel.JocFora) baseThreshold += 0.13 + superAceCaution;

            // En baza 3 o si ya ganamos la 1ª, la información es más clara -> bajamos ligeramente la exigencia
            if (trucsPlayed >= 1 && GetTrucWins(hand, selfSide) >= 1)
            {
                baseThreshold -= 0.06;
            }

            double finalThreshold = ClampStrength(baseThreshold + handStrengthJitter - scoreAdj, MaxHandStrength);

            // 1. Apuesta por valor real (o victoria garantizada)
            if (strength >= finalThreshold)
            {
                return CreateTrucOfferAction(nextLevel);
            }

            // 2. Farol situacional de Truc
            if (ShouldBluffProactiveTruc(context, hand, nextLevel, strength))
            {
                isBluffingTrucThisHand = true;
                return CreateTrucOfferAction(nextLevel);
            }

            return null;
        }

        private bool ShouldBluffProactiveTruc(
            NpcDecisionContext context,
            TrucHand hand,
            TrucLevel nextLevel,
            double strength)
        {
            if (!wantsTrucBluff || isBluffingTrucThisHand) return false;

            // No farolear niveles extremos (QuatreVal / JocFora) salvo gran desesperación en el marcador
            int myScore = context.GetScore(selfSide);
            int enemyScore = context.GetScore(EnemySide);
            bool desperate = enemyScore >= context.TargetScore - 2 && myScore < enemyScore - 2;
            if (nextLevel >= TrucLevel.QuatreVal && !desperate)
            {
                return false;
            }

            // Si el oponente está obligado a aceptar para no perder la partida, un farol inteligente no se intenta
            int rejectPointsIfEnemyFolds = hand.Bets.Level == TrucLevel.None ? 1 : hand.Rules.PointsFor(hand.Bets.Level);
            bool enemyForcedToAccept = WouldEnemyLoseIfRejectsTruc(context, rejectPointsIfEnemyFolds);
            if (enemyForcedToAccept && personality.BluffQuality >= 0.5)
            {
                return false;
            }

            // Si el oponente ya puso una brava (>= 7 de Oros) sobre la mesa en esta baza y no la batimos, no farolear
            if (context.OpponentPlayedCardInTruc != null &&
                TrucPowerTable.GetPower(context.OpponentPlayedCardInTruc) >= TrucPowerTable.SevenOrosPower &&
                strength < 0.25)
            {
                return false;
            }

            int trucsPlayed = hand.TrucWinners.Count;
            int myWins = GetTrucWins(hand, selfSide);
            bool firstWasParda = trucsPlayed >= 1 && hand.TrucWinners[0] == -1;

            if (personality.BluffQuality >= 0.5)
            {
                // Spots creíbles del Truc:
                // - Baza 2 tras ganar baza 1 o hacer parda en 1ª
                // - Baza 3 (1-1) antes de descubrir la última carta
                // - Semi-farol en baza 1 si al menos tenemos una mano decente (ej. 3 o 7)
                bool credibleSpot =
                    (trucsPlayed == 1 && (myWins >= 1 || firstWasParda)) ||
                    (trucsPlayed == 2) ||
                    (trucsPlayed == 0 && strength >= 0.36 && preferredBluffTruc == 0);

                if (!credibleSpot) return false;

                // Esperar al momento preferido si estamos en baza 0 y queríamos farolear más tarde
                if (trucsPlayed < preferredBluffTruc && !(trucsPlayed == 1 && myWins >= 1))
                {
                    return false;
                }

                return true;
            }

            // Calidad de farol baja (Novato): farolea en el truc elegido aunque sea menos óptimo
            return trucsPlayed >= preferredBluffTruc;
        }

        private PlayerAction DecideEnvitResponse(NpcDecisionContext context)
        {
            TrucHand hand = context.Hand;
            int myEnvit = GetEnvit(hand, selfSide);
            bool isMano = hand.OpeningSide == selfSide;
            bool lethalRejection = WouldEnvitRejectionLoseMatch(context, selfSide);
            double bluffSuspicion = GetEnemyEnvitBluffSuspicion();

            // 1. Evaluar subir a Torne si nos acaban de cantar Envit
            if (hand.PendingEnvitLevel == EnvitLevel.Envit)
            {
                int torneThreshold = personality.MinEnvitToTorne + handEnvitJitter - (isMano ? 1 : 0);
                if (myEnvit >= torneThreshold)
                {
                    return PlayerAction.CallEnvit(selfSide, EnvitLevel.Torne);
                }

                // Contra-farol de Torne (solo si la personalidad permite faroles y el rival puede retirarse)
                bool enemyForcedToAccept = WouldEnemyLoseIfRejectsEnvit(context, rejectPoints: hand.Rules.PointsFor(EnvitLevel.Envit));
                if (!enemyForcedToAccept && personality.BluffRate > 0.0 && myEnvit >= 24 && personality.BluffQuality >= 0.55)
                {
                    double reBluffChance = personality.BluffRate * 0.30 + Math.Max(0.0, bluffSuspicion) * 0.15;
                    if (rng.Chance(reBluffChance))
                    {
                        return PlayerAction.CallEnvit(selfSide, EnvitLevel.Torne);
                    }
                }
            }

            // 2. Regla dura de supervivencia: nunca rechazar si el rechazo da la victoria al oponente
            if (lethalRejection)
            {
                return PlayerAction.Accept(selfSide);
            }

            // 3. Evaluar Aceptar vs Rechazar (ajustado por mano y lectura del jugador: farolero vs conservador)
            int baseAccept = hand.PendingEnvitLevel == EnvitLevel.Torne
                ? personality.MinEnvitToAccept + 2
                : personality.MinEnvitToAccept;

            int suspicionBonus = (int)Math.Round(bluffSuspicion * 2.5);
            int scoreBonus = GetScoreEnvitAdjustment(context);
            int minEnvit = baseAccept + handEnvitJitter - (isMano ? 1 : 0) - suspicionBonus - scoreBonus;

            return myEnvit >= minEnvit
                ? PlayerAction.Accept(selfSide)
                : PlayerAction.Reject(selfSide);
        }

        private PlayerAction DecideTrucResponse(NpcDecisionContext context, IReadOnlyList<CardModel> myCards)
        {
            TrucHand hand = context.Hand;
            bool useSpecialLogic = UsesConditionalCardLogic &&
                SpecialCardEvaluator.HasRelevantSpecialContext(myCards, context.OpponentPlayedCardInTruc, hand, selfSide);
            int bestPower = useSpecialLogic
                ? GetBestEffectiveOrPlannedPower(myCards, context.OpponentPlayedCardInTruc, hand, context)
                : GetBestPower(myCards);
            double strength = EvaluateHandStrength(context, myCards);
            double bluffSuspicion = GetEnemyTrucBluffSuspicion();
            TrucLevel pending = hand.Bets.PendingLevel;
            bool lethalRejection = WouldTrucRejectionLoseMatch(context, selfSide);

            // 1. Evaluar subir directamente (Retruc / QuatreVal / JocFora)
            TrucLevel nextRaise = GetNextTrucLevel(pending);
            double superAceCaution = GetObservedSuperAceCaution();
            if (nextRaise != TrucLevel.None && strength > 0.01)
            {
                // En dificultades altas (Veteran/Master), la IA sabe que el As (100) no es necesariamente
                // invencible: si el rival mostró cartas > 100 (o simplemente en nivel alto para JocFora),
                // no se lanza a ciegas a JocFora solo por tener un As de espadas con cartas flojas detrás.
                int effectiveTopPower = GetEffectiveTopCardPower();
                bool highSkillKnowsSuperAcesExist = personality.CardPlaySkill >= 0.85;
                int powerRaiseThreshold = nextRaise switch
                {
                    TrucLevel.Retruc => personality.MinPowerToAcceptQuatreVal,
                    TrucLevel.QuatreVal => Math.Max(TrucPowerTable.AceBastosPower, effectiveTopPower - TrucPowerTable.PowerPerLevel),
                    TrucLevel.JocFora => highSkillKnowsSuperAcesExist
                        ? Math.Max(AceOfSpadesPower + 1, effectiveTopPower)
                        : Math.Max(AceOfSpadesPower, effectiveTopPower),
                    _ => int.MaxValue
                };

                double strengthRaiseThreshold = personality.MinStrengthToRaiseTruc + handStrengthJitter;
                if (nextRaise == TrucLevel.Retruc) strengthRaiseThreshold += superAceCaution * 0.45;
                else if (nextRaise == TrucLevel.QuatreVal) strengthRaiseThreshold += 0.08 + superAceCaution * 0.85;
                else if (nextRaise == TrucLevel.JocFora) strengthRaiseThreshold += 0.14 + superAceCaution;

                bool strongByValue =
                    strength >= ClampStrength(strengthRaiseThreshold, MaxHandStrength) ||
                    (bestPower >= powerRaiseThreshold && strength >= 0.55) ||
                    (GetTrucWins(hand, selfSide) >= 1 && bestPower >= personality.MinPowerToAcceptRetruc && strength >= 0.65);

                if (strongByValue)
                {
                    return PlayerAction.Raise(selfSide, (int)nextRaise);
                }

                // Contra-farol (Re-bluff): solo si la personalidad permite faroles y en spots creíbles
                int rejectPointsAfterRaise = hand.Rules.PointsFor(pending);
                bool enemyForcedToAccept = WouldEnemyLoseIfRejectsTruc(context, rejectPointsAfterRaise);
                bool validReBluffSpot =
                    personality.BluffRate > 0.0 &&
                    nextLevelAllowedForReBluff(nextRaise) &&
                    !enemyForcedToAccept &&
                    strength >= 0.32 &&
                    (hand.TrucWinners.Count >= 1 || bluffSuspicion >= 0.40);

                if (validReBluffSpot && personality.BluffQuality >= 0.5)
                {
                    double reBluffChance = (personality.BluffRate * 0.25 + Math.Max(0.0, bluffSuspicion) * 0.18) * personality.BluffQuality;
                    if (rng.Chance(reBluffChance))
                    {
                        isBluffingTrucThisHand = true;
                        return PlayerAction.Raise(selfSide, (int)nextRaise);
                    }
                }
            }

            // 2. Regla dura de supervivencia: nunca rechazar si el rechazo da la victoria al oponente
            if (lethalRejection)
            {
                return PlayerAction.Accept(selfSide);
            }

            // Si la mano ya está matemáticamente perdida (p. ej. el rival acaba de tirar una carta que no podemos batir), rechazar
            if (strength <= 0.01)
            {
                return PlayerAction.Reject(selfSide);
            }

            // 3. Evaluar Aceptar vs Rechazar usando la fuerza contextual completa de la mano
            double strengthAcceptThreshold = pending switch
            {
                TrucLevel.Truc => personality.MinStrengthToAcceptTruc,
                TrucLevel.Retruc => personality.MinStrengthToAcceptTruc + 0.15 + superAceCaution * 0.35,
                TrucLevel.QuatreVal => personality.MinStrengthToAcceptTruc + 0.26 + superAceCaution * 0.65,
                TrucLevel.JocFora => personality.MinStrengthToAcceptTruc + 0.34 + superAceCaution * 0.85,
                _ => personality.MinStrengthToAcceptTruc
            };

            // Lectura bidireccional: si el jugador farolea mucho (> 0), pagamos más ligero; si es muy conservador (< 0), respetamos más
            double suspicionDiscount = bluffSuspicion * 0.20;
            double scoreDiscount = GetScoreStrengthAdjustment(context) * 0.65;
            double finalStrengthAccept = ClampStrength(
                strengthAcceptThreshold + handStrengthJitter - suspicionDiscount - scoreDiscount,
                MaxHandStrength);

            // Solo usar el umbral clásico de carta alta si la mano aún no está hundida (strength >= 0.35)
            bool hasMonsterCardPlayable = pending == TrucLevel.Truc && bestPower >= 97 && strength >= 0.35;
            bool wonFirstTrucAndPlayable =
                GetTrucWins(hand, selfSide) >= 1 &&
                (pending == TrucLevel.Truc ? strength >= 0.40 : strength >= 0.52);

            if (strength >= finalStrengthAccept ||
                hasMonsterCardPlayable ||
                wonFirstTrucAndPlayable)
            {
                return PlayerAction.Accept(selfSide);
            }

            return PlayerAction.Reject(selfSide);
        }

        private int SelectCardIndexInternal(NpcDecisionContext context, IReadOnlyList<CardModel> myCards)
        {
            if (myCards == null || myCards.Count == 0) return -1;
            if (myCards.Count == 1) return 0;

            TrucHand hand = context.Hand;
            CardModel enemyPlayedCard = context.OpponentPlayedCardInTruc;
            int trucsPlayed = hand.TrucWinners.Count;
            int myWins = GetTrucWins(hand, selfSide);
            bool firstWasParda = trucsPlayed >= 1 && hand.TrucWinners[0] == -1;

            bool useSpecialPlanning = UsesConditionalCardLogic &&
                SpecialCardEvaluator.HasRelevantSpecialContext(myCards, enemyPlayedCard, hand, selfSide);

            // Responder a una carta ya jugada por el oponente
            if (enemyPlayedCard != null)
            {
                if (useSpecialPlanning)
                {
                    return SelectConditionalResponseCardIndex(context, myCards, trucsPlayed, myWins, firstWasParda);
                }
                return SelectResponseCardIndex(hand, myCards, enemyPlayedCard, trucsPlayed, myWins, firstWasParda);
            }

            // Abrir baza (lead)
            if (useSpecialPlanning)
            {
                return SelectConditionalLeadCardIndex(context, myCards, trucsPlayed, myWins, firstWasParda);
            }
            return SelectLeadCardIndex(myCards, trucsPlayed, myWins, firstWasParda);
        }

        private int SelectConditionalResponseCardIndex(
            NpcDecisionContext context,
            IReadOnlyList<CardModel> myCards,
            int trucsPlayed,
            int myWins,
            bool firstWasParda)
        {
            TrucHand hand = context.Hand;
            CardModel enemyCard = context.OpponentPlayedCardInTruc;
            int enemyWins = GetTrucWins(hand, EnemySide);
            bool winningWinsHand = myWins >= 1 || firstWasParda || trucsPlayed == 2;

            int bestWinIdx = -1;
            double bestWinScore = double.NegativeInfinity;

            int bestTieIdx = -1;
            double bestTieScore = double.NegativeInfinity;

            int bestLoseIdx = -1;
            double bestLoseScore = double.NegativeInfinity;

            for (int i = 0; i < myCards.Count; i++)
            {
                CardModel card = myCards[i];
                int outcome = SpecialCardEvaluator.ComparePlayOutcome(card, enemyCard, hand, context, selfSide);
                int plannedPower = SpecialCardEvaluator.GetPlannedCardPower(
                    card, myCards, hand, context, selfSide, personality.CardPlaySkill);
                double timing = SpecialCardEvaluator.GetCardPlayTimingScore(
                    card, myCards, enemyCard, hand, context, selfSide);

                if (outcome > 0)
                {
                    // Preferimos ganar gastando la carta con menor potencial futuro reservado y mejor timing ahora
                    double winScore = timing - (plannedPower * 0.45);
                    if (winScore > bestWinScore)
                    {
                        bestWinScore = winScore;
                        bestWinIdx = i;
                    }
                }
                else if (outcome == 0)
                {
                    // Si ya ganamos baza 1, empatar gana la mano al instante (ej. Ditto contra brava)
                    double tieScore = timing - (plannedPower * 0.35);
                    if (tieScore > bestTieScore)
                    {
                        bestTieScore = tieScore;
                        bestTieIdx = i;
                    }
                }
                else
                {
                    // Al perder, preferimos sacrificar cartas de bajo potencial o con efecto útil de setup/debuff
                    double loseScore = timing - (plannedPower * 0.65);
                    if (loseScore > bestLoseScore)
                    {
                        bestLoseScore = loseScore;
                        bestLoseIdx = i;
                    }
                }
            }

            // Si ya ganamos 1ª baza, empatar (ej. con Ditto) también gana la mano sin quemar una carta fuerte
            if (myWins >= 1 && bestTieIdx >= 0 && bestWinIdx >= 0)
            {
                int tiePlanned = SpecialCardEvaluator.GetPlannedCardPower(
                    myCards[bestTieIdx], myCards, hand, context, selfSide, personality.CardPlaySkill);
                int winPlanned = SpecialCardEvaluator.GetPlannedCardPower(
                    myCards[bestWinIdx], myCards, hand, context, selfSide, personality.CardPlaySkill);
                if (bestTieScore > bestWinScore && tiePlanned <= winPlanned)
                {
                    return bestTieIdx;
                }
            }

            // En baza 1 contra carta fuerte, si podemos empatar con Ditto/parda sin quemar nuestra brava/combo, valorar empate
            if (trucsPlayed == 0 && !winningWinsHand && bestTieIdx >= 0 && bestWinIdx >= 0 && bestTieScore > bestWinScore + 15.0)
            {
                return bestTieIdx;
            }

            if (bestWinIdx >= 0) return bestWinIdx;
            if (bestTieIdx >= 0 && enemyWins == 0) return bestTieIdx;
            if (bestLoseIdx >= 0) return bestLoseIdx;
            return bestTieIdx >= 0 ? bestTieIdx : 0;
        }

        private int SelectConditionalLeadCardIndex(
            NpcDecisionContext context,
            IReadOnlyList<CardModel> myCards,
            int trucsPlayed,
            int myWins,
            bool firstWasParda)
        {
            TrucHand hand = context.Hand;
            bool mustWinTruc = trucsPlayed == 1 && (firstWasParda || myWins == 0);

            int bestIdx = 0;
            double bestScore = double.NegativeInfinity;

            for (int i = 0; i < myCards.Count; i++)
            {
                CardModel card = myCards[i];
                int immediatePower = SpecialCardEvaluator.GetImmediateEffectivePower(card, null, hand, context, selfSide);
                int plannedPower = SpecialCardEvaluator.GetPlannedCardPower(
                    card, myCards, hand, context, selfSide, personality.CardPlaySkill);
                double timing = SpecialCardEvaluator.GetCardPlayTimingScore(
                    card, myCards, null, hand, context, selfSide);

                // Penalizar solo si la carta realmente gana valor esperando a una baza/turno posterior (ej. Jordan, Luffy, Ditto)
                double futureBonusWaiting = SpecialCardEvaluator.NeedsToWaitForFutureBonus(card, myCards, hand, context, selfSide)
                    ? Math.Max(0, plannedPower - immediatePower)
                    : 0.0;

                double leadScore;
                if (mustWinTruc)
                {
                    // Obligados a ganar baza 2: priorizar poder inmediato real + timing positivo
                    leadScore = (immediatePower * 1.15) + timing - (futureBonusWaiting * 0.6);
                }
                else
                {
                    // Baza 1 o baza 2 tras ganar baza 1: balancear iniciativa, timing de combo y conservar cartas tardías
                    leadScore = (immediatePower * 0.70) + timing - (futureBonusWaiting * 1.1);
                }

                if (leadScore > bestScore)
                {
                    bestScore = leadScore;
                    bestIdx = i;
                }
            }

            return bestIdx;
        }

        private int SelectResponseCardIndex(
            TrucHand hand,
            IReadOnlyList<CardModel> myCards,
            CardModel enemyPlayedCard,
            int trucsPlayed,
            int myWins,
            bool firstWasParda)
        {
            int enemyPower = TrucPowerTable.GetPower(enemyPlayedCard);
            int lowestWinningIdx = -1;
            int lowestWinningPower = int.MaxValue;
            int tyingIdx = -1;
            int lowestOverallIdx = 0;
            int lowestOverallPower = TrucPowerTable.GetPower(myCards[0]);

            for (int i = 0; i < myCards.Count; i++)
            {
                int power = TrucPowerTable.GetPower(myCards[i]);
                if (power < lowestOverallPower)
                {
                    lowestOverallPower = power;
                    lowestOverallIdx = i;
                }

                if (power > enemyPower && power < lowestWinningPower)
                {
                    lowestWinningPower = power;
                    lowestWinningIdx = i;
                }
                else if (power == enemyPower && tyingIdx < 0)
                {
                    tyingIdx = i;
                }
            }

            // Táctica avanzada de parda en baza 1: si podemos hacer parda y guardamos una brava (>= 7 de Oros) para baza 2,
            // a veces conviene empatar baza 1 en lugar de quemar una brava para ganarla por poco.
            if (trucsPlayed == 0 && tyingIdx >= 0 && lowestWinningIdx >= 0 && personality.CardPlaySkill >= 0.75)
            {
                int bestRemainingAfterTie = GetBestPowerExcluding(myCards, tyingIdx);
                if (lowestWinningPower >= TrucPowerTable.SevenOrosPower && bestRemainingAfterTie >= TrucPowerTable.SevenOrosPower && rng.Chance(0.55))
                {
                    return tyingIdx;
                }
            }

            // Si estamos en baza 1 y nos tiran una brava que solo podemos batir quemando nuestra única carta buena
            // (y el resto es basura), en dificultad baja puede equivocarse o gastar de más
            if (lowestWinningIdx >= 0)
            {
                // Pequeño error ocasional en Novato: a veces tira la más alta en vez de la más baja ganadora
                if (personality.CardPlaySkill < 0.6 && myCards.Count >= 2 && rng.Chance((0.6 - personality.CardPlaySkill) * 0.4))
                {
                    int highestIdx = FindHighestPowerIndex(myCards);
                    if (TrucPowerTable.GetPower(myCards[highestIdx]) > enemyPower)
                    {
                        return highestIdx;
                    }
                }
                return lowestWinningIdx;
            }

            if (tyingIdx >= 0)
            {
                // Si perdimos la 1ª baza, empatar la 2ª pierde la mano igual -> tirar la más baja
                if (GetTrucWins(hand, EnemySide) >= 1)
                {
                    return lowestOverallIdx;
                }
                return tyingIdx;
            }

            return lowestOverallIdx;
        }

        private int SelectLeadCardIndex(IReadOnlyList<CardModel> myCards, int trucsPlayed, int myWins, bool firstWasParda)
        {
            int[] sortedIndices = GetIndicesSortedByPowerDescending(myCards);
            int highestIdx = sortedIndices[0];
            int secondIdx = sortedIndices.Length > 1 ? sortedIndices[1] : highestIdx;
            int lowestIdx = sortedIndices[sortedIndices.Length - 1];

            int highestPower = TrucPowerTable.GetPower(myCards[highestIdx]);
            int secondPower = TrucPowerTable.GetPower(myCards[secondIdx]);

            // Baza 2 tras parda en 1ª o tras perder 1ª: hay que ganar sí o sí -> carta más fuerte
            if (trucsPlayed == 1 && (firstWasParda || myWins == 0))
            {
                return highestIdx;
            }

            // Baza 2 tras ganar 1ª baza:
            // Si tenemos una brava (>= 7 de Oros) y una carta floja (<= 70), a veces tiramos la floja como cebo
            // para rematar la baza 3 con la brava (o provocar un Truc del jugador).
            if (trucsPlayed == 1 && myWins >= 1 && myCards.Count == 2)
            {
                int lowestPower = TrucPowerTable.GetPower(myCards[lowestIdx]);
                if (highestPower >= TrucPowerTable.SevenOrosPower && lowestPower <= 70 &&
                    (wantsSlowPlay || rng.Chance(personality.SlowPlayRate * 0.85)))
                {
                    return lowestIdx;
                }
                return highestIdx;
            }

            // Baza 1 (3 cartas): romper el patrón determinista "siempre abre con la más fuerte"
            if (trucsPlayed == 0 && myCards.Count >= 3)
            {
                // 1. Slow-play disciplinado con mano muy fuerte: solo esconder la brava si nuestra 2ª carta
                // sigue siendo competitiva (>= 80) para no regalar la 1ª baza gratis.
                if (wantsSlowPlay && highestPower >= TrucPowerTable.SevenOrosPower && secondPower >= 80)
                {
                    if (secondPower >= TrucPowerTable.SevenOrosPower && rng.Chance(0.35))
                    {
                        return lowestIdx;
                    }
                    return secondIdx;
                }

                // 2. Variación táctica en Veterano/Maestro: con dos cartas fuertes (>= 90), variar apertura
                if (personality.CardPlaySkill >= 0.70 && secondPower >= 90 && rng.Chance(0.30 * personality.CardPlaySkill))
                {
                    return secondIdx;
                }

                // 3. Novato: comete errores típicos de principiante al abrir (tira la más baja o media)
                if (personality.CardPlaySkill < 0.55 && rng.Chance((0.55 - personality.CardPlaySkill) * 0.90))
                {
                    return rng.Chance(0.55) ? lowestIdx : secondIdx;
                }
            }

            return highestIdx;
        }

        public static int SelectCardIndex(IReadOnlyList<CardModel> npcCards, CardModel opponentPlayedCard = null)
        {
            if (npcCards == null || npcCards.Count == 0) return -1;
            if (npcCards.Count == 1) return 0;

            if (opponentPlayedCard != null)
            {
                int opponentPower = TrucPowerTable.GetPower(opponentPlayedCard);
                int lowestWinningIndex = -1;
                int lowestWinningPower = int.MaxValue;
                int tyingIndex = -1;
                int lowestOverallIndex = 0;
                int lowestOverallPower = TrucPowerTable.GetPower(npcCards[0]);

                for (int i = 0; i < npcCards.Count; i++)
                {
                    int power = TrucPowerTable.GetPower(npcCards[i]);
                    if (power < lowestOverallPower)
                    {
                        lowestOverallPower = power;
                        lowestOverallIndex = i;
                    }

                    if (power > opponentPower && power < lowestWinningPower)
                    {
                        lowestWinningPower = power;
                        lowestWinningIndex = i;
                    }
                    else if (power == opponentPower && tyingIndex < 0)
                    {
                        tyingIndex = i;
                    }
                }

                if (lowestWinningIndex >= 0) return lowestWinningIndex;
                if (tyingIndex >= 0) return tyingIndex;
                return lowestOverallIndex;
            }

            return FindHighestPowerIndex(npcCards);
        }

        // ---------------------------------------------------------------------
        // Helpers de estado por mano, lectura del oponente y cálculos auxiliares
        // ---------------------------------------------------------------------

        private void EnsureHandState(TrucHand hand)
        {
            if (ReferenceEquals(trackedHand, hand)) return;

            trackedHand = hand;
            evaluatedEnvitCall = false;
            lastProactiveTrucEvalKey = -1;
            isBluffingTrucThisHand = false;
            enemyPlayedCardsThisHand.Clear();
            enemyCalledTrucThisHand = false;
            enemyCalledEnvitThisHand = false;

            handStrengthJitter = (rng.NextDouble() * 2.0 - 1.0) * personality.ThresholdJitter;
            handEnvitJitter = personality.ThresholdJitter > 0.04 ? rng.Next(-1, 2) : 0;
            wantsSlowPlay = rng.Chance(personality.SlowPlayRate);
            wantsEnvitBluff = rng.Chance(personality.BluffRate * 0.85);
            wantsTrucBluff = rng.Chance(personality.BluffRate);

            if (personality.BluffQuality >= 0.75)
            {
                // Preferir baza 2 o baza 3 (los spots más creíbles del Truc)
                preferredBluffTruc = rng.Chance(0.55) ? 1 : 2;
            }
            else if (personality.BluffQuality >= 0.45)
            {
                double roll = rng.NextDouble();
                preferredBluffTruc = roll < 0.25 ? 0 : (roll < 0.70 ? 1 : 2);
            }
            else
            {
                preferredBluffTruc = rng.Next(0, 3);
            }
        }

        private void TrackObservedTrucCard(CardModel card)
        {
            if (card == null) return;
            int power = TrucPowerTable.GetPower(card);
            if (power > maxEnemyPowerObservedInMatch)
            {
                maxEnemyPowerObservedInMatch = power;
            }

            for (int i = 0; i < enemyPlayedCardsThisHand.Count; i++)
            {
                if (ReferenceEquals(enemyPlayedCardsThisHand[i], card))
                    return;
            }
            enemyPlayedCardsThisHand.Add(card);
        }

        private void TrackEnemyBetSignals(TrucHand hand)
        {
            if (hand.WaitingForEnvitResponse && hand.EnvitProposer == EnemySide)
            {
                enemyCalledEnvitThisHand = true;
            }
            if (hand.Bets.WaitingForResponse && hand.Bets.Proposer == EnemySide)
            {
                enemyCalledTrucThisHand = true;
            }
        }

        private double GetEnemyTrucBluffSuspicion()
        {
            if (personality.PlayerReadWeight <= 0.0 || matchHandsObserved < 2) return 0.0;

            double callFrequency = (double)enemyTrucCallsInMatch / matchHandsObserved;
            double overCalling = Math.Max(0.0, (callFrequency - 0.50) * 1.4);
            double caughtRate = enemyTrucCallsInMatch > 0
                ? (double)enemyTrucBluffsCaught / enemyTrucCallsInMatch
                : 0.0;

            if (overCalling > 0.0 || caughtRate > 0.0)
            {
                double rawSuspicion = Clamp01(overCalling * 0.55 + caughtRate * 0.85);
                return rawSuspicion * personality.PlayerReadWeight;
            }

            // Lectura inversa: si tras varias manos el oponente casi nunca canta y no se le han cazado faroles,
            // respetamos más sus apuestas (sospecha negativa -> sube ligeramente nuestro umbral de aceptación).
            if (matchHandsObserved >= 4 && callFrequency < 0.25)
            {
                return -0.25 * personality.PlayerReadWeight;
            }

            return 0.0;
        }

        private double GetEnemyEnvitBluffSuspicion()
        {
            if (personality.PlayerReadWeight <= 0.0 || matchHandsObserved < 2) return 0.0;

            double callFrequency = (double)enemyEnvitCallsInMatch / matchHandsObserved;
            double overCalling = Math.Max(0.0, (callFrequency - 0.45) * 1.3);
            double caughtRate = enemyEnvitCallsInMatch > 0
                ? (double)enemyEnvitBluffsCaught / enemyEnvitCallsInMatch
                : 0.0;

            if (overCalling > 0.0 || caughtRate > 0.0)
            {
                double rawSuspicion = Clamp01(overCalling * 0.50 + caughtRate * 0.85);
                return rawSuspicion * personality.PlayerReadWeight;
            }

            if (matchHandsObserved >= 4 && callFrequency < 0.20)
            {
                return -0.25 * personality.PlayerReadWeight;
            }

            return 0.0;
        }

        private double GetScoreStrengthAdjustment(NpcDecisionContext context)
        {
            if (personality.ScoreAwareness <= 0.0) return 0.0;

            int myScore = context.GetScore(selfSide);
            int enemyScore = context.GetScore(EnemySide);
            int diff = enemyScore - myScore;

            // Si vamos perdiendo por bastante o el enemigo está a punto de ganar, arriesgamos más (umbral más bajo)
            if (enemyScore >= context.TargetScore - 3 && diff > 0)
            {
                return 0.09 * personality.ScoreAwareness;
            }
            if (diff >= 4)
            {
                return 0.06 * personality.ScoreAwareness;
            }
            // Si vamos ganando cómodamente, jugamos ligeramente más sólido
            if (diff <= -4)
            {
                return -0.04 * personality.ScoreAwareness;
            }

            return 0.0;
        }

        private int GetScoreEnvitAdjustment(NpcDecisionContext context)
        {
            if (personality.ScoreAwareness < 0.4) return 0;

            int myScore = context.GetScore(selfSide);
            int enemyScore = context.GetScore(EnemySide);
            if (enemyScore >= context.TargetScore - 3 && myScore < enemyScore)
                return 1;
            return 0;
        }

        private bool WouldEnemyLoseIfRejectsEnvit(NpcDecisionContext context, int rejectPoints)
        {
            int myScore = context.GetScore(selfSide);
            return myScore + rejectPoints >= context.TargetScore;
        }

        private bool WouldEnemyLoseIfRejectsTruc(NpcDecisionContext context, int rejectPoints)
        {
            TrucHand hand = context.Hand;
            int myScore = context.GetScore(selfSide);
            int knownPendingMyEnvit =
                hand.EnvitResolved && hand.EnvitWasRejected && hand.EnvitWinner == selfSide
                    ? hand.EnvitPointsAwarded
                    : 0;
            return myScore + knownPendingMyEnvit + rejectPoints >= context.TargetScore;
        }

        /// <summary>
        /// Potencia de carta de referencia que la IA considera "techo" del rival en este combate.
        /// En barajas normales es 100 (As de espadas). Si el rival revela cartas especiales > 100,
        /// las dificultades altas actualizan su techo en función de <see cref="NpcPersonality.CardPlaySkill"/>.
        /// </summary>
        private int GetEffectiveTopCardPower()
        {
            if (maxEnemyPowerObservedInMatch <= AceOfSpadesPower || personality.CardPlaySkill < 0.5)
                return AceOfSpadesPower;

            int excess = maxEnemyPowerObservedInMatch - AceOfSpadesPower;
            return AceOfSpadesPower + (int)Math.Round(excess * personality.CardPlaySkill);
        }

        /// <summary>
        /// Margen de cautela adicional cuando la IA de dificultad media/alta ya ha observado que el
        /// mazo del oponente contiene cartas más fuertes que el As de espadas (0.0 en barajas normales).
        /// </summary>
        private double GetObservedSuperAceCaution()
        {
            if (maxEnemyPowerObservedInMatch <= AceOfSpadesPower || personality.CardPlaySkill < 0.5)
                return 0.0;

            double extraQuality = NormalizeCardPower(maxEnemyPowerObservedInMatch) - 1.0;
            return Math.Min(0.35, extraQuality * 0.45 * personality.CardPlaySkill);
        }

        private int GetUnbeatableTablePowerThreshold()
        {
            // En niveles bajos, la IA asume ingenuamente que el As de espadas (100) en mesa es invencible.
            // En niveles altos sabe que pueden existir cartas especiales superiores (hasta el techo 2.0 -> 150).
            if (personality.CardPlaySkill < 0.75)
                return AceOfSpadesPower;

            return Math.Max(AceOfSpadesPower + StandardPowerSpan, maxEnemyPowerObservedInMatch);
        }

        private double MeasureEnemyHighCardsSpent(CardModel currentTrucEnemyCard)
        {
            double spentWeight = 0.0;
            for (int i = 0; i < enemyPlayedCardsThisHand.Count; i++)
            {
                CardModel c = enemyPlayedCardsThisHand[i];
                if (ReferenceEquals(c, currentTrucEnemyCard)) continue;
                int p = TrucPowerTable.GetPower(c);
                if (p > AceOfSpadesPower)
                {
                    // Gastar una carta especial superior al As libera aún más nuestras cartas restantes
                    spentWeight += NormalizeCardPower(p);
                }
                else if (p >= TrucPowerTable.SevenOrosPower)
                {
                    spentWeight += 1.0;
                }
            }
            return spentWeight;
        }

        private bool HasEffectiveOrPlannedCardAbovePower(
            IReadOnlyList<CardModel> cards,
            CardModel enemyPlayedCardInTruc,
            TrucHand hand,
            NpcDecisionContext context,
            int powerThreshold)
        {
            for (int i = 0; i < cards.Count; i++)
            {
                int immediate = SpecialCardEvaluator.GetImmediateEffectivePower(cards[i], enemyPlayedCardInTruc, hand, context, selfSide);
                int planned = SpecialCardEvaluator.GetPlannedCardPower(cards[i], cards, hand, context, selfSide, personality.CardPlaySkill);
                if (immediate > powerThreshold || planned > powerThreshold)
                    return true;
            }
            return false;
        }

        private int GetBestEffectiveOrPlannedPower(
            IReadOnlyList<CardModel> cards,
            CardModel enemyPlayedCardInTruc,
            TrucHand hand,
            NpcDecisionContext context)
        {
            int best = 0;
            for (int i = 0; i < cards.Count; i++)
            {
                int immediate = SpecialCardEvaluator.GetImmediateEffectivePower(cards[i], enemyPlayedCardInTruc, hand, context, selfSide);
                int planned = SpecialCardEvaluator.GetPlannedCardPower(cards[i], cards, hand, context, selfSide, personality.CardPlaySkill);
                int candidate = Math.Max(immediate, planned);
                if (candidate > best) best = candidate;
            }
            return best;
        }

        private double[] GetSortedPlannedQualitiesDescending(
            IReadOnlyList<CardModel> cards,
            TrucHand hand,
            NpcDecisionContext context)
        {
            double[] qualities = new double[cards.Count];
            for (int i = 0; i < cards.Count; i++)
            {
                int planned = SpecialCardEvaluator.GetPlannedCardPower(cards[i], cards, hand, context, selfSide, personality.CardPlaySkill);
                qualities[i] = NormalizeCardPower(planned);
            }
            Array.Sort(qualities);
            Array.Reverse(qualities);
            return qualities;
        }

        private double EvaluateRemainingPlannedPairQuality(
            IReadOnlyList<CardModel> cards,
            int excludedIndex,
            TrucHand hand,
            NpcDecisionContext context)
        {
            double highest = 0.0;
            double second = 0.0;
            int count = 0;

            for (int i = 0; i < cards.Count; i++)
            {
                if (i == excludedIndex) continue;
                int planned = SpecialCardEvaluator.GetPlannedCardPower(cards[i], cards, hand, context, selfSide, personality.CardPlaySkill);
                double q = NormalizeCardPower(planned);
                count++;
                if (q >= highest)
                {
                    second = highest;
                    highest = q;
                }
                else if (q > second)
                {
                    second = q;
                }
            }

            if (count == 0) return 0.0;
            if (count == 1) return highest;
            return 0.62 * highest + 0.38 * second;
        }

        private double GetBestPlannedQualityExcluding(
            IReadOnlyList<CardModel> cards,
            int excludedIndex,
            TrucHand hand,
            NpcDecisionContext context)
        {
            double best = 0.0;
            for (int i = 0; i < cards.Count; i++)
            {
                if (i == excludedIndex) continue;
                int planned = SpecialCardEvaluator.GetPlannedCardPower(cards[i], cards, hand, context, selfSide, personality.CardPlaySkill);
                double q = NormalizeCardPower(planned);
                if (q > best) best = q;
            }
            return best;
        }

        private static bool HasCardAbovePower(IReadOnlyList<CardModel> cards, int powerThreshold)
        {
            for (int i = 0; i < cards.Count; i++)
            {
                if (TrucPowerTable.GetPower(cards[i]) > powerThreshold)
                    return true;
            }
            return false;
        }

        private PlayerAction CreateTrucOfferAction(TrucLevel targetLevel)
        {
            return targetLevel == TrucLevel.Truc
                ? PlayerAction.CallTruc(selfSide)
                : PlayerAction.Raise(selfSide, (int)targetLevel);
        }

        private static bool nextLevelAllowedForReBluff(TrucLevel nextRaise) =>
            nextRaise == TrucLevel.Retruc || nextRaise == TrucLevel.QuatreVal;

        private static int GetTrucWins(TrucHand hand, int side) =>
            side == ScoreBoard.Player ? hand.PlayerTrucWins : hand.OpponentTrucWins;

        private static int GetEnvit(TrucHand hand, int side) =>
            side == ScoreBoard.Player ? hand.PlayerEnvit : hand.OpponentEnvit;

        private static TrucLevel GetNextTrucLevel(TrucLevel current) => current switch
        {
            TrucLevel.None => TrucLevel.Truc,
            TrucLevel.Truc => TrucLevel.Retruc,
            TrucLevel.Retruc => TrucLevel.QuatreVal,
            TrucLevel.QuatreVal => TrucLevel.JocFora,
            _ => TrucLevel.None
        };

        /// <summary>
        /// Convierte el poder numérico de una carta en calidad normalizada.
        /// Para las cartas tradicionales del Truc (4 = 50 hasta As de espadas = 100) devuelve
        /// exactamente los valores estándar en [0.05, 1.00]. Para cartas especiales más fuertes
        /// que el As (&gt; 100), continúa con el mismo intervalo de poder de 50 puntos (4 -&gt; As)
        /// hasta un techo de 2.00 (poder 150+).
        /// </summary>
        public static double NormalizeCardPower(int power)
        {
            if (power > AceOfSpadesPower)
            {
                double extra = (double)(power - AceOfSpadesPower) / StandardPowerSpan;
                return Math.Min(MaxCardQuality, 1.00 + extra);
            }
            if (power == AceOfSpadesPower) return 1.00;
            if (power >= TrucPowerTable.AceBastosPower) return 0.95;
            if (power >= TrucPowerTable.SevenEspadasPower) return 0.89;
            if (power >= TrucPowerTable.SevenOrosPower) return 0.83;
            if (power >= TrucPowerTable.ThreePower) return 0.68;
            if (power >= TrucPowerTable.SevenWeakPower) return 0.48;
            if (power >= TrucPowerTable.SixPower) return 0.32;
            if (power >= TrucPowerTable.FivePower) return 0.18;
            return 0.05;
        }

        private static double[] GetSortedQualitiesDescending(IReadOnlyList<CardModel> cards)
        {
            double[] qualities = new double[cards.Count];
            for (int i = 0; i < cards.Count; i++)
            {
                qualities[i] = NormalizeCardPower(TrucPowerTable.GetPower(cards[i]));
            }
            Array.Sort(qualities);
            Array.Reverse(qualities);
            return qualities;
        }

        private static int[] GetIndicesSortedByPowerDescending(IReadOnlyList<CardModel> cards)
        {
            int[] indices = new int[cards.Count];
            for (int i = 0; i < cards.Count; i++) indices[i] = i;

            Array.Sort(indices, (a, b) =>
                TrucPowerTable.GetPower(cards[b]).CompareTo(TrucPowerTable.GetPower(cards[a])));
            return indices;
        }

        private static double EvaluateRemainingPairQuality(IReadOnlyList<CardModel> cards, int excludedIndex)
        {
            double highest = 0.0;
            double second = 0.0;
            int count = 0;

            for (int i = 0; i < cards.Count; i++)
            {
                if (i == excludedIndex) continue;
                double q = NormalizeCardPower(TrucPowerTable.GetPower(cards[i]));
                count++;
                if (q >= highest)
                {
                    second = highest;
                    highest = q;
                }
                else if (q > second)
                {
                    second = q;
                }
            }

            if (count == 0) return 0.0;
            if (count == 1) return highest;
            return 0.62 * highest + 0.38 * second;
        }

        private static double GetBestQualityExcluding(IReadOnlyList<CardModel> cards, int excludedIndex)
        {
            double best = 0.0;
            for (int i = 0; i < cards.Count; i++)
            {
                if (i == excludedIndex) continue;
                double q = NormalizeCardPower(TrucPowerTable.GetPower(cards[i]));
                if (q > best) best = q;
            }
            return best;
        }

        private static int GetBestPowerExcluding(IReadOnlyList<CardModel> cards, int excludedIndex)
        {
            int best = 0;
            for (int i = 0; i < cards.Count; i++)
            {
                if (i == excludedIndex) continue;
                int p = TrucPowerTable.GetPower(cards[i]);
                if (p > best) best = p;
            }
            return best;
        }

        private static int GetBestPower(IReadOnlyList<CardModel> cards)
        {
            int best = 0;
            for (int i = 0; i < cards.Count; i++)
            {
                int p = TrucPowerTable.GetPower(cards[i]);
                if (p > best) best = p;
            }
            return best;
        }

        private static int FindLowestPowerIndex(IReadOnlyList<CardModel> cards)
        {
            int lowestIdx = 0;
            int lowestPower = TrucPowerTable.GetPower(cards[0]);
            for (int i = 1; i < cards.Count; i++)
            {
                int p = TrucPowerTable.GetPower(cards[i]);
                if (p < lowestPower)
                {
                    lowestPower = p;
                    lowestIdx = i;
                }
            }
            return lowestIdx;
        }

        private static int FindHighestPowerIndex(IReadOnlyList<CardModel> cards)
        {
            int highestIdx = 0;
            int highestPower = TrucPowerTable.GetPower(cards[0]);
            for (int i = 1; i < cards.Count; i++)
            {
                int p = TrucPowerTable.GetPower(cards[i]);
                if (p > highestPower)
                {
                    highestPower = p;
                    highestIdx = i;
                }
            }
            return highestIdx;
        }

        private static double Clamp01(double value) => Math.Max(0.0, Math.Min(1.0, value));
        private static double ClampStrength(double value, double maxStrength) => Math.Max(0.0, Math.Min(maxStrength, value));
    }
}
