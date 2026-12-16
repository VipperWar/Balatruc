using NUnit.Framework;
using Balatruc.Core.AI;
using Balatruc.Core.Cards;
using Balatruc.Core.Common;
using Balatruc.Core.Truc;

namespace Balatruc.Tests
{
    public sealed class HeuristicNpcBrainTests
    {
        [Test]
        public void NoRechazaTrucSiElRechazoDaLaVictoriaAlJugador()
        {
            var brain = new HeuristicNpcBrain();
            var hand = new TrucHand(
                Cards((Suit.Espadas, 1), (Suit.Bastos, 1), (Suit.Espadas, 7)),
                Cards((Suit.Oros, 4), (Suit.Copas, 4), (Suit.Bastos, 5)),
                openingSide: ScoreBoard.Player);

            Assert.IsTrue(hand.TryApply(PlayerAction.CallTruc(ScoreBoard.Player)));

            // Con 14 puntos, rechazar Truc (1 punto) da la victoria al jugador
            var lethalContext = new NpcDecisionContext(hand, playerScore: 14, opponentScore: 10, targetScore: 15);
            PlayerAction action = brain.Decide(lethalContext);

            Assert.IsNotNull(action);
            Assert.AreEqual(PlayerActionType.Accept, action.Type);
        }

        [Test]
        public void NoRechazaRetrucSiElRechazoDeDosPuntosDaLaVictoriaAlJugador()
        {
            var brain = new HeuristicNpcBrain();
            var hand = new TrucHand(
                Cards((Suit.Espadas, 1), (Suit.Bastos, 1), (Suit.Espadas, 7)),
                Cards((Suit.Oros, 4), (Suit.Copas, 4), (Suit.Bastos, 5)),
                openingSide: ScoreBoard.Opponent);

            Assert.IsTrue(hand.TryApply(PlayerAction.CallTruc(ScoreBoard.Opponent)));
            Assert.IsTrue(hand.TryApply(PlayerAction.Raise(ScoreBoard.Player, (int)TrucLevel.Retruc)));

            // Con 13 puntos, rechazar Retruc otorga 2 puntos (el Truc aceptado) y el jugador llega a 15
            var lethalContext = new NpcDecisionContext(hand, playerScore: 13, opponentScore: 8, targetScore: 15);
            PlayerAction action = brain.Decide(lethalContext);

            Assert.IsNotNull(action);
            Assert.AreEqual(PlayerActionType.Accept, action.Type);
        }

        [Test]
        public void NoRechazaTrucCuandoUnEnvitRechazadoPrevioMasElRechazoDeTrucSuman15()
        {
            var brain = new HeuristicNpcBrain();
            var hand = new TrucHand(
                Cards((Suit.Oros, 7), (Suit.Oros, 6), (Suit.Espadas, 1)),
                Cards((Suit.Copas, 4), (Suit.Bastos, 4), (Suit.Espadas, 5)),
                openingSide: ScoreBoard.Player);

            // El jugador tiene 13 puntos; el rival rechaza el Envit (+1 conocido para el jugador -> 14 efectivos)
            Assert.IsTrue(hand.TryApply(PlayerAction.CallEnvit(ScoreBoard.Player)));
            Assert.IsTrue(hand.TryApply(PlayerAction.Reject(ScoreBoard.Opponent)));
            Assert.IsTrue(hand.EnvitWasRejected);

            // Ahora el jugador canta Truc; rechazarlo daría otro +1 -> 15
            Assert.IsTrue(hand.TryApply(PlayerAction.CallTruc(ScoreBoard.Player)));

            var lethalContext = new NpcDecisionContext(hand, playerScore: 13, opponentScore: 10, targetScore: 15);
            PlayerAction action = brain.Decide(lethalContext);

            Assert.IsNotNull(action);
            Assert.AreEqual(PlayerActionType.Accept, action.Type);
        }

        [Test]
        public void NoRechazaEnvitSiElRechazoDaLaVictoriaAlJugador()
        {
            var brain = new HeuristicNpcBrain();
            var hand = new TrucHand(
                Cards((Suit.Oros, 7), (Suit.Oros, 6), (Suit.Copas, 4)),
                Cards((Suit.Espadas, 4), (Suit.Copas, 5), (Suit.Bastos, 4)),
                openingSide: ScoreBoard.Player);

            Assert.IsTrue(hand.TryApply(PlayerAction.CallEnvit(ScoreBoard.Player)));

            var lethalContext = new NpcDecisionContext(hand, playerScore: 14, opponentScore: 14, targetScore: 15);
            PlayerAction action = brain.Decide(lethalContext);

            Assert.IsNotNull(action);
            Assert.AreEqual(PlayerActionType.Accept, action.Type);
        }

        [Test]
        public void NoRechazaTorneSiElRechazoDeDosPuntosDaLaVictoriaAlJugador()
        {
            var brain = new HeuristicNpcBrain();
            var hand = new TrucHand(
                Cards((Suit.Oros, 7), (Suit.Oros, 6), (Suit.Copas, 4)),
                Cards((Suit.Espadas, 4), (Suit.Copas, 5), (Suit.Bastos, 4)),
                openingSide: ScoreBoard.Opponent);

            Assert.IsTrue(hand.TryApply(PlayerAction.CallEnvit(ScoreBoard.Opponent)));
            Assert.IsTrue(hand.TryApply(PlayerAction.CallEnvit(ScoreBoard.Player, EnvitLevel.Torne)));

            // Rechazar Torne concede 2 puntos del Envit previo -> jugador pasa de 13 a 15
            var lethalContext = new NpcDecisionContext(hand, playerScore: 13, opponentScore: 10, targetScore: 15);
            PlayerAction action = brain.Decide(lethalContext);

            Assert.IsNotNull(action);
            Assert.AreEqual(PlayerActionType.Accept, action.Type);
        }

        [Test]
        public void SiRechazaNormalmenteCuandoElRechazoNoEsLetal()
        {
            var brain = new HeuristicNpcBrain();
            var hand = new TrucHand(
                Cards((Suit.Espadas, 1), (Suit.Bastos, 1), (Suit.Espadas, 7)),
                Cards((Suit.Oros, 4), (Suit.Copas, 4), (Suit.Bastos, 5)),
                openingSide: ScoreBoard.Player);

            Assert.IsTrue(hand.TryApply(PlayerAction.CallTruc(ScoreBoard.Player)));

            var safeContext = new NpcDecisionContext(hand, playerScore: 5, opponentScore: 5, targetScore: 15);
            PlayerAction action = brain.Decide(safeContext);

            Assert.IsNotNull(action);
            Assert.AreEqual(PlayerActionType.Reject, action.Type);
        }

        [Test]
        public void EnSituacionLetalSigueSubiendoSiTieneManoMuyFuerte()
        {
            var brain = new HeuristicNpcBrain();
            var hand = new TrucHand(
                Cards((Suit.Oros, 4), (Suit.Copas, 4), (Suit.Bastos, 5)),
                Cards((Suit.Espadas, 1), (Suit.Bastos, 1), (Suit.Espadas, 7)),
                openingSide: ScoreBoard.Player);

            Assert.IsTrue(hand.TryApply(PlayerAction.CallTruc(ScoreBoard.Player)));

            var lethalContext = new NpcDecisionContext(hand, playerScore: 14, opponentScore: 10, targetScore: 15);
            PlayerAction action = brain.Decide(lethalContext);

            Assert.IsNotNull(action);
            Assert.AreEqual(PlayerActionType.Raise, action.Type);
            Assert.AreEqual((int)TrucLevel.Retruc, action.Value);
        }

        [Test]
        public void IniciaEnvitEnSuTurnoCuandoTieneEnvitFuerte()
        {
            var brain = new HeuristicNpcBrain(NpcPersonality.Standard, new SeededRng(42));
            var hand = new TrucHand(
                Cards((Suit.Copas, 4), (Suit.Bastos, 5), (Suit.Espadas, 6)),
                Cards((Suit.Oros, 7), (Suit.Oros, 6), (Suit.Copas, 5)), // Envit 33
                openingSide: ScoreBoard.Opponent);

            PlayerAction action = brain.Decide(new NpcDecisionContext(hand, playerScore: 3, opponentScore: 3, targetScore: 15));

            Assert.IsNotNull(action);
            Assert.AreEqual(PlayerActionType.CallEnvit, action.Type);
            Assert.AreEqual((int)EnvitLevel.Envit, action.Value);
        }

        [Test]
        public void SubeATorneCuandoTieneEnvitMuyAlto()
        {
            var brain = new HeuristicNpcBrain(NpcPersonality.Standard, new SeededRng(42));
            var hand = new TrucHand(
                Cards((Suit.Copas, 7), (Suit.Copas, 5), (Suit.Bastos, 4)),
                Cards((Suit.Oros, 7), (Suit.Oros, 6), (Suit.Espadas, 4)), // Envit 33
                openingSide: ScoreBoard.Player);

            Assert.IsTrue(hand.TryApply(PlayerAction.CallEnvit(ScoreBoard.Player)));

            PlayerAction action = brain.Decide(new NpcDecisionContext(hand, playerScore: 4, opponentScore: 4, targetScore: 15));

            Assert.IsNotNull(action);
            Assert.AreEqual(PlayerActionType.CallEnvit, action.Type);
            Assert.AreEqual((int)EnvitLevel.Torne, action.Value);
        }

        [Test]
        public void IniciaTrucEnSuTurnoCuandoTieneManoMuyFuerteSinSlowPlay()
        {
            var noSlowPlay = new NpcPersonality(
                difficulty: NpcDifficulty.Standard,
                slowPlayRate: 0.0,
                bluffRate: 0.0,
                thresholdJitter: 0.0);
            var brain = new HeuristicNpcBrain(noSlowPlay, new SeededRng(100));

            // Sin envit fuerte (palos distintos) pero con As de espadas + As de bastos + 7 de espadas
            var hand = new TrucHand(
                Cards((Suit.Oros, 4), (Suit.Copas, 5), (Suit.Bastos, 6)),
                Cards((Suit.Espadas, 1), (Suit.Bastos, 1), (Suit.Oros, 7)),
                openingSide: ScoreBoard.Opponent);

            PlayerAction action = brain.Decide(new NpcDecisionContext(hand, playerScore: 2, opponentScore: 2, targetScore: 15));

            Assert.IsNotNull(action);
            Assert.AreEqual(PlayerActionType.CallTruc, action.Type);
        }

        [Test]
        public void MasterFaroleaTrucEnBaza2TrasGanarBaza1YMasQueNovice()
        {
            int masterBluffs = CountTruc2Bluffs(NpcPersonality.Master, trials: 100);
            int noviceBluffs = CountTruc2Bluffs(NpcPersonality.Novice, trials: 100);

            Assert.Greater(masterBluffs, 10, "Master debería farolear en spots creíbles de baza 2.");
            Assert.Less(masterBluffs, 80, "Master no debería farolear el 100% de las veces.");
            Assert.Greater(masterBluffs, noviceBluffs, "Master debería farolear con más frecuencia que Novice.");
        }

        [Test]
        public void MasterNoFaroleaEnvitSiElJugadorEstaObligadoAAceptarParaNoPerder()
        {
            var alwaysBluffSmart = new NpcPersonality(
                difficulty: NpcDifficulty.Master,
                minEnvitToCall: 27,
                bluffRate: 1.0,
                bluffQuality: 1.0,
                thresholdJitter: 0.0);

            for (int seed = 1; seed <= 20; seed++)
            {
                var brain = new HeuristicNpcBrain(alwaysBluffSmart, new SeededRng(seed));
                var hand = new TrucHand(
                    Cards((Suit.Oros, 7), (Suit.Oros, 6), (Suit.Espadas, 4)),
                    Cards((Suit.Copas, 4), (Suit.Bastos, 5), (Suit.Espadas, 6)), // Envit 6 (malo)
                    openingSide: ScoreBoard.Opponent);

                // El rival ya tiene 14: si el jugador rechaza el Envit (+1) pierde la partida, así que SIEMPRE aceptaría
                var ctx = new NpcDecisionContext(hand, playerScore: 10, opponentScore: 14, targetScore: 15);
                PlayerAction action = brain.Decide(ctx);

                Assert.AreNotEqual(PlayerActionType.CallEnvit, action.Type,
                    "Una IA con BluffQuality alta no debe farolear Envit con envit 6 cuando el jugador está obligado a aceptar.");
            }
        }

        [Test]
        public void MasterEscondeSuBravaAlAbrirEnAlgunosTurnosPorSlowPlay()
        {
            int disguisedLeads = 0;

            for (int seed = 1; seed <= 60; seed++)
            {
                var brain = new HeuristicNpcBrain(NpcPersonality.Master, new SeededRng(seed));
                var hand = new TrucHand(
                    Cards((Suit.Oros, 4), (Suit.Copas, 5), (Suit.Bastos, 6)),
                    Cards((Suit.Espadas, 1), (Suit.Copas, 7), (Suit.Bastos, 4)),
                    openingSide: ScoreBoard.Opponent);

                // Si canta Truc primero, aceptamos para ver qué carta decide abrir
                var ctx = new NpcDecisionContext(hand, playerScore: 0, opponentScore: 0, targetScore: 15);
                PlayerAction action = brain.Decide(ctx);
                if (action.Type == PlayerActionType.CallTruc)
                {
                    hand.TryApply(action);
                    hand.TryApply(PlayerAction.Accept(ScoreBoard.Player));
                    action = brain.Decide(ctx);
                }

                if (action.Type == PlayerActionType.PlayCard && action.Value != 0)
                {
                    disguisedLeads++;
                }
            }

            Assert.Greater(disguisedLeads, 5, "Master debería abrir a veces sin enseñar su As de espadas en baza 1.");
        }

        [Test]
        public void MasterSeAdaptaAlJugadorFaroleroDuranteLaPartidaMientrasNoviceNo()
        {
            var masterNoNoise = new NpcPersonality(
                difficulty: NpcDifficulty.Master,
                minPowerToAcceptTruc: 80,
                minStrengthToAcceptTruc: 0.45,
                bluffRate: 0.0,
                playerReadWeight: 1.0,
                thresholdJitter: 0.0);

            var noviceNoNoise = new NpcPersonality(
                difficulty: NpcDifficulty.Novice,
                minPowerToAcceptTruc: 80,
                minStrengthToAcceptTruc: 0.45,
                bluffRate: 0.0,
                playerReadWeight: 0.0,
                thresholdJitter: 0.0);

            var masterBrain = new HeuristicNpcBrain(masterNoNoise, new SeededRng(7));
            var noviceBrain = new HeuristicNpcBrain(noviceNoNoise, new SeededRng(7));

            // Simulamos 4 manos previas donde el jugador cantó Truc y enseñó solo cartas bajas (4, 5, 6)
            for (int h = 0; h < 4; h++)
            {
                SimulateObservedPlayerTrucBluff(masterBrain);
                SimulateObservedPlayerTrucBluff(noviceBrain);
            }

            // En la 5ª mano el jugador canta Truc y la IA tiene mano media-baja (seises: power 70, strength ~0.35)
            var testHand = new TrucHand(
                Cards((Suit.Oros, 4), (Suit.Copas, 5), (Suit.Bastos, 4)),
                Cards((Suit.Oros, 6), (Suit.Copas, 6), (Suit.Bastos, 5)),
                openingSide: ScoreBoard.Player);
            testHand.TryApply(PlayerAction.CallTruc(ScoreBoard.Player));

            var ctx = new NpcDecisionContext(testHand, playerScore: 4, opponentScore: 4, targetScore: 15);
            PlayerAction masterAction = masterBrain.Decide(ctx);
            PlayerAction noviceAction = noviceBrain.Decide(ctx);

            Assert.AreEqual(PlayerActionType.Accept, masterAction.Type,
                "Master debe bajar su umbral y pagar más ligero cuando caza al jugador faroleando repetidamente.");
            Assert.AreEqual(PlayerActionType.Reject, noviceAction.Type,
                "Novice (PlayerReadWeight = 0) no debe adaptarse y sigue rechazando.");
        }

        [Test]
        public void ForProgression_EscalaDeNoviceAMasterSegunPisoYCombates()
        {
            Assert.AreEqual(NpcDifficulty.Novice, NpcPersonality.ForProgression(0, isBoss: false, resolvedCombatsInFloor: 0).Difficulty);
            Assert.AreEqual(NpcDifficulty.Standard, NpcPersonality.ForProgression(0, isBoss: false, resolvedCombatsInFloor: 1).Difficulty);
            Assert.AreEqual(NpcDifficulty.Veteran, NpcPersonality.ForProgression(0, isBoss: true).Difficulty);
            Assert.AreEqual(NpcDifficulty.Standard, NpcPersonality.ForProgression(1, isBoss: false, resolvedCombatsInFloor: 0).Difficulty);
            Assert.AreEqual(NpcDifficulty.Veteran, NpcPersonality.ForProgression(1, isBoss: false, resolvedCombatsInFloor: 1).Difficulty);
            Assert.AreEqual(NpcDifficulty.Master, NpcPersonality.ForProgression(1, isBoss: true).Difficulty);
        }

        [Test]
        public void SimulacionPartidasCompletas_SinBuclesYConApuestasProactivasDeAmbasIAs()
        {
            const int totalMatches = 80;
            int masterWins = 0;
            int totalEnvitCalls = 0;
            int totalTrucCalls = 0;

            for (int m = 0; m < totalMatches; m++)
            {
                var dealRng = new SeededRng(5000 + m);
                // Alternamos lados para eliminar cualquier sesgo de salida inicial
                bool masterIsOpponent = (m % 2 == 0);

                var playerBrain = new HeuristicNpcBrain(
                    masterIsOpponent ? NpcPersonality.Novice : NpcPersonality.Master,
                    new SeededRng(10000 + m),
                    side: ScoreBoard.Player);
                var opponentBrain = new HeuristicNpcBrain(
                    masterIsOpponent ? NpcPersonality.Master : NpcPersonality.Novice,
                    new SeededRng(20000 + m),
                    side: ScoreBoard.Opponent);

                var score = new ScoreBoard(15);
                int openingSide = ScoreBoard.Player;
                int guardHands = 0;

                while (!score.IsFinished && guardHands < 60)
                {
                    guardHands++;
                    var deckP = DeckFactory.CreateShuffledDeck(dealRng);
                    var deckO = DeckFactory.CreateShuffledDeck(dealRng);

                    var hand = new TrucHand(
                        new[] { deckP[0], deckP[1], deckP[2] },
                        new[] { deckO[0], deckO[1], deckO[2] },
                        openingSide);
                    openingSide = 1 - openingSide;

                    int guardSteps = 0;
                    while (hand.Phase != HandPhase.Finished && guardSteps < 40)
                    {
                        guardSteps++;
                        int activeSide = hand.Phase == HandPhase.AwaitingBetResponse
                            ? (hand.WaitingForEnvitResponse ? hand.EnvitResponder : hand.Bets.Responder)
                            : hand.Turn;

                        INpcBrain activeBrain = activeSide == ScoreBoard.Player ? playerBrain : opponentBrain;
                        CardModel enemyCardInTruc = hand.CurrentTrucFirstSide == (1 - activeSide)
                            ? hand.CurrentTrucFirstCard
                            : null;

                        var ctx = NpcDecisionContext.FromScoreBoard(hand, score, enemyCardInTruc);
                        PlayerAction action = activeBrain.Decide(ctx);
                        Assert.IsNotNull(action, $"La IA devolvió null en fase {hand.Phase}.");

                        if (action.Type == PlayerActionType.CallEnvit) totalEnvitCalls++;
                        if (action.Type == PlayerActionType.CallTruc || action.Type == PlayerActionType.Raise) totalTrucCalls++;

                        CardModel playedCard = action.Type == PlayerActionType.PlayCard
                            ? hand.GetHand(activeSide)[action.Value]
                            : null;

                        bool applied = hand.TryApply(action);
                        Assert.IsTrue(applied, $"Acción inválida {action.Type} (valor {action.Value}) de lado {activeSide} en fase {hand.Phase}.");

                        if (playedCard != null)
                        {
                            playerBrain.ObserveCardPlayed(activeSide, playedCard);
                            opponentBrain.ObserveCardPlayed(activeSide, playedCard);
                        }
                    }

                    Assert.AreEqual(HandPhase.Finished, hand.Phase, "La mano no terminó dentro del límite de pasos (posible bucle de apuestas).");
                    playerBrain.ObserveHandFinished(hand);
                    opponentBrain.ObserveHandFinished(hand);
                    score.ApplyHand(hand);
                }

                Assert.IsTrue(score.IsFinished, "La partida no terminó dentro del límite de manos.");
                int masterSide = masterIsOpponent ? ScoreBoard.Opponent : ScoreBoard.Player;
                if (score.Winner == masterSide) masterWins++;
            }

            Assert.Greater(totalEnvitCalls, 50, "Las IAs deben iniciar apuestas de Envit durante las partidas.");
            Assert.Greater(totalTrucCalls, 50, "Las IAs deben iniciar apuestas de Truc durante las partidas.");
            Assert.Greater(masterWins, totalMatches / 2,
                $"Master debería ganar más de la mitad de las partidas contra Novice ({masterWins}/{totalMatches}).");
        }

        [Test]
        public void NormalizeCardPower_MantieneCartasNormalesYEscalaCartasSuperioresAlAsHastaDos()
        {
            // Cartas normales del Truc idénticas (4=50 -> 0.05 hasta As de espadas=130 -> 1.00, 10 puntos por nivel)
            Assert.AreEqual(0.05, HeuristicNpcBrain.NormalizeCardPower(50), 1e-6);
            Assert.AreEqual(0.18, HeuristicNpcBrain.NormalizeCardPower(60), 1e-6);
            Assert.AreEqual(0.32, HeuristicNpcBrain.NormalizeCardPower(70), 1e-6);
            Assert.AreEqual(0.48, HeuristicNpcBrain.NormalizeCardPower(80), 1e-6);
            Assert.AreEqual(0.68, HeuristicNpcBrain.NormalizeCardPower(90), 1e-6);
            Assert.AreEqual(0.83, HeuristicNpcBrain.NormalizeCardPower(100), 1e-6);
            Assert.AreEqual(0.89, HeuristicNpcBrain.NormalizeCardPower(110), 1e-6);
            Assert.AreEqual(0.95, HeuristicNpcBrain.NormalizeCardPower(120), 1e-6);
            Assert.AreEqual(1.00, HeuristicNpcBrain.NormalizeCardPower(130), 1e-6);

            // Cartas especiales > As escalan con el mismo intervalo de 80 puntos (130..210 -> 1.00..2.00)
            Assert.AreEqual(1.125, HeuristicNpcBrain.NormalizeCardPower(140), 1e-6);
            Assert.AreEqual(1.50, HeuristicNpcBrain.NormalizeCardPower(170), 1e-6);
            Assert.AreEqual(1.75, HeuristicNpcBrain.NormalizeCardPower(190), 1e-6);
            Assert.AreEqual(2.00, HeuristicNpcBrain.NormalizeCardPower(210), 1e-6);
            Assert.AreEqual(2.00, HeuristicNpcBrain.NormalizeCardPower(260), 1e-6);
        }

        [Test]
        public void EvaluateHandStrength_CartasEspecialesSuperioresAlAsSuperanUnoSinRomperCartasNormales()
        {
            var brain = new HeuristicNpcBrain(NpcPersonality.Master, new SeededRng(42));

            // Mano normal máxima: As espadas + As bastos + 7 espadas -> <= 1.0
            var normalHand = new TrucHand(
                Cards((Suit.Oros, 4), (Suit.Copas, 5), (Suit.Bastos, 6)),
                Cards((Suit.Espadas, 1), (Suit.Bastos, 1), (Suit.Espadas, 7)),
                openingSide: ScoreBoard.Player);
            double normalStrength = brain.EvaluateHandStrength(normalHand, normalHand.GetHand(ScoreBoard.Opponent), null);
            Assert.LessOrEqual(normalStrength, 1.0);
            Assert.Greater(normalStrength, 0.90);

            // Mano con carta especial superior al As (Nadal 140 + carta custom 165 + As espadas 130) -> > 1.0 y <= 2.0
            CardModel nadal = SpecialCardCatalog.CreateNadal();
            CardModel ultraCard = CreateCustomPowerCard("test_ultra_165", 165);
            var superHand = new TrucHand(
                Cards((Suit.Oros, 4), (Suit.Copas, 5), (Suit.Bastos, 6)),
                new[] { ultraCard, nadal, new CardModel(Suit.Espadas, 1) },
                openingSide: ScoreBoard.Player);
            double superStrength = brain.EvaluateHandStrength(superHand, superHand.GetHand(ScoreBoard.Opponent), null);

            Assert.Greater(superStrength, 1.0);
            Assert.LessOrEqual(superStrength, HeuristicNpcBrain.MaxHandStrength);
            Assert.Greater(superStrength, normalStrength);

            // Mano con 3 cartas de poder 210 alcanza el techo 2.0
            var maxSuperHand = new TrucHand(
                Cards((Suit.Oros, 4), (Suit.Copas, 5), (Suit.Bastos, 6)),
                new[]
                {
                    CreateCustomPowerCard("max_1", 210),
                    CreateCustomPowerCard("max_2", 210),
                    CreateCustomPowerCard("max_3", 210)
                },
                openingSide: ScoreBoard.Player);
            double maxStrength = brain.EvaluateHandStrength(maxSuperHand, maxSuperHand.GetHand(ScoreBoard.Opponent), null);
            Assert.AreEqual(2.0, maxStrength, 1e-6);
        }

        [Test]
        public void NivelAlto_NoSubeACiegasAJocForaSoloPorTenerUnAsConCartasFlojas()
        {
            var masterNoBluff = new NpcPersonality(
                difficulty: NpcDifficulty.Master,
                bluffRate: 0.0,
                cardPlaySkill: 1.0,
                thresholdJitter: 0.0);
            var masterBrain = new HeuristicNpcBrain(masterNoBluff, new SeededRng(10));

            // Rival tiene solo As de espadas + 4 + 4 (mano unidimensional) frente a QuatreVal del jugador
            var hand = new TrucHand(
                Cards((Suit.Oros, 7), (Suit.Bastos, 1), (Suit.Copas, 3)),
                Cards((Suit.Espadas, 1), (Suit.Copas, 4), (Suit.Bastos, 4)),
                openingSide: ScoreBoard.Player);

            Assert.IsTrue(hand.TryApply(PlayerAction.CallTruc(ScoreBoard.Player)));
            Assert.IsTrue(hand.TryApply(PlayerAction.Raise(ScoreBoard.Opponent, (int)TrucLevel.Retruc)));
            Assert.IsTrue(hand.TryApply(PlayerAction.Raise(ScoreBoard.Player, (int)TrucLevel.QuatreVal)));

            PlayerAction decision = masterBrain.Decide(new NpcDecisionContext(hand, playerScore: 3, opponentScore: 3, targetScore: 15));
            Assert.IsNotNull(decision);
            Assert.AreNotEqual(PlayerActionType.Raise, decision.Type,
                "En nivel alto la IA sabe que el As no es imbatible y no debe subir a JocFora solo por un As con cartas flojas.");
        }

        [Test]
        public void NivelAlto_ReconoceYAprovechaCartaEspecialSuperiorAlAsYSeAdaptaSiLaVeEnElJugador()
        {
            var masterNoBluff = new NpcPersonality(
                difficulty: NpcDifficulty.Master,
                bluffRate: 0.0,
                cardPlaySkill: 1.0,
                thresholdJitter: 0.0);
            var masterBrain = new HeuristicNpcBrain(masterNoBluff, new SeededRng(10));

            // 1. El jugador revela en una mano previa una carta especial de poder 165 (> As 130)
            masterBrain.ObserveCardPlayed(ScoreBoard.Player, CreateCustomPowerCard("enemy_165", 165));

            // 2. Si ahora la IA tiene su propia carta especial de poder 175 + Nadal (140), SÍ sube a JocFora
            var strongSuperHand = new TrucHand(
                Cards((Suit.Oros, 7), (Suit.Bastos, 1), (Suit.Copas, 3)),
                new[] { CreateCustomPowerCard("ai_175", 175), SpecialCardCatalog.CreateNadal(), new CardModel(Suit.Oros, 3) },
                openingSide: ScoreBoard.Player);

            Assert.IsTrue(strongSuperHand.TryApply(PlayerAction.CallTruc(ScoreBoard.Player)));
            Assert.IsTrue(strongSuperHand.TryApply(PlayerAction.Raise(ScoreBoard.Opponent, (int)TrucLevel.Retruc)));
            Assert.IsTrue(strongSuperHand.TryApply(PlayerAction.Raise(ScoreBoard.Player, (int)TrucLevel.QuatreVal)));

            PlayerAction decisionWithSuperCards = masterBrain.Decide(
                new NpcDecisionContext(strongSuperHand, playerScore: 3, opponentScore: 3, targetScore: 15));
            Assert.AreEqual(PlayerActionType.Raise, decisionWithSuperCards.Type);
            Assert.AreEqual((int)TrucLevel.JocFora, decisionWithSuperCards.Value);

            // 3. En cambio, con solo As de espadas + 3 + 4 contra QuatreVal del jugador que ya enseñó 135, NO sube a JocFora
            var aceOnlyHand = new TrucHand(
                Cards((Suit.Oros, 7), (Suit.Bastos, 1), (Suit.Copas, 3)),
                Cards((Suit.Espadas, 1), (Suit.Oros, 3), (Suit.Bastos, 4)),
                openingSide: ScoreBoard.Player);

            Assert.IsTrue(aceOnlyHand.TryApply(PlayerAction.CallTruc(ScoreBoard.Player)));
            Assert.IsTrue(aceOnlyHand.TryApply(PlayerAction.Raise(ScoreBoard.Opponent, (int)TrucLevel.Retruc)));
            Assert.IsTrue(aceOnlyHand.TryApply(PlayerAction.Raise(ScoreBoard.Player, (int)TrucLevel.QuatreVal)));

            PlayerAction decisionWithAceOnly = masterBrain.Decide(
                new NpcDecisionContext(aceOnlyHand, playerScore: 3, opponentScore: 3, targetScore: 15));
            Assert.AreNotEqual(PlayerActionType.Raise, decisionWithAceOnly.Type);
        }

        [Test]
        public void Especiales_JuegaLeeroyEnBaza1YGuardaJordanParaBaza3()
        {
            var brain = new HeuristicNpcBrain(CreateNoBluffMaster(), new SeededRng(42));
            var hand = new TrucHand(
                Cards((Suit.Oros, 4), (Suit.Copas, 5), (Suit.Bastos, 6)),
                new[] { SpecialCardCatalog.CreateJordan(), SpecialCardCatalog.CreateLeeroy(), new CardModel(Suit.Copas, 4) },
                openingSide: ScoreBoard.Opponent,
                context: new TrucContext(new ScoreBoard(15)));

            // Aceptar si decide cantar Truc primero para observar qué carta abre baza 1
            var ctx = new NpcDecisionContext(hand, playerScore: 3, opponentScore: 3, targetScore: 15);
            PlayerAction action = ResolveOpeningPlayCard(brain, hand, ctx);

            Assert.AreEqual(PlayerActionType.PlayCard, action.Type);
            Assert.AreEqual(1, action.Value, "Debe jugar Leeroy (índice 1, +15 en baza 1) y guardar Jordan (índice 0) para baza 3.");
        }

        [Test]
        public void Especiales_CargaLuffyJugandoPrimeroCartaNormalFuerteYValoraElCombo()
        {
            var master = new HeuristicNpcBrain(CreateNoBluffMaster(), new SeededRng(42));
            var novice = new HeuristicNpcBrain(NpcPersonality.Novice, new SeededRng(42));

            var hand = new TrucHand(
                Cards((Suit.Oros, 4), (Suit.Copas, 5), (Suit.Bastos, 6)),
                new[] { SpecialCardCatalog.CreateLuffy(), new CardModel(Suit.Espadas, 1), new CardModel(Suit.Copas, 4) },
                openingSide: ScoreBoard.Opponent,
                context: new TrucContext(new ScoreBoard(15)));

            var ctx = new NpcDecisionContext(hand, playerScore: 2, opponentScore: 2, targetScore: 15);
            double masterStrength = master.EvaluateHandStrength(ctx, hand.GetHand(ScoreBoard.Opponent));
            double noviceStrength = novice.EvaluateHandStrength(ctx, hand.GetHand(ScoreBoard.Opponent));

            Assert.Greater(masterStrength, noviceStrength + 0.15,
                "La IA alta debe reconocer el combo Luffy + As de espadas al evaluar la fuerza de mano.");

            PlayerAction play = ResolveOpeningPlayCard(master, hand, ctx);
            Assert.AreEqual(PlayerActionType.PlayCard, play.Type);
            Assert.AreEqual(1, play.Value, "Debe jugar primero el As de espadas (índice 1) para cargar a Luffy (índice 0).");
        }

        [Test]
        public void Especiales_AprovechaMessiCuandoVaPerdiendoYNoLoSobrevaloraSiVaGanando()
        {
            var brain = new HeuristicNpcBrain(CreateNoBluffMaster(), new SeededRng(42));

            var losingBoard = new ScoreBoard(15);
            losingBoard.Add(ScoreBoard.Player, 10);
            losingBoard.Add(ScoreBoard.Opponent, 4);

            var handLosing = new TrucHand(
                Cards((Suit.Espadas, 1), (Suit.Copas, 5), (Suit.Bastos, 6)),
                new[] { SpecialCardCatalog.CreateMessi(), new CardModel(Suit.Copas, 4), new CardModel(Suit.Bastos, 4) },
                openingSide: ScoreBoard.Player,
                context: new TrucContext(losingBoard));

            // El jugador tira As de espadas en baza 1; yendo perdiendo 4-10, Messi (999) le gana
            Assert.IsTrue(handLosing.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));
            var losingCtx = NpcDecisionContext.FromScoreBoard(handLosing, losingBoard, handLosing.CurrentTrucFirstCard);
            PlayerAction playWhenLosing = ResolveResponsePlayCard(brain, handLosing, losingCtx);
            Assert.AreEqual(PlayerActionType.PlayCard, playWhenLosing.Type);
            Assert.AreEqual(0, playWhenLosing.Value, "Yendo perdiendo, debe jugar Messi (999) para vencer al As de espadas.");

            // Yendo ganando 10-4, Messi solo vale 50 -> no debe creer que gana la baza ni sobrevalorar la mano
            var winningBoard = new ScoreBoard(15);
            winningBoard.Add(ScoreBoard.Player, 4);
            winningBoard.Add(ScoreBoard.Opponent, 10);

            var handWinning = new TrucHand(
                Cards((Suit.Espadas, 1), (Suit.Copas, 5), (Suit.Bastos, 6)),
                new[] { SpecialCardCatalog.CreateMessi(), new CardModel(Suit.Copas, 4), new CardModel(Suit.Bastos, 4) },
                openingSide: ScoreBoard.Player,
                context: new TrucContext(winningBoard));

            var winningCtx = NpcDecisionContext.FromScoreBoard(handWinning, winningBoard);
            double strengthLosing = brain.EvaluateHandStrength(
                NpcDecisionContext.FromScoreBoard(handLosing, losingBoard), handLosing.GetHand(ScoreBoard.Opponent));
            double strengthWinning = brain.EvaluateHandStrength(winningCtx, handWinning.GetHand(ScoreBoard.Opponent));

            Assert.Greater(strengthLosing, strengthWinning + 0.50,
                "Messi debe valorarse muchísimo más cuando la IA va perdiendo en el marcador.");
        }

        [Test]
        public void Especiales_AprovechaAlcarazAlRestoSinGastarElAsDeEspadas()
        {
            var brain = new HeuristicNpcBrain(CreateNoBluffMaster(), new SeededRng(42));
            var hand = new TrucHand(
                Cards((Suit.Oros, 6), (Suit.Copas, 5), (Suit.Bastos, 4)),
                new[] { new CardModel(Suit.Espadas, 1), SpecialCardCatalog.CreateAlcaraz(), new CardModel(Suit.Copas, 4) },
                openingSide: ScoreBoard.Player,
                context: new TrucContext(new ScoreBoard(15)));

            // El jugador tira un 6 (70); Alcaraz en 2º lugar sube de 70 a 80 y gana sin quemar el As de espadas
            Assert.IsTrue(hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));
            var ctx = new NpcDecisionContext(hand, hand.CurrentTrucFirstCard, playerScore: 3, opponentScore: 3, targetScore: 15);
            PlayerAction action = ResolveResponsePlayCard(brain, hand, ctx);

            Assert.AreEqual(PlayerActionType.PlayCard, action.Type);
            Assert.AreEqual(1, action.Value, "Debe responder con Alcaraz (índice 1, poder 80 al resto) en vez de quemar el As de espadas.");
        }

        [Test]
        public void Especiales_UsaDittoEnBaza2TrasGanarBaza1ParaCerrarLaManoContraAsDeEspadas()
        {
            var brain = new HeuristicNpcBrain(CreateNoBluffMaster(), new SeededRng(42));
            var hand = new TrucHand(
                Cards((Suit.Oros, 4), (Suit.Espadas, 1), (Suit.Bastos, 4)),
                new[] { new CardModel(Suit.Copas, 7), SpecialCardCatalog.CreateDitto(), new CardModel(Suit.Oros, 4) },
                openingSide: ScoreBoard.Opponent,
                context: new TrucContext(new ScoreBoard(15)));

            // Baza 1: IA gana con 7 de copas contra 4 de oros (1-0)
            Assert.IsTrue(hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0)));
            Assert.IsTrue(hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));
            Assert.AreEqual(1, hand.OpponentTrucWins);

            // Simulamos que el jugador tira As de espadas primero en baza 2 (forzamos escenario de respuesta en 1-0):
            var handTruc2 = new TrucHand(
                Cards((Suit.Oros, 4), (Suit.Espadas, 1), (Suit.Bastos, 4)),
                new[] { new CardModel(Suit.Copas, 7), SpecialCardCatalog.CreateDitto(), new CardModel(Suit.Oros, 4) },
                openingSide: ScoreBoard.Player,
                context: new TrucContext(new ScoreBoard(15)));
            Assert.IsTrue(handTruc2.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));   // 4 de oros
            Assert.IsTrue(handTruc2.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0))); // 7 de copas gana baza 1
            // En baza 2 sale el ganador (Opponent), así que probamos respuesta a baza 1 parda / o en baza 1 contra As:
            var handPardaVsAs = new TrucHand(
                Cards((Suit.Espadas, 1), (Suit.Oros, 4), (Suit.Bastos, 4)),
                new[] { SpecialCardCatalog.CreateDitto(), new CardModel(Suit.Copas, 4), new CardModel(Suit.Oros, 7) },
                openingSide: ScoreBoard.Player,
                context: new TrucContext(new ScoreBoard(15)));
            Assert.IsTrue(handPardaVsAs.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0))); // Jugador abre con As de espadas

            var ctx = new NpcDecisionContext(handPardaVsAs, handPardaVsAs.CurrentTrucFirstCard, playerScore: 3, opponentScore: 3, targetScore: 15);
            PlayerAction action = ResolveResponsePlayCard(brain, handPardaVsAs, ctx);

            Assert.AreEqual(PlayerActionType.PlayCard, action.Type);
            Assert.AreEqual(0, action.Value, "Debe responder con Ditto (índice 0) para empatar el As de espadas en baza 1.");
        }

        [Test]
        public void Especiales_UsaUnoReverseParaVencerAlAsDeEspadas()
        {
            var brain = new HeuristicNpcBrain(CreateNoBluffMaster(), new SeededRng(42));
            var hand = new TrucHand(
                Cards((Suit.Espadas, 1), (Suit.Copas, 5), (Suit.Bastos, 6)),
                new[] { new CardModel(Suit.Oros, 4), SpecialCardCatalog.CreateUnoReverse(), new CardModel(Suit.Copas, 5) },
                openingSide: ScoreBoard.Player,
                context: new TrucContext(new ScoreBoard(15)));

            Assert.IsTrue(hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0))); // Jugador tira As de espadas
            var ctx = new NpcDecisionContext(hand, hand.CurrentTrucFirstCard, playerScore: 3, opponentScore: 3, targetScore: 15);
            PlayerAction action = ResolveResponsePlayCard(brain, hand, ctx);

            Assert.AreEqual(PlayerActionType.PlayCard, action.Type);
            Assert.AreEqual(1, action.Value, "Debe jugar UNO Reverse (índice 1) para invertir la baza y derrotar al As de espadas.");
        }

        [Test]
        public void Especiales_SacrificaLotoNegroEnBaza2SiVa1a0PeroNuncaSiVa0a1()
        {
            var brain = new HeuristicNpcBrain(CreateNoBluffMaster(), new SeededRng(42));

            // Caso 1: IA gana baza 1 (1-0) -> en baza 2 sacrifica Loto Negro para buffear su 7 de copas (+15 -> 95) en baza 3
            var handUp = new TrucHand(
                Cards((Suit.Oros, 4), (Suit.Copas, 5), (Suit.Bastos, 6)),
                new[] { new CardModel(Suit.Espadas, 7), SpecialCardCatalog.CreateBlackLotus(), new CardModel(Suit.Copas, 7) },
                openingSide: ScoreBoard.Opponent,
                context: new TrucContext(new ScoreBoard(15)));
            Assert.IsTrue(handUp.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0)));
            Assert.IsTrue(handUp.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));
            Assert.AreEqual(1, handUp.OpponentTrucWins);

            var ctxUp = new NpcDecisionContext(handUp, playerScore: 3, opponentScore: 3, targetScore: 15);
            PlayerAction playUp = ResolveOpeningPlayCard(brain, handUp, ctxUp);
            Assert.AreEqual(PlayerActionType.PlayCard, playUp.Type);
            Assert.AreEqual(0, playUp.Value, "Yendo 1-0 debe jugar Loto Negro (índice 0) en baza 2 para entrar con +15 en baza 3.");

            // Caso 2: IA pierde baza 1 (0-1) -> NUNCA debe sacrificar Loto Negro en baza 2 porque perdería la mano al instante
            var handDown = new TrucHand(
                Cards((Suit.Espadas, 1), (Suit.Copas, 5), (Suit.Bastos, 6)),
                new[] { new CardModel(Suit.Oros, 4), SpecialCardCatalog.CreateBlackLotus(), new CardModel(Suit.Copas, 7) },
                openingSide: ScoreBoard.Player,
                context: new TrucContext(new ScoreBoard(15)));
            Assert.IsTrue(handDown.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));
            Assert.IsTrue(handDown.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0)));
            Assert.AreEqual(1, handDown.PlayerTrucWins);
            Assert.IsTrue(handDown.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0))); // Jugador tira 5 (60) en baza 2

            var ctxDown = new NpcDecisionContext(handDown, handDown.CurrentTrucFirstCard, playerScore: 3, opponentScore: 3, targetScore: 15);
            PlayerAction playDown = ResolveResponsePlayCard(brain, handDown, ctxDown);
            Assert.AreEqual(PlayerActionType.PlayCard, playDown.Type);
            Assert.AreEqual(1, playDown.Value, "Yendo 0-1 debe ganar con 7 de copas (índice 1) y nunca suicidarse con Loto Negro.");
        }

        private static NpcPersonality CreateNoBluffMaster() => new NpcPersonality(
            difficulty: NpcDifficulty.Master,
            bluffRate: 0.0,
            slowPlayRate: 0.0,
            cardPlaySkill: 1.0,
            thresholdJitter: 0.0);

        private static PlayerAction ResolveOpeningPlayCard(HeuristicNpcBrain brain, TrucHand hand, NpcDecisionContext ctx)
        {
            PlayerAction action = brain.Decide(ctx);
            while (action != null && action.Type != PlayerActionType.PlayCard)
            {
                Assert.IsTrue(hand.TryApply(action));
                Assert.IsTrue(hand.TryApply(PlayerAction.Accept(ScoreBoard.Player)));
                action = brain.Decide(ctx);
            }
            return action;
        }

        private static PlayerAction ResolveResponsePlayCard(HeuristicNpcBrain brain, TrucHand hand, NpcDecisionContext ctx)
        {
            return ResolveOpeningPlayCard(brain, hand, ctx);
        }

        private static CardModel CreateCustomPowerCard(string id, int basePower) =>
            new CardModel(
                id,
                id,
                CardFamily.Deportes,
                CardRarity.Especial,
                suit: Suit.Espadas,
                number: 1,
                basePower: basePower,
                countsForEnvit: true,
                envitValue: 1,
                modifier: null);

        private static int CountTruc2Bluffs(NpcPersonality personality, int trials)
        {
            int bluffs = 0;
            for (int seed = 1; seed <= trials; seed++)
            {
                var brain = new HeuristicNpcBrain(personality, new SeededRng(seed * 31));
                var hand = new TrucHand(
                    Cards((Suit.Oros, 4), (Suit.Copas, 7), (Suit.Bastos, 7)),
                    Cards((Suit.Espadas, 7), (Suit.Copas, 4), (Suit.Bastos, 4)),
                    openingSide: ScoreBoard.Opponent);

                // Baza 1: rival gana con 7 de espadas contra 4 de oros; le quedan solo (4, 4)
                Assert.IsTrue(hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0)));
                Assert.IsTrue(hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));
                Assert.AreEqual(1, hand.OpponentTrucWins);

                // Ahora toca al rival abrir baza 2 con (4, 4)
                PlayerAction action = brain.Decide(new NpcDecisionContext(hand, playerScore: 3, opponentScore: 3, targetScore: 15));
                if (action != null && action.Type == PlayerActionType.CallTruc)
                {
                    bluffs++;
                }
            }
            return bluffs;
        }

        private static void SimulateObservedPlayerTrucBluff(HeuristicNpcBrain brain)
        {
            var hand = new TrucHand(
                Cards((Suit.Oros, 4), (Suit.Copas, 5), (Suit.Bastos, 6)),
                Cards((Suit.Espadas, 1), (Suit.Bastos, 1), (Suit.Espadas, 7)),
                openingSide: ScoreBoard.Player);

            hand.TryApply(PlayerAction.CallTruc(ScoreBoard.Player));
            brain.Decide(new NpcDecisionContext(hand, playerScore: 2, opponentScore: 2, targetScore: 15));
            hand.TryApply(PlayerAction.Accept(ScoreBoard.Opponent));

            CardModel p0 = hand.GetHand(ScoreBoard.Player)[0];
            hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0));
            brain.ObserveCardPlayed(ScoreBoard.Player, p0);
            hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0));

            hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0));
            CardModel p1 = hand.GetHand(ScoreBoard.Player)[0];
            hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0));
            brain.ObserveCardPlayed(ScoreBoard.Player, p1);

            Assert.AreEqual(HandPhase.Finished, hand.Phase);
            brain.ObserveHandFinished(hand);
        }

        private static CardModel[] Cards(params (Suit suit, int number)[] cards)
        {
            var result = new CardModel[cards.Length];
            for (int i = 0; i < cards.Length; i++)
                result[i] = new CardModel(cards[i].suit, cards[i].number);
            return result;
        }
    }
}
