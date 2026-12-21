using System;
using NUnit.Framework;
using Balatruc.Core.Cards;
using Balatruc.Core.Cards.Special;
using Balatruc.Core.Truc;

namespace Balatruc.Tests
{
    [TestFixture]
    public sealed class SpecialCardsTests
    {
        [Test]
        public void Catalogo_ContieneTodasLasCartasEspecialesPropuestas()
        {
            Assert.IsTrue(SpecialCardCatalog.TryGet(CoinFlipModifier.CardId, out var coinFlip));
            Assert.AreEqual(CardFamily.JuegosAzar, coinFlip.Family);
            Assert.AreEqual(CardRarity.Especial, coinFlip.Rarity);
            Assert.IsFalse(coinFlip.HasSuit);
            Assert.IsFalse(coinFlip.CountsForEnvit);

            Assert.IsTrue(SpecialCardCatalog.TryGet(MessiComebackModifier.CardId, out var messi));
            Assert.AreEqual(CardFamily.Deportes, messi.Family);
            Assert.AreEqual(CardRarity.Rara, messi.Rarity);
            Assert.AreEqual(Suit.Deportes, messi.Suit);
            Assert.IsTrue(messi.CountsForEnvit);
            Assert.AreEqual(4, messi.EnvitValue);

            Assert.IsTrue(SpecialCardCatalog.TryGet(CreeperExplosionModifier.CardId, out var creeper));
            Assert.AreEqual(CardFamily.Criaturas, creeper.Family);

            Assert.IsTrue(SpecialCardCatalog.TryGet(UnoReverseModifier.CardId, out var uno));
            Assert.AreEqual(CardFamily.JuegosMesa, uno.Family);

            Assert.IsTrue(SpecialCardCatalog.TryGet(DittoTransformModifier.CardId, out var ditto));
            Assert.AreEqual(CardFamily.Criaturas, ditto.Family);

            Assert.IsTrue(SpecialCardCatalog.TryGet(BlueShellModifier.CardId, out var blueShell));
            Assert.AreEqual(CardFamily.Videojuegos, blueShell.Family);

            Assert.IsTrue(SpecialCardCatalog.TryGet(SonicRingModifier.CardId, out var sonic));
            Assert.AreEqual(CardFamily.Videojuegos, sonic.Family);

            Assert.IsTrue(SpecialCardCatalog.TryGet(LuffyGearFifthModifier.CardId, out var luffy));
            Assert.AreEqual(CardFamily.Anime, luffy.Family);
            Assert.AreEqual(Suit.Anime, luffy.Suit);

            // Nuevas cartas
            Assert.IsTrue(SpecialCardCatalog.TryGet(JordanClutchModifier.CardId, out var jordan));
            Assert.AreEqual(CardFamily.Deportes, jordan.Family);
            Assert.AreEqual(Suit.Deportes, jordan.Suit);

            Assert.IsTrue(SpecialCardCatalog.TryGet(AlcarazReturnModifier.CardId, out var alcaraz));
            Assert.AreEqual(CardFamily.Deportes, alcaraz.Family);

            Assert.IsTrue(SpecialCardCatalog.TryGet(KitsuneDisguiseModifier.CardId, out var kitsune));
            Assert.AreEqual(CardFamily.Criaturas, kitsune.Family);

            Assert.IsTrue(SpecialCardCatalog.TryGet(LadronCatanModifier.CardId, out var ladron));
            Assert.AreEqual(CardFamily.JuegosMesa, ladron.Family);

            Assert.IsTrue(SpecialCardCatalog.TryGet(UnoPlusFourModifier.CardId, out var uno4));
            Assert.AreEqual(CardFamily.JuegosMesa, uno4.Family);

            Assert.IsTrue(SpecialCardCatalog.TryGet(BlackLotusModifier.CardId, out var lotus));
            Assert.AreEqual(CardFamily.Anime, lotus.Family);

            Assert.IsTrue(SpecialCardCatalog.TryGet(LeeroyJenkinsModifier.CardId, out var leeroy));
            Assert.AreEqual(CardFamily.Anime, leeroy.Family);

            Assert.IsTrue(SpecialCardCatalog.TryGet(MuhammadAliModifier.CardId, out var ali));
            Assert.AreEqual(CardFamily.Deportes, ali.Family);
        }

        [Test]
        public void Envit_IgnoraCartasEspecialesSinEnvitYCalculaCorrectamenteConEspecialesConPalo()
        {
            var coinFlip = SpecialCardCatalog.CreateCoinFlip();
            var cuatroOros = new CardModel(Suit.Oros, 4);
            var cincoOros = new CardModel(Suit.Oros, 5);

            // Una especial sin envit + dos de oros (4 y 5): 20 + 5 + 4 = 29
            int envit = EnvitCalculator.Calculate(new[] { coinFlip, cuatroOros, cincoOros });
            Assert.AreEqual(29, envit);

            // Messi (Deportes 4) NO hace pareja con un 7 de Copas clásico -> solo la carta más alta (7)
            var messi = SpecialCardCatalog.CreateMessi();
            var sieteCopas = new CardModel(Suit.Copas, 7);
            var tresEspadas = new CardModel(Suit.Espadas, 3);
            Assert.AreEqual(7, EnvitCalculator.Calculate(new[] { messi, sieteCopas, tresEspadas }));

            // Los 4 palos especiales cuentan como 4 palos extra independientes para el Envit:
            // Deportes: Messi (4) + Jordan (7) = 20 + 7 + 4 = 31
            Assert.AreEqual(31, EnvitCalculator.Calculate(new[] { messi, SpecialCardCatalog.CreateJordan(), tresEspadas }));
            // Anime: Luffy (4) + Violet (6) = 20 + 6 + 4 = 30
            Assert.AreEqual(30, EnvitCalculator.Calculate(new[] { SpecialCardCatalog.CreateLuffy(), SpecialCardCatalog.CreateViolet(), tresEspadas }));
            // Criaturas: Dementor (6) + Fénix (7) = 20 + 7 + 6 = 33
            Assert.AreEqual(33, EnvitCalculator.Calculate(new[] { SpecialCardCatalog.CreateDementor(), SpecialCardCatalog.CreateFenix(), tresEspadas }));
            // Juegos de Mesa: Doble dominó (6) + Reina ajedrez (7) = 20 + 7 + 6 = 33
            Assert.AreEqual(33, EnvitCalculator.Calculate(new[] { SpecialCardCatalog.CreateDobleDomino(), SpecialCardCatalog.CreateReinaAjedrez(), tresEspadas }));
            // Dos palos especiales distintos NO forman pareja entre sí
            Assert.AreEqual(6, EnvitCalculator.Calculate(new[] { messi, SpecialCardCatalog.CreateDobleDomino(), SpecialCardCatalog.CreateLuffy() }));
        }

        [Test]
        public void Messi_GanaAutomaticamenteSiVaPerdiendoElDuelo()
        {
            var score = new ScoreBoard(15);
            score.Add(ScoreBoard.Opponent, 2); // Jugador: 0, Rival: 2 -> Jugador va perdiendo
            var context = new TrucContext(score);

            var messi = SpecialCardCatalog.CreateMessi();
            var asEspadas = new CardModel(Suit.Espadas, 1); // La carta más fuerte del juego (100)

            var result = TrucResolver.Resolve(messi, ScoreBoard.Player, asEspadas, ScoreBoard.Opponent, context);

            Assert.IsFalse(result.IsTie);
            Assert.AreEqual(ScoreBoard.Player, result.Winner);
            Assert.IsTrue(result.SpecialMessage.Contains("remontada"));
        }

        [Test]
        public void Messi_NoGanaAutomaticamenteSiVaGanandoOEmpatado()
        {
            var score = new ScoreBoard(15);
            score.Add(ScoreBoard.Player, 2); // Jugador va ganando
            var context = new TrucContext(score);

            var messi = SpecialCardCatalog.CreateMessi(); // Fuerza base equivalente a un 4 (50)
            var sieteEspadas = new CardModel(Suit.Espadas, 7); // Poder 98

            var result = TrucResolver.Resolve(messi, ScoreBoard.Player, sieteEspadas, ScoreBoard.Opponent, context);

            Assert.IsFalse(result.IsTie);
            Assert.AreEqual(ScoreBoard.Opponent, result.Winner);
        }

        [Test]
        public void Creeper_AplicaPenalizacionDeFuerzaALaSiguienteCartaRival()
        {
            var context = new TrucContext();
            var creeper = SpecialCardCatalog.CreateCreeper();
            var asBastos = new CardModel(Suit.Bastos, 1);

            // Baza 1: Creeper pierde
            var res1 = TrucResolver.Resolve(creeper, ScoreBoard.Player, asBastos, ScoreBoard.Opponent, context);
            Assert.AreEqual(ScoreBoard.Opponent, res1.Winner);
            Assert.AreEqual(15, context.GetPendingPowerPenalty(ScoreBoard.Opponent));

            // Baza 2: Rival juega 7 de Oros (poder base 100, con penalización -15 pasa a 85)
            // Jugador juega 3 de Oros (poder base 90). 90 > 85 -> ¡Jugador gana la baza!
            var tresOros = new CardModel(Suit.Oros, 3);
            var sieteOros = new CardModel(Suit.Oros, 7);
            var res2 = TrucResolver.Resolve(tresOros, ScoreBoard.Player, sieteOros, ScoreBoard.Opponent, context);

            Assert.AreEqual(ScoreBoard.Player, res2.Winner);
            Assert.AreEqual(0, context.GetPendingPowerPenalty(ScoreBoard.Opponent)); // Consumida
        }

        [Test]
        public void UnoReverse_InvierteLaComparacionDeFuerzaHaciendoGanarALaCartaMenor()
        {
            var context = new TrucContext();
            var unoReverse = SpecialCardCatalog.CreateUnoReverse();
            var asEspadas = new CardModel(Suit.Espadas, 1); // Poder 100

            // Al jugar UNO Reverse contra As de Espadas, la carta más baja gana (UNO Reverse tiene poder 0 vs 100)
            var result = TrucResolver.Resolve(unoReverse, ScoreBoard.Player, asEspadas, ScoreBoard.Opponent, context);

            Assert.AreEqual(ScoreBoard.Player, result.Winner);
            Assert.IsTrue(result.SpecialMessage.Contains("UNO Reverse"));
        }

        [Test]
        public void Ditto_CopiaLaFuerzaBaseDeLaCartaRivalYProduceParda()
        {
            var context = new TrucContext();
            var ditto = SpecialCardCatalog.CreateDitto();
            var sieteEspadas = new CardModel(Suit.Espadas, 7); // Poder 110

            var result = TrucResolver.Resolve(ditto, ScoreBoard.Player, sieteEspadas, ScoreBoard.Opponent, context);

            Assert.IsTrue(result.IsTie);
            Assert.AreEqual(-1, result.Winner);
            Assert.IsTrue(result.SpecialMessage.Contains("110"));
        }

        [Test]
        public void CaparazonAzul_RestaDosTantosAlRivalSiAventajaPorTresOMas()
        {
            var score = new ScoreBoard(15);
            score.Add(ScoreBoard.Opponent, 5);
            score.Add(ScoreBoard.Player, 1); // Diferencia: 4 (>= 3)
            var context = new TrucContext(score);

            var blueShell = SpecialCardCatalog.CreateBlueShell();
            var tresCopas = new CardModel(Suit.Copas, 3);

            var result = TrucResolver.Resolve(blueShell, ScoreBoard.Player, tresCopas, ScoreBoard.Opponent, context);

            Assert.AreEqual(ScoreBoard.Opponent, result.Winner); // Pierde la baza
            Assert.AreEqual(3, score.OpponentScore); // 5 - 2 = 3
        }

        [Test]
        public void CaparazonAzul_NoRestaTantosSiLaDiferenciaEsMenorA3()
        {
            var score = new ScoreBoard(15);
            score.Add(ScoreBoard.Opponent, 2);
            score.Add(ScoreBoard.Player, 1); // Diferencia: 1 (< 3)
            var context = new TrucContext(score);

            var blueShell = SpecialCardCatalog.CreateBlueShell();
            var tresCopas = new CardModel(Suit.Copas, 3);

            TrucResolver.Resolve(blueShell, ScoreBoard.Player, tresCopas, ScoreBoard.Opponent, context);

            Assert.AreEqual(2, score.OpponentScore); // No cambia
        }

        [Test]
        public void Moneda5050_CaraOtorgaVictoriaInstantanea()
        {
            var score = new ScoreBoard(15);
            // Mock de RNG que devuelve 0 (Cara)
            var deterministicRng = new DeterministicMockRng(0);
            var context = new TrucContext(score, deterministicRng);

            var coinFlip = SpecialCardCatalog.CreateCoinFlip();
            var biles = SpecialCardCatalog.CreateBiles(); // Carta especial con OnTrucResolved propio no debe borrar el resultado del 50/50

            var result = TrucResolver.Resolve(coinFlip, ScoreBoard.Player, biles, ScoreBoard.Opponent, context);

            Assert.IsFalse(result.InstantMatchOver, "El 50/50 no debe terminar la partida ni la expedición.");
            Assert.IsTrue(result.InstantHandOver, "El 50/50 debe terminar la mano al instante.");
            Assert.AreEqual(ScoreBoard.Player, result.HandWinner);
            Assert.IsFalse(score.IsFinished, "El marcador del duelo no debe cerrarse por ganar una mano desde 0-0.");
            StringAssert.Contains("Cara", result.SpecialMessage);

            // En una TrucHand completa (con Truc aceptado = 2 tantos), cierra la mano y otorga los puntos de la apuesta
            var ctxHand = new TrucContext(score, new DeterministicMockRng(0));
            var hand = new TrucHand(
                new[] { SpecialCardCatalog.CreateCoinFlip(), new CardModel(Suit.Oros, 4), new CardModel(Suit.Bastos, 5) },
                new[] { SpecialCardCatalog.CreateBiles(), new CardModel(Suit.Copas, 6), new CardModel(Suit.Espadas, 7) },
                openingSide: ScoreBoard.Player,
                context: ctxHand);
            Assert.IsTrue(hand.TryApply(PlayerAction.CallTruc(ScoreBoard.Player)));
            Assert.IsTrue(hand.TryApply(PlayerAction.Accept(ScoreBoard.Opponent)));
            Assert.IsTrue(hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));
            Assert.IsTrue(hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0)));

            Assert.AreEqual(HandPhase.Finished, hand.Phase);
            Assert.AreEqual(ScoreBoard.Player, hand.Winner);
            Assert.AreEqual(2, hand.PointsAwarded);
            score.ApplyHand(hand);
            Assert.AreEqual(2, score.PlayerScore);
            Assert.IsFalse(score.IsFinished);
        }

        [Test]
        public void Moneda5050_CruzOtorgaDerrotaInstantanea()
        {
            var score = new ScoreBoard(15);
            // Mock de RNG que devuelve 1 (Cruz)
            var deterministicRng = new DeterministicMockRng(1);
            var context = new TrucContext(score, deterministicRng);

            var coinFlip = SpecialCardCatalog.CreateCoinFlip();
            var cuatroOros = new CardModel(Suit.Oros, 4);

            var result = TrucResolver.Resolve(coinFlip, ScoreBoard.Player, cuatroOros, ScoreBoard.Opponent, context);

            Assert.IsFalse(result.InstantMatchOver, "Cruz no debe terminar la partida ni la expedición.");
            Assert.IsTrue(result.InstantHandOver, "Cruz debe perder la mano al instante.");
            Assert.AreEqual(ScoreBoard.Opponent, result.HandWinner);
            Assert.IsFalse(score.IsFinished);
            StringAssert.Contains("Cruz", result.SpecialMessage);

            // En TrucHand, la mano acaba en derrota (1 punto para el rival), pero el duelo continúa
            var hand = new TrucHand(
                new[] { SpecialCardCatalog.CreateCoinFlip(), new CardModel(Suit.Oros, 4), new CardModel(Suit.Bastos, 5) },
                new[] { new CardModel(Suit.Copas, 4), new CardModel(Suit.Copas, 6), new CardModel(Suit.Espadas, 7) },
                openingSide: ScoreBoard.Player,
                context: new TrucContext(score, new DeterministicMockRng(1)));
            Assert.IsTrue(hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));
            Assert.IsTrue(hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0)));

            Assert.AreEqual(HandPhase.Finished, hand.Phase);
            Assert.AreEqual(ScoreBoard.Opponent, hand.Winner);
            score.ApplyHand(hand);
            Assert.AreEqual(1, score.OpponentScore);
            Assert.IsFalse(score.IsFinished);
        }

        [Test]
        public void LuffyGearFifth_ReutilizaLaFuerzaDeUnaCartaNormalJugadaEnLaMismaMano()
        {
            var context = new TrucContext();

            // En la baza 1, el jugador jugó As de Espadas (fuerza 100)
            var asEspadas = new CardModel(Suit.Espadas, 1);
            var sieteOros = new CardModel(Suit.Oros, 7);
            TrucResolver.Resolve(asEspadas, ScoreBoard.Player, sieteOros, ScoreBoard.Opponent, context);

            // En la baza 2, el jugador juega Luffy Gear Fifth contra un 3 (fuerza 90)
            // Luffy reutiliza la fuerza del As de Espadas (100) y supera al 3 (90)
            var luffy = SpecialCardCatalog.CreateLuffy();
            var tresCopas = new CardModel(Suit.Copas, 3);
            var result = TrucResolver.Resolve(luffy, ScoreBoard.Player, tresCopas, ScoreBoard.Opponent, context);

            Assert.AreEqual(ScoreBoard.Player, result.Winner);
            Assert.IsTrue(result.SpecialMessage.Contains("Gear Fifth"));
        }

        [Test]
        public void SonicRing_PermiteReiniciarDueloUnaVezAlPerder()
        {
            var score = new ScoreBoard(15);
            score.Add(ScoreBoard.Opponent, 15); // Rival alcanza los 15 tantos
            Assert.IsTrue(score.IsFinished);
            Assert.AreEqual(ScoreBoard.Opponent, score.Winner);

            var sonicCard = SpecialCardCatalog.CreateSonicRing();
            var sonicModifier = (SonicRingModifier)sonicCard.Modifier;

            Assert.IsTrue(sonicModifier.IsAvailable);
            bool rescued = sonicModifier.TryRescue(score);

            Assert.IsTrue(rescued);
            Assert.IsFalse(sonicModifier.IsAvailable); // Ya se consumió
            Assert.AreEqual(0, score.PlayerScore);
            Assert.AreEqual(0, score.OpponentScore);
            Assert.IsFalse(score.IsFinished);

            // Segundo intento no rescata
            score.Add(ScoreBoard.Opponent, 15);
            bool rescuedAgain = sonicModifier.TryRescue(score);
            Assert.IsFalse(rescuedAgain);
        }

        [Test]
        public void Jordan_GanaBonoEnTerceraBaza()
        {
            var context = new TrucContext { CurrentTrucIndex = 2 }; // Tercera baza
            var jordan = SpecialCardCatalog.CreateJordan(); // Poder base 80 (7 Bastos) -> con bono +20 (+2 niveles) pasa a 100 (nivel 7 de Oros)
            var tresEspadas = new CardModel(Suit.Espadas, 3); // Poder 90

            var result = TrucResolver.Resolve(jordan, ScoreBoard.Player, tresEspadas, ScoreBoard.Opponent, context);

            Assert.AreEqual(ScoreBoard.Player, result.Winner);
            Assert.IsTrue(result.SpecialMessage.Contains("Jordan"));
        }

        [Test]
        public void Alcaraz_GanaBonoAlJugarAlResto()
        {
            var context = new TrucContext();
            var alcaraz = SpecialCardCatalog.CreateAlcaraz(); // Poder base 70
            var seisOros = new CardModel(Suit.Oros, 6); // Poder base 70

            // Rival juega primero seis de oros, Alcaraz responde de segundo: +10 bono (70 -> 80)
            var result = TrucResolver.Resolve(seisOros, ScoreBoard.Opponent, alcaraz, ScoreBoard.Player, context);

            Assert.AreEqual(ScoreBoard.Player, result.Winner);
            Assert.IsTrue(result.SpecialMessage.Contains("Alcaraz"));
        }

        [Test]
        public void UnoPlusFour_AplicaPenalizacionDeFuerzaAlRival()
        {
            var context = new TrucContext();
            var uno4 = SpecialCardCatalog.CreateUnoPlusFour();
            var tresOros = new CardModel(Suit.Oros, 3);

            var res1 = TrucResolver.Resolve(uno4, ScoreBoard.Player, tresOros, ScoreBoard.Opponent, context);

            Assert.AreEqual(ScoreBoard.Opponent, res1.Winner);
            Assert.AreEqual(20, context.GetPendingPowerPenalty(ScoreBoard.Opponent));
        }

        [Test]
        public void BlackLotus_OtorgaBonoAlRestoDeLaMano()
        {
            var context = new TrucContext();
            var lotus = SpecialCardCatalog.CreateBlackLotus();
            var tresOros = new CardModel(Suit.Oros, 3);

            // Baza 1: Loto se sacrifica
            var res1 = TrucResolver.Resolve(lotus, ScoreBoard.Player, tresOros, ScoreBoard.Opponent, context);
            Assert.AreEqual(ScoreBoard.Opponent, res1.Winner);
            Assert.AreEqual(15, context.GetPendingPowerBonus(ScoreBoard.Player));

            // Baza 2: Jugador juega 6 de Oros (poder 70 + 15 bono = 85) contra 7 de Copas (poder 80) -> ¡Gana!
            var seisOros = new CardModel(Suit.Oros, 6);
            var sieteCopas = new CardModel(Suit.Copas, 7);
            var res2 = TrucResolver.Resolve(seisOros, ScoreBoard.Player, sieteCopas, ScoreBoard.Opponent, context);

            Assert.AreEqual(ScoreBoard.Player, res2.Winner);
        }

        [Test]
        public void LeeroyJenkins_GanaBonoEnPrimeraBaza()
        {
            var context = new TrucContext { CurrentTrucIndex = 0 }; // Primera baza
            var leeroy = SpecialCardCatalog.CreateLeeroy(); // 80 + 15 = 95
            var tresOros = new CardModel(Suit.Oros, 3); // Poder 90

            var result = TrucResolver.Resolve(leeroy, ScoreBoard.Player, tresOros, ScoreBoard.Opponent, context);

            Assert.AreEqual(ScoreBoard.Player, result.Winner);
            Assert.IsTrue(result.SpecialMessage.Contains("LEEEEROY"));
        }

        [Test]
        public void MuhammadAli_GanaFuerzaTrasPerderBaza()
        {
            var context = new TrucContext { LastTrucWinner = ScoreBoard.Opponent }; // Perdió la baza previa
            var aliCard = SpecialCardCatalog.CreateMuhammadAli();
            var cuatroOros = new CardModel(Suit.Oros, 4); // Poder 50
            var cincoCopas = new CardModel(Suit.Copas, 5); // Poder 60

            // Cuatro de Oros con Ali como Rey / pasivo: 50 + 10 = 60 -> Parda contra cincoCopas
            var res = TrucResolver.Resolve(cuatroOros, ScoreBoard.Player, cincoCopas, ScoreBoard.Opponent, context);
            // El modificador de Ali se puede invocar en ModifyPower
            int powerWithAli = aliCard.Modifier.ModifyPower(cuatroOros, cincoCopas, ScoreBoard.Player, context, 50);
            Assert.AreEqual(60, powerWithAli);
        }

        [Test]
        public void AlonsoPitstop_SacrificaPrimeraBaza_YOtorgaBonoEnSegunda()
        {
            var context = new TrucContext { CurrentTrucIndex = 0 };
            var alonso = SpecialCardCatalog.CreateAlonso();
            var cuatroOros = new CardModel(Suit.Oros, 4);

            var res1 = TrucResolver.Resolve(alonso, ScoreBoard.Player, cuatroOros, ScoreBoard.Opponent, context);
            Assert.AreEqual(ScoreBoard.Opponent, res1.Winner);
            Assert.AreEqual(10, context.GetPendingPowerBonus(ScoreBoard.Player));

            context.CurrentTrucIndex = 1;
            var cincoOros = new CardModel(Suit.Oros, 5); // Base 60 + 10 = 70
            var seisCopas = new CardModel(Suit.Copas, 6); // Base 70
            var res2 = TrucResolver.Resolve(cincoOros, ScoreBoard.Player, seisCopas, ScoreBoard.Opponent, context);
            Assert.IsTrue(res2.IsTie); // 70 vs 70 parda
        }

        [Test]
        public void NadalComeback_GanaBonoYLimpiaPenalizacionTrasPerderBaza()
        {
            var context = new TrucContext { LastTrucWinner = ScoreBoard.Opponent };
            context.SetPendingPowerPenalty(ScoreBoard.Player, 15);

            var nadal = SpecialCardCatalog.CreateNadal();
            int power = nadal.Modifier.ModifyPower(nadal, null, ScoreBoard.Player, context, 110);
            Assert.AreEqual(120, power); // 110 + 10
            Assert.AreEqual(0, context.GetPendingPowerPenalty(ScoreBoard.Player)); // Penalización limpiada
        }

        [Test]
        public void BilesRoutine_AlcanzaPoderPerfecto101()
        {
            var context = new TrucContext();
            var biles = SpecialCardCatalog.CreateBiles();
            var asEspadas = new CardModel(Suit.Espadas, 1); // Base 100

            var res = TrucResolver.Resolve(biles, ScoreBoard.Player, asEspadas, ScoreBoard.Opponent, context);
            Assert.AreEqual(ScoreBoard.Player, res.Winner);
            Assert.IsTrue(res.SpecialMessage.Contains("10/10"));
        }

        [Test]
        public void MagnusCarlsen_ReyPasivo_BonificaContraCartasBravas()
        {
            var carlsen = SpecialCardCatalog.CreateCarlsen();
            var cartaJugador = new CardModel(Suit.Copas, 5); // Poder 60
            var tresOros = new CardModel(Suit.Oros, 3); // Poder 90 >= 80 (carta brava)

            int power = carlsen.Modifier.ModifyPower(cartaJugador, tresOros, ScoreBoard.Player, null, 60);
            Assert.AreEqual(65, power); // 60 + 5
        }

        [Test]
        public void VioletLetter_PreparaBonoParaSiguienteBaza()
        {
            var context = new TrucContext();
            var violet = SpecialCardCatalog.CreateViolet();
            var cuatroOros = new CardModel(Suit.Oros, 4);

            TrucResolver.Resolve(violet, ScoreBoard.Player, cuatroOros, ScoreBoard.Opponent, context);
            Assert.AreEqual(10, context.GetPendingPowerBonus(ScoreBoard.Player));
        }

        [Test]
        public void SubaruNatsuki_RegresoPorMuerte_ResucitaA14A14()
        {
            var score = new ScoreBoard(15);
            score.Add(ScoreBoard.Opponent, 15);
            Assert.IsTrue(score.IsFinished);

            var subaru = SpecialCardCatalog.CreateSubaru();
            var mod = (SubaruNatsukiModifier)subaru.Modifier;

            Assert.IsTrue(mod.TryReturnByDeath(score));
            Assert.IsFalse(score.IsFinished);
            Assert.AreEqual(14, score.PlayerScore);
            Assert.AreEqual(14, score.OpponentScore);
            Assert.IsFalse(mod.IsAvailable); // Uso único

            // Si el rival vuelve a llegar a 15, Subaru ya no puede volver a activarse
            score.Add(ScoreBoard.Opponent, 1);
            Assert.IsTrue(score.IsFinished);
            Assert.IsFalse(mod.TryReturnByDeath(score));
        }

        [Test]
        public void ArceusMultitype_ExisteEnCatalogoConModificador()
        {
            Assert.IsTrue(SpecialCardCatalog.TryGet(ArceusMultitypeModifier.CardId, out var arceus));
            Assert.IsNotNull(arceus.Modifier);
            Assert.AreEqual(CardFamily.Criaturas, arceus.Family);
        }

        [Test]
        public void DullahanMark_AplicaPenalizacionSiRivalGana()
        {
            var context = new TrucContext();
            var dullahan = SpecialCardCatalog.CreateDullahan(); // Poder 90
            var asEspadas = new CardModel(Suit.Espadas, 1); // As de Espadas poder 140 -> Gana rival

            var res = TrucResolver.Resolve(dullahan, ScoreBoard.Player, asEspadas, ScoreBoard.Opponent, context);
            Assert.AreEqual(ScoreBoard.Opponent, res.Winner);
            Assert.AreEqual(25, context.GetPendingPowerPenalty(ScoreBoard.Opponent));
        }

        [Test]
        public void QuetzalcoatlRenewal_Baza3_BonificaPoderYEnvit()
        {
            var context = new TrucContext { CurrentTrucIndex = 2 };
            var quetzal = SpecialCardCatalog.CreateQuetzalcoatl();

            int power = quetzal.Modifier.ModifyPower(quetzal, null, ScoreBoard.Player, context, 100);
            int envit = quetzal.Modifier.ModifyEnvitPoints(quetzal, ScoreBoard.Player, context, 1);
            Assert.AreEqual(120, power); // 100 + 20
            Assert.AreEqual(4, envit); // 1 + 3
        }

        [Test]
        public void SirenHead_ReyPasivo_BonificaCriaturas()
        {
            var siren = SpecialCardCatalog.CreateSirenHead();
            var criatura = new CardModel("MONSTER", "Monstruo", CardFamily.Criaturas, CardRarity.Comun, Suit.Bastos, 5, 60, true, 5, null);

            int power = siren.Modifier.ModifyPower(criatura, null, ScoreBoard.Player, null, 60);
            Assert.AreEqual(68, power); // 60 + 8
        }

        [Test]
        public void UnoPlusTwo_AplicaPenalizacion10AlRival()
        {
            var context = new TrucContext();
            var uno2 = SpecialCardCatalog.CreateUnoPlusTwo();
            var cuatroOros = new CardModel(Suit.Oros, 4);

            var res = TrucResolver.Resolve(uno2, ScoreBoard.Player, cuatroOros, ScoreBoard.Opponent, context);
            Assert.AreEqual(10, context.GetPendingPowerPenalty(ScoreBoard.Opponent));
        }

        [Test]
        public void QuesitoTrivial_BonificaEnvitPorFamiliasDistintas()
        {
            var context = new TrucContext();
            context.RecordCardPlayed(ScoreBoard.Player, new CardModel(Suit.Oros, 4)); // Clasica
            context.RecordCardPlayed(ScoreBoard.Player, SpecialCardCatalog.CreateMessi()); // Deportes
            context.RecordCardPlayed(ScoreBoard.Player, SpecialCardCatalog.CreateUnoPlusTwo()); // JuegosMesa

            var quesito = SpecialCardCatalog.CreateQuesito();
            int envit = quesito.Modifier.ModifyEnvitPoints(quesito, ScoreBoard.Player, context, 0);
            Assert.AreEqual(6, envit); // 3 familias * 2 = 6 puntos
        }

        // --- Lote 4: Tests para las 35 cartas restantes y completitud del catálogo (63 cartas) ---

        [Test]
        public void Catalogo_ContieneLas63CartasEspecialesYReyes()
        {
            Assert.AreEqual(63, SpecialCardCatalog.AllIds.Count);
            foreach (var id in SpecialCardCatalog.AllIds)
            {
                Assert.IsTrue(SpecialCardCatalog.TryGet(id, out var card), $"Falta crear carta para ID: {id}");
                Assert.IsNotNull(card);
                Assert.IsNotNull(card.Modifier, $"Modificador nulo en carta: {id}");
                Assert.AreEqual(id, card.Id);
            }
        }

        [Test]
        public void Jormungandr_BonificaPrimeraCartaSiCompartePaloDeManoAnterior()
        {
            var context = new TrucContext { CurrentTrucIndex = 0 };
            context.SetLastHandLastSuit(ScoreBoard.Player, Suit.Espadas);

            var jorm = SpecialCardCatalog.CreateJormungandr();
            var cincoEspadas = new CardModel(Suit.Espadas, 5);
            int power = jorm.Modifier.ModifyPower(cincoEspadas, null, ScoreBoard.Player, context, 60);
            // Jörmungandr también reconoce los 4 palos especiales
            var ctxSpecial = new TrucContext { CurrentTrucIndex = 0 };
            ctxSpecial.SetLastHandLastSuit(ScoreBoard.Player, Suit.Anime);
            var luffy = SpecialCardCatalog.CreateLuffy();
            Assert.AreEqual(60, jorm.Modifier.ModifyPower(luffy, null, ScoreBoard.Player, ctxSpecial, 50));
        }

        [Test]
        public void Glaucus_RobaBonoTemporalDeFuerzaRival()
        {
            var context = new TrucContext();
            context.SetPendingPowerBonus(ScoreBoard.Opponent, 15);

            var glaucus = SpecialCardCatalog.CreateGlaucus(); // Base 50 + 15 robado = 65
            var cincoCopas = new CardModel(Suit.Copas, 5); // Base 60 (sin bono porque fue robado)

            var res = TrucResolver.Resolve(cincoCopas, ScoreBoard.Opponent, glaucus, ScoreBoard.Player, context);
            Assert.AreEqual(ScoreBoard.Player, res.Winner);
            Assert.AreEqual(0, context.GetPendingPowerBonus(ScoreBoard.Opponent));
        }

        [Test]
        public void Mimic_ActivaConservacionDeManoYBonoAlPerder()
        {
            var context = new TrucContext();
            var mimic = SpecialCardCatalog.CreateMimic(); // Base 60
            var asEspadas = new CardModel(Suit.Espadas, 1); // Base 100

            var res = TrucResolver.Resolve(mimic, ScoreBoard.Player, asEspadas, ScoreBoard.Opponent, context);
            Assert.AreEqual(ScoreBoard.Opponent, res.Winner);
            Assert.IsTrue(context.ShouldPreserveHandOnLoss(ScoreBoard.Player));
            Assert.AreEqual(10, context.GetPendingPowerBonus(ScoreBoard.Player));
        }

        [Test]
        public void Dementor_DrenaEnvitRivalACambioDeFuerzaPropia()
        {
            var contextBaza1 = new TrucContext { CurrentTrucIndex = 0 };
            var contextBaza2 = new TrucContext { CurrentTrucIndex = 1 };
            var dementor = SpecialCardCatalog.CreateDementor();
            var mod = (DementorDrainModifier)dementor.Modifier;

            // Antes de jugarse en 1.ª baza está inactivo para el Envit, pero en baza 1 bajaría 1 nivel al jugarse
            Assert.IsFalse(mod.IsDrainActivated);
            Assert.AreEqual(27, mod.ModifyEnvitPoints(dementor, ScoreBoard.Opponent, contextBaza1, 27));
            Assert.AreEqual(60, mod.ModifyPower(dementor, null, ScoreBoard.Player, contextBaza1, 70));
            // En bazas posteriores (baza 2/3) no baja nivel
            Assert.AreEqual(70, mod.ModifyPower(dementor, null, ScoreBoard.Player, contextBaza2, 70));

            // Al activarse en 1.ª baza drena -2 al Envit rival y baja 1 nivel (-10)
            mod.ActivateBeforeEnvit(ScoreBoard.Player, contextBaza1);
            Assert.AreEqual(-2, contextBaza1.GetPendingEnvitDelta(ScoreBoard.Opponent));
            Assert.AreEqual(60, mod.ModifyPower(dementor, null, ScoreBoard.Player, contextBaza1, 70));
            Assert.AreEqual(25, mod.ModifyEnvitPoints(dementor, ScoreBoard.Opponent, contextBaza1, 27));
        }

        [Test]
        public void Dementor_EnTrucHand_SoloActuaEnPrimeraBazaYNadaEnBazasSiguientes()
        {
            // Caso 1: Jugado en la 1.ª baza -> baja Envit rival en 2 y baja 1 nivel (6 -> 5, pierde contra 6 clásico)
            var dementor1 = SpecialCardCatalog.CreateDementor(); // 6 (base 70)
            var hand1 = new TrucHand(
                new[] { dementor1, new CardModel(Suit.Oros, 4), new CardModel(Suit.Bastos, 4) },
                new[] { new CardModel(Suit.Copas, 6), new CardModel(Suit.Copas, 5), new CardModel(Suit.Oros, 7) },
                openingSide: ScoreBoard.Player);

            // Mientras sigue en mano sin jugarse, el Envit rival no ha bajado (20 + 6 + 5 = 31)
            Assert.AreEqual(31, hand1.OpponentEnvit);

            // Se juega Dementor en 1.ª baza: baja Envit rival a 29 y Dementor baja de 70 a 60 (pierde vs 6 de Copas = 70)
            Assert.IsTrue(hand1.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));
            Assert.AreEqual(29, hand1.OpponentEnvit);
            Assert.IsTrue(hand1.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0)));
            Assert.AreEqual(ScoreBoard.Opponent, hand1.LastTruc.Winner, "Dementor en 1.ª baza baja 1 nivel (60 < 70).");

            // Caso 2: Si el Envit ya se aceptó en 1.ª baza (31 vs 31 empate a favor del rival mano), jugar Dementor en 1.ª baza lo voltea a 31 vs 29
            var dementor1b = SpecialCardCatalog.CreateDementor(); // Criaturas 6
            var fenix1b = SpecialCardCatalog.CreateFenix();       // Criaturas 5? No, Fénix es 7 -> 20+7+6=33; usemos Glaucus (4) + Fénix (7) -> 31
            var hand1b = new TrucHand(
                new[] { dementor1b, SpecialCardCatalog.CreateGlaucus(), new CardModel(Suit.Oros, 4) }, // Criaturas 6+4 = 30
                new[] { new CardModel(Suit.Copas, 6), new CardModel(Suit.Copas, 5), new CardModel(Suit.Oros, 7) }, // Copas 6+5 = 31
                openingSide: ScoreBoard.Opponent);
            Assert.IsTrue(hand1b.TryApply(PlayerAction.CallEnvit(ScoreBoard.Opponent, EnvitLevel.Envit)));
            Assert.IsTrue(hand1b.TryApply(PlayerAction.Accept(ScoreBoard.Player)));
            Assert.AreEqual(ScoreBoard.Opponent, hand1b.EnvitWinner, "Antes de jugar Dementor gana rival 31 vs 30.");
            Assert.IsTrue(hand1b.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0)));
            Assert.IsTrue(hand1b.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0))); // Juega Dementor en 1.ª baza
            Assert.AreEqual(29, hand1b.OpponentEnvit);
            Assert.AreEqual(ScoreBoard.Player, hand1b.EnvitWinner, "Al jugar Dementor en 1.ª baza el Envit rival baja a 29 y gana el jugador (30 vs 29).");

            // Caso 3: Jugado en la 2.ª baza -> NO baja Envit rival ni baja 1 nivel (empata 70 vs 70 contra 6 clásico)
            var dementor2 = SpecialCardCatalog.CreateDementor(); // 6 (base 70)
            var hand2 = new TrucHand(
                new[] { new CardModel(Suit.Oros, 4), dementor2, new CardModel(Suit.Bastos, 4) },
                new[] { new CardModel(Suit.Copas, 5), new CardModel(Suit.Copas, 6), new CardModel(Suit.Oros, 7) },
                openingSide: ScoreBoard.Player);

            // Baza 1: 4 Oros vs 5 Copas (gana rival)
            Assert.IsTrue(hand2.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));
            Assert.IsTrue(hand2.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0)));
            Assert.AreEqual(31, hand2.OpponentEnvit);

            // Baza 2: rival tira 6 Copas (70), jugador tira Dementor (base 70, sin penalización -> parda)
            Assert.IsTrue(hand2.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0)));
            Assert.IsTrue(hand2.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));
            Assert.AreEqual(31, hand2.OpponentEnvit, "Dementor en 2.ª baza no debe bajar el Envit rival.");
            Assert.IsTrue(hand2.LastTruc.IsTie, "Dementor en 2.ª baza no debe bajar 1 nivel (70 empata con 70).");
        }

        [Test]
        public void Fenix_AlGanarBazaRecuperaHabilidadYPreparaBono()
        {
            var context = new TrucContext();
            var fenix = SpecialCardCatalog.CreateFenix(); // Base 80
            var cuatroOros = new CardModel(Suit.Oros, 4); // Base 50

            var res = TrucResolver.Resolve(fenix, ScoreBoard.Player, cuatroOros, ScoreBoard.Opponent, context);
            Assert.AreEqual(ScoreBoard.Player, res.Winner);
            Assert.IsTrue(context.HasRecoveredDuelAbility(ScoreBoard.Player));
            Assert.AreEqual(10, context.GetPendingPowerBonus(ScoreBoard.Player));
        }

        [Test]
        public void Hidra_CreceConDerrotasHastaMaximoDeMas20()
        {
            var context = new TrucContext();
            var hidra = SpecialCardCatalog.CreateHidra(); // Base 50
            var asEspadas = new CardModel(Suit.Espadas, 1);

            TrucResolver.Resolve(hidra, ScoreBoard.Player, asEspadas, ScoreBoard.Opponent, context);
            Assert.AreEqual(60, hidra.Modifier.ModifyPower(hidra, null, ScoreBoard.Player, context, 50));

            TrucResolver.Resolve(hidra, ScoreBoard.Player, asEspadas, ScoreBoard.Opponent, context);
            Assert.AreEqual(70, hidra.Modifier.ModifyPower(hidra, null, ScoreBoard.Player, context, 50));

            // Tercera derrota no supera el tope de +20
            TrucResolver.Resolve(hidra, ScoreBoard.Player, asEspadas, ScoreBoard.Opponent, context);
            Assert.AreEqual(70, hidra.Modifier.ModifyPower(hidra, null, ScoreBoard.Player, context, 50));
        }

        [Test]
        public void Basilisco_BloqueaOrdenYMarcaPaloRival()
        {
            var context = new TrucContext();
            var basilisco = SpecialCardCatalog.CreateBasilisco();
            var cincoCopas = new CardModel(Suit.Copas, 5);

            TrucResolver.Resolve(basilisco, ScoreBoard.Player, cincoCopas, ScoreBoard.Opponent, context);
            Assert.IsTrue(context.IsOrderBlocked(ScoreBoard.Opponent));
            Assert.AreEqual(Suit.Copas, context.GetMarkedWeakSuit(ScoreBoard.Opponent));

            // Basilisco también marca palos especiales
            var ctxSpecial = new TrucContext();
            var messi = SpecialCardCatalog.CreateMessi();
            TrucResolver.Resolve(basilisco, ScoreBoard.Player, messi, ScoreBoard.Opponent, ctxSpecial);
            Assert.AreEqual(Suit.Deportes, ctxSpecial.GetMarkedWeakSuit(ScoreBoard.Opponent));
        }

        [Test]
        public void Camaleon_CopiaPaloAliadoYBonificaEnvit()
        {
            var camaleon = SpecialCardCatalog.CreateCamaleon();
            var mod = (CamaleonSuitModifier)camaleon.Modifier;
            var sieteOros = new CardModel(Suit.Oros, 7);

            mod.CopySuitFrom(sieteOros);
            Assert.AreEqual(Suit.Oros, mod.CopiedSuit);
            Assert.AreEqual(7, mod.ModifyEnvitPoints(camaleon, ScoreBoard.Player, null, 5));

            // También copia palos especiales (ej. Anime) y palos pintados con Rotulador
            mod.CopySuitFrom(SpecialCardCatalog.CreateLuffy());
            Assert.AreEqual(Suit.Anime, mod.CopiedSuit);
            mod.CopySuitFrom(sieteOros.WithEnvitSuit(Suit.JuegosMesa));
            Assert.AreEqual(Suit.JuegosMesa, mod.CopiedSuit);
        }

        [Test]
        public void CarolinaMarin_BloqueaPenalizacionRivalTrasGanarBazaAnterior()
        {
            var context = new TrucContext { LastTrucWinner = ScoreBoard.Player };
            context.SetPendingPowerPenalty(ScoreBoard.Player, 20);

            var marin = SpecialCardCatalog.CreateCarolinaMarin(); // Base 60 (protegida)
            var cuatroOros = new CardModel(Suit.Oros, 4); // Base 50

            var res = TrucResolver.Resolve(marin, ScoreBoard.Player, cuatroOros, ScoreBoard.Opponent, context);
            Assert.AreEqual(ScoreBoard.Player, res.Winner); // Sin escudo habría bajado a 40 y perdido
        }

        [Test]
        public void TonyHawk_TerceraFamiliaDistintaSeguidasOtorgaMas10()
        {
            var context = new TrucContext();
            var hawk = SpecialCardCatalog.CreateTonyHawk();

            var c1 = SpecialCardCatalog.CreateUsainBolt(); // Deportes
            var c2 = SpecialCardCatalog.CreateCamaleon(); // Criaturas
            var c3 = SpecialCardCatalog.CreateDobleDomino(); // JuegosMesa

            Assert.AreEqual(50, hawk.Modifier.ModifyPower(c1, null, ScoreBoard.Player, context, 50));
            Assert.AreEqual(60, hawk.Modifier.ModifyPower(c2, null, ScoreBoard.Player, context, 60));
            Assert.AreEqual(80, hawk.Modifier.ModifyPower(c3, null, ScoreBoard.Player, context, 70)); // 70 + 10
        }

        [Test]
        public void Faker_AcertandoPaloAlAbrirBazaGanaMas20()
        {
            var context = new TrucContext();
            var faker = SpecialCardCatalog.CreateFaker(); // Base 80
            ((FakerReadModifier)faker.Modifier).PredictedSuit = Suit.Espadas;
            var tresEspadas = new CardModel(Suit.Espadas, 3); // Base 90

            // Faker abre y acierta Espadas: 80 + 20 = 100 > 90
            var res = TrucResolver.Resolve(faker, ScoreBoard.Player, tresEspadas, ScoreBoard.Opponent, context);
            Assert.AreEqual(ScoreBoard.Player, res.Winner);

            // Predicción combinada (Oros/Anime): acierta tanto una carta clásica de Oros como una especial de Anime
            var modFaker = (FakerReadModifier)faker.Modifier;
            modFaker.SetPrediction(Suit.Oros, CardFamily.Anime);

            var tresOros = new CardModel(Suit.Oros, 3); // Base 90 -> Faker 80 + 20 = 100 gana
            var resClasica = TrucResolver.Resolve(faker, ScoreBoard.Player, tresOros, ScoreBoard.Opponent, new TrucContext());
            Assert.AreEqual(ScoreBoard.Player, resClasica.Winner);

            var nicolBolas = SpecialCardCatalog.CreateNicolBolas(); // Anime, base 90 -> Faker 80 + 20 = 100 gana
            var resEspecial = TrucResolver.Resolve(faker, ScoreBoard.Player, nicolBolas, ScoreBoard.Opponent, new TrucContext());
            Assert.AreEqual(ScoreBoard.Player, resEspecial.Winner);

            // Predicción directa de palo especial independiente (Suit.Anime acierta Anime, NO acierta Oros)
            modFaker.SetPrediction(Suit.Anime);
            Assert.AreEqual(ScoreBoard.Player, TrucResolver.Resolve(faker, ScoreBoard.Player, nicolBolas, ScoreBoard.Opponent, new TrucContext()).Winner);
            Assert.AreEqual(ScoreBoard.Opponent, TrucResolver.Resolve(faker, ScoreBoard.Player, tresOros, ScoreBoard.Opponent, new TrucContext()).Winner);
        }

        [Test]
        public void UsainBolt_AlAbrirPrimeraBazaGanaMas10()
        {
            var context = new TrucContext { CurrentTrucIndex = 0 };
            var bolt = SpecialCardCatalog.CreateUsainBolt(); // Base 50 + 10 = 60
            var cincoCopas = new CardModel(Suit.Copas, 5); // Base 60

            var res = TrucResolver.Resolve(bolt, ScoreBoard.Player, cincoCopas, ScoreBoard.Opponent, context);
            Assert.IsTrue(res.IsTie); // 60 vs 60
        }

        [Test]
        public void NicolBolas_DesactivaReyRivalAlGanarConTrucAceptado()
        {
            var context = new TrucContext { HasTrucAccepted = true };
            var bolas = SpecialCardCatalog.CreateNicolBolas(); // Base 90
            var cuatroOros = new CardModel(Suit.Oros, 4);

            var res = TrucResolver.Resolve(bolas, ScoreBoard.Player, cuatroOros, ScoreBoard.Opponent, context);
            Assert.AreEqual(ScoreBoard.Player, res.Winner);
            Assert.IsTrue(context.IsKingDisabled(ScoreBoard.Opponent));
        }

        [Test]
        public void Doraemon_UsaHerramientaEscudoUnaVezPorDuelo()
        {
            var context = new TrucContext();
            var doraemon = SpecialCardCatalog.CreateDoraemon();
            var mod = (DoraemonPocketModifier)doraemon.Modifier;

            Assert.IsTrue(mod.UseGadget(ScoreBoard.Player, context, DoraemonGadget.ProtectFirstCard));
            Assert.IsTrue(context.HasPenaltyShield(ScoreBoard.Player));
            Assert.IsFalse(mod.UseGadget(ScoreBoard.Player, context, DoraemonGadget.SwapCard)); // Ya gastado
        }

        [Test]
        public void Musashi_IgnoraBonosYPenalizacionesTemporalesEnLaBaza()
        {
            var context = new TrucContext();
            context.SetPendingPowerBonus(ScoreBoard.Opponent, 30); // Rival tiene +30 pendiente

            var musashi = SpecialCardCatalog.CreateMusashi(); // Base 80
            var seisOros = new CardModel(Suit.Oros, 6); // Base 70 (sin Musashi sería 100)

            var res = TrucResolver.Resolve(musashi, ScoreBoard.Player, seisOros, ScoreBoard.Opponent, context);
            Assert.AreEqual(ScoreBoard.Player, res.Winner); // 80 > 70 en duelo puro
        }

        [Test]
        public void DioBrando_DetieneSiguienteEfectoRival()
        {
            var context = new TrucContext();
            var dio = SpecialCardCatalog.CreateDio();
            var cuatroOros = new CardModel(Suit.Oros, 4);

            TrucResolver.Resolve(dio, ScoreBoard.Player, cuatroOros, ScoreBoard.Opponent, context);
            Assert.IsTrue(context.IsNextEffectDelayed(ScoreBoard.Opponent));

            // Rival intenta jugar Creeper, pero Dio detiene su explosión
            var creeper = SpecialCardCatalog.CreateCreeper();
            var cincoCopas = new CardModel(Suit.Copas, 5);
            TrucResolver.Resolve(cincoCopas, ScoreBoard.Player, creeper, ScoreBoard.Opponent, context);
            Assert.AreEqual(0, context.GetPendingPowerPenalty(ScoreBoard.Player));
        }

        [Test]
        public void Magikarp_EvolucionaAGyaradosTrasDosDerrotas()
        {
            var context = new TrucContext();
            var magikarp = SpecialCardCatalog.CreateMagikarp(); // Base 50
            var tresOros = new CardModel(Suit.Oros, 3); // Base 90

            TrucResolver.Resolve(magikarp, ScoreBoard.Player, tresOros, ScoreBoard.Opponent, context);
            TrucResolver.Resolve(magikarp, ScoreBoard.Player, tresOros, ScoreBoard.Opponent, context);
            Assert.IsTrue(((MagikarpEvolutionModifier)magikarp.Modifier).IsGyarados);

            // Ahora como Gyarados (99) vence al 3 de Oros (90)
            var res = TrucResolver.Resolve(magikarp, ScoreBoard.Player, tresOros, ScoreBoard.Opponent, context);
            Assert.AreEqual(ScoreBoard.Player, res.Winner);
        }

        [Test]
        public void EdwardElric_IntercambioEquivalenteAlternaFuerzaYEnvit()
        {
            var edward = SpecialCardCatalog.CreateEdwardElric();
            var mod = (EdwardElricModifier)edward.Modifier;

            mod.Mode = EquivalentExchangeMode.BoostEnvitReducePower;
            Assert.AreEqual(50, mod.ModifyPower(edward, null, ScoreBoard.Player, null, 60));
            Assert.AreEqual(7, mod.ModifyEnvitPoints(edward, ScoreBoard.Player, null, 5));

            mod.Mode = EquivalentExchangeMode.BoostPowerReduceEnvit;
            Assert.AreEqual(70, mod.ModifyPower(edward, null, ScoreBoard.Player, null, 60));
            Assert.AreEqual(3, mod.ModifyEnvitPoints(edward, ScoreBoard.Player, null, 5));
        }

        [Test]
        public void Rudeus_ActivaOjoDePremonicionPor3Turnos()
        {
            var context = new TrucContext();
            var rudeus = SpecialCardCatalog.CreateRudeus();
            var cuatroOros = new CardModel(Suit.Oros, 4);

            TrucResolver.Resolve(rudeus, ScoreBoard.Player, cuatroOros, ScoreBoard.Opponent, context);
            Assert.AreEqual(3, context.GetPremonitionTurns(ScoreBoard.Player));
        }

        [Test]
        public void Exodia_CincoFasesProgresivasOtorganVictoriaInstantanea()
        {
            var score = new ScoreBoard(15);
            score.Add(ScoreBoard.Opponent, 14); // Rival a 1 punto de ganar
            var context = new TrucContext(score);
            var rivalCard = new CardModel(Suit.Oros, 4);
            var exodia = SpecialCardCatalog.CreateExodia();

            string[] expectedStages =
            {
                "Pierna Izquierda",
                "Pierna Derecha",
                "Brazo Izquierdo",
                "Brazo Derecho"
            };

            // Jugar las 4 primeras piezas (piernas y brazos) avanza el progreso sin terminar el duelo
            for (int i = 0; i < 4; i++)
            {
                Assert.AreEqual(expectedStages[i], ExodiaPieceModifier.GetStageName(i));
                var r = TrucResolver.Resolve(exodia, ScoreBoard.Player, rivalCard, ScoreBoard.Opponent, context);
                Assert.IsFalse(r.InstantMatchOver);
                Assert.AreEqual(i + 1, context.GetExodiaPieceCount(ScoreBoard.Player));
                StringAssert.Contains(expectedStages[i], r.SpecialMessage);
            }

            // 5ª jugada (Cabeza) -> ¡VICTORIA INSTANTÁNEA!
            Assert.AreEqual("Cabeza del Prohibido", ExodiaPieceModifier.GetStageName(4));
            Assert.AreEqual("Exodia El Prohibido", ExodiaPieceModifier.GetDisplayNameForStage(4));
            var finalRes = TrucResolver.Resolve(exodia, ScoreBoard.Player, rivalCard, ScoreBoard.Opponent, context);
            Assert.IsTrue(finalRes.InstantMatchOver);
            Assert.AreEqual(ScoreBoard.Player, finalRes.MatchWinner);
            Assert.AreEqual(ScoreBoard.Player, score.Winner);
            Assert.AreEqual(5, context.GetExodiaPieceCount(ScoreBoard.Player));
        }

        [Test]
        public void ReinaAjedrez_SoportaSusTresModos()
        {
            var context = new TrucContext();
            var reina = SpecialCardCatalog.CreateReinaAjedrez();
            var mod = (ReinaAjedrezModifier)reina.Modifier;

            mod.Mode = ChessQueenMode.BoostSelf;
            Assert.AreEqual(90, mod.ModifyPower(reina, null, ScoreBoard.Player, context, 80));

            mod.Mode = ChessQueenMode.AssistNextCard;
            TrucResolver.Resolve(reina, ScoreBoard.Player, new CardModel(Suit.Oros, 4), ScoreBoard.Opponent, context);
            Assert.AreEqual(10, context.GetPendingPowerBonus(ScoreBoard.Player));
        }

        [Test]
        public void SevenWonders_CadenaEpoca1_2_3_OtorgaMas30YEscudo()
        {
            var context = new TrucContext();
            var ep1 = SpecialCardCatalog.CreateSevenWondersEra1();
            var ep2 = SpecialCardCatalog.CreateSevenWondersEra2();
            var ep3 = SpecialCardCatalog.CreateSevenWondersEra3();
            var rivalCard = new CardModel(Suit.Oros, 4);

            TrucResolver.Resolve(ep1, ScoreBoard.Player, rivalCard, ScoreBoard.Opponent, context);
            Assert.IsTrue(context.HasCompletedEra1(ScoreBoard.Player));

            Assert.AreEqual(80, ep2.Modifier.ModifyPower(ep2, rivalCard, ScoreBoard.Player, context, 60)); // +20
            TrucResolver.Resolve(ep2, ScoreBoard.Player, rivalCard, ScoreBoard.Opponent, context);
            Assert.IsTrue(context.HasCompletedEra2(ScoreBoard.Player));

            Assert.AreEqual(100, ep3.Modifier.ModifyPower(ep3, rivalCard, ScoreBoard.Player, context, 70)); // +30
            TrucResolver.Resolve(ep3, ScoreBoard.Player, rivalCard, ScoreBoard.Opponent, context);
            Assert.IsFalse(context.HasCompletedEra2(ScoreBoard.Player)); // Cadena consumida
        }

        [Test]
        public void GatoExplosivo_PasaBombaAlGanarYDetonaEnTerceraBaza()
        {
            var context = new TrucContext { CurrentTrucIndex = 2 };
            var gato = SpecialCardCatalog.CreateGatoExplosivo(); // Base 90 -> gana y pasa bomba al rival
            var cuatroOros = new CardModel(Suit.Oros, 4);

            var res = TrucResolver.Resolve(gato, ScoreBoard.Player, cuatroOros, ScoreBoard.Opponent, context);
            Assert.AreEqual(ScoreBoard.Player, res.Winner);
            Assert.AreEqual(10, context.GetPendingPowerPenalty(ScoreBoard.Opponent));
        }

        [Test]
        public void Tragaperras_PremiaParejaConMas10YTrioConMas20()
        {
            var context = new TrucContext();
            var slots = (TragaperrasModifier)SpecialCardCatalog.CreateTragaperras().Modifier;

            var trio = new[]
            {
                new CardModel(Suit.Oros, 5),
                new CardModel(Suit.Copas, 5),
                new CardModel(Suit.Bastos, 5)
            };
            Assert.AreEqual(20, slots.EvaluateHandAndGrantBonus(trio, ScoreBoard.Player, context));
            Assert.AreEqual(20, context.GetPendingPowerBonus(ScoreBoard.Player));
        }

        [Test]
        public void Jenga_ApilaBloquesYCobraConTresOCaeAlPerder()
        {
            var context = new TrucContext();
            var jenga = (JengaTowerModifier)SpecialCardCatalog.CreateJenga().Modifier;

            jenga.OnHandWon();
            jenga.OnHandWon();
            Assert.IsFalse(jenga.TryCashOut(ScoreBoard.Player, context));

            jenga.OnHandWon();
            Assert.AreEqual(3, jenga.CurrentBlocks);
            Assert.IsTrue(jenga.TryCashOut(ScoreBoard.Player, context));
            Assert.AreEqual(20, context.GetPendingPowerBonus(ScoreBoard.Player));
            Assert.AreEqual(0, jenga.CurrentBlocks);

            jenga.OnHandWon();
            jenga.OnHandLost();
            Assert.AreEqual(0, jenga.CurrentBlocks);
        }

        [Test]
        public void PeonAjedrez_SeCoronaTrasDosVictorias()
        {
            var context = new TrucContext();
            var peon = SpecialCardCatalog.CreatePeonAjedrez(); // Base 50
            var mod = (PeonAjedrezModifier)peon.Modifier;
            var rivalDebil = SpecialCardCatalog.CreateExodiaHead(); // Base 0

            TrucResolver.Resolve(peon, ScoreBoard.Player, rivalDebil, ScoreBoard.Opponent, context);
            Assert.IsFalse(mod.IsPromoted);

            TrucResolver.Resolve(peon, ScoreBoard.Player, rivalDebil, ScoreBoard.Opponent, context);
            Assert.IsTrue(mod.IsPromoted);
            Assert.AreEqual(60, mod.ModifyPower(peon, rivalDebil, ScoreBoard.Player, context, 50));
        }

        [Test]
        public void DobleDomino_GanaMas10SiCoincideFuerzaBaseConAnterior()
        {
            var context = new TrucContext();
            var seisOros = new CardModel(Suit.Oros, 6); // Base 70
            var cuatroBastos = new CardModel(Suit.Bastos, 4);
            TrucResolver.Resolve(seisOros, ScoreBoard.Player, cuatroBastos, ScoreBoard.Opponent, context);

            var domino = SpecialCardCatalog.CreateDobleDomino(); // Base 70 + 10 = 80
            var sieteCopas = new CardModel(Suit.Copas, 7); // Base 80
            var res = TrucResolver.Resolve(domino, ScoreBoard.Player, sieteCopas, ScoreBoard.Opponent, context);
            Assert.IsTrue(res.IsTie); // 80 vs 80
        }

        [Test]
        public void DadoD20_CriticoYPifiaFuncionanCorrectamente()
        {
            var d20 = SpecialCardCatalog.CreateDadoD20();
            var mod = (DadoD20Modifier)d20.Modifier;

            // Mock devuelve 19 -> roll = 20 (Crítico +30)
            var ctxCrit = new TrucContext(null, new DeterministicMockRng(19));
            Assert.AreEqual(90, mod.ModifyPower(d20, null, ScoreBoard.Player, ctxCrit, 60));

            // Mock devuelve 0 -> roll = 1 (Pifia -10)
            var ctxFail = new TrucContext(null, new DeterministicMockRng(0));
            Assert.AreEqual(50, mod.ModifyPower(d20, null, ScoreBoard.Player, ctxFail, 60));
        }

        [Test]
        public void RelojArena_CuentaAtrasDe2BazasYOtorgaMas20()
        {
            var context = new TrucContext();
            var reloj = SpecialCardCatalog.CreateRelojArena();
            var c4 = new CardModel(Suit.Oros, 4);

            // Baza 1: se juega Reloj -> inicia cuenta en 2 con mensaje claro
            var r1 = TrucResolver.Resolve(reloj, ScoreBoard.Player, c4, ScoreBoard.Opponent, context);
            Assert.AreEqual(2, context.GetHourglassRemaining(ScoreBoard.Player));
            Assert.IsFalse(context.HasHourglassBonusReady(ScoreBoard.Player));
            StringAssert.Contains("2 bazas", r1.SpecialMessage);

            // Baza 2: baja a 1 con aviso de progreso
            var r2 = TrucResolver.Resolve(c4, ScoreBoard.Player, c4, ScoreBoard.Opponent, context);
            Assert.AreEqual(1, context.GetHourglassRemaining(ScoreBoard.Player));
            Assert.IsFalse(context.HasHourglassBonusReady(ScoreBoard.Player));
            StringAssert.Contains("1 baza", r2.SpecialMessage);

            // Baza 3: llega a 0 -> otorga +20 (+2 niveles) y avisa al completarse
            var r3 = TrucResolver.Resolve(c4, ScoreBoard.Player, c4, ScoreBoard.Opponent, context);
            Assert.AreEqual(0, context.GetHourglassRemaining(ScoreBoard.Player));
            Assert.IsTrue(context.HasHourglassBonusReady(ScoreBoard.Player));
            Assert.AreEqual(20, context.GetPendingPowerBonus(ScoreBoard.Player));
            StringAssert.Contains("+2 niveles", r3.SpecialMessage);

            // Simulación de cambio de mano: al trasladar el estado al nuevo TrucContext, la siguiente carta recibe +2 niveles (4 -> 6)
            var nextHandCtx = new TrucContext();
            nextHandCtx.SetHourglassState(
                ScoreBoard.Player,
                context.GetHourglassRemaining(ScoreBoard.Player),
                context.HasHourglassBonusReady(ScoreBoard.Player),
                RelojArenaModifier.CompletionBonus);

            var cincoCopas = new CardModel(Suit.Copas, 5); // base 60
            var rNext = TrucResolver.Resolve(c4, ScoreBoard.Player, cincoCopas, ScoreBoard.Opponent, nextHandCtx);
            Assert.AreEqual(ScoreBoard.Player, rNext.Winner, "El 4 con +2 niveles del Reloj (70) debe ganar al 5 (60) en la siguiente mano.");
            Assert.IsFalse(nextHandCtx.HasHourglassBonusReady(ScoreBoard.Player));
            Assert.AreEqual(0, nextHandCtx.GetPendingPowerBonus(ScoreBoard.Player));
        }

        // --- Lote 5: Reclasificaciones y 8 cartas nuevas ---

        [Test]
        public void Reclasificaciones_FamiliasActualizadasCorrectamente()
        {
            Assert.AreEqual(CardFamily.Deportes, SpecialCardCatalog.CreateCarlsen().Family);
            Assert.AreEqual(CardFamily.Criaturas, SpecialCardCatalog.CreateArceus().Family);
            Assert.AreEqual(CardFamily.Criaturas, SpecialCardCatalog.CreateDitto().Family);
            Assert.AreEqual(CardFamily.Criaturas, SpecialCardCatalog.CreateMagikarp().Family);
            Assert.AreEqual(CardFamily.Criaturas, SpecialCardCatalog.CreateCreeper().Family);
            Assert.AreEqual(CardFamily.Anime, SpecialCardCatalog.CreateLuffy().Family);
            Assert.AreEqual(CardFamily.Anime, SpecialCardCatalog.CreateIke().Family);
            Assert.AreEqual(CardFamily.Anime, SpecialCardCatalog.CreateGoku().Family);
            Assert.AreEqual(CardFamily.Anime, SpecialCardCatalog.CreateNaruto().Family);
            Assert.AreEqual(71, SpecialCardCatalog.AllIds.Count);
        }

        [Test]
        public void ReySeleccionEspanola_SubeNivelYEnvitDeTodosLosDeportistas()
        {
            var ctx = new TrucContext(new ScoreBoard());
            ctx.SetActiveKings(ScoreBoard.Player, new[] { SpecialCardCatalog.CreateSeleccionEspanola() });

            // Nivel: Bolt (Deportes, base 50) + Selección (+10) = 60 -> empata con 5 clásico (60)
            var bolt = SpecialCardCatalog.CreateUsainBolt(); // 4 de Bastos (base 50)
            var cincoOros = new CardModel(Suit.Oros, 5); // base 60
            var res = TrucResolver.Resolve(cincoOros, ScoreBoard.Opponent, bolt, ScoreBoard.Player, ctx);
            Assert.IsTrue(res.IsTie, "Selección Española debe subir +1 nivel (+10) a Usain Bolt.");

            // Envit: Messi (Copas 4) + Biles (Copas 7) + 4 Oros clásico
            // Sin Rey: 20 + 7 + 4 = 31. Con Rey Selección: 20 + (7+1) + (4+1) = 33.
            var playerHand = new[]
            {
                SpecialCardCatalog.CreateMessi(),
                SpecialCardCatalog.CreateBiles(),
                new CardModel(Suit.Oros, 4)
            };
            var oppHand = new[]
            {
                new CardModel(Suit.Espadas, 4),
                new CardModel(Suit.Bastos, 5),
                new CardModel(Suit.Copas, 6)
            };
            var hand = new TrucHand(playerHand, oppHand, ScoreBoard.Player, new MatchRules(), ctx);
            Assert.AreEqual(33, hand.PlayerEnvit, "Selección Española debe sumar +1 de Envit a cada carta de Deportes.");
        }

        [Test]
        public void XaviIniesta_SumaMas2SoloSiSiguienteCartaEsDeportista()
        {
            var ctx = new TrucContext(new ScoreBoard());
            var xavi = SpecialCardCatalog.CreateXaviIniesta(); // Deportes, 3 (base 90)
            var cuatroOros = new CardModel(Suit.Oros, 4);

            // Baza 1: jugar Xavi e Iniesta prepara bono +20 para Deportes
            TrucResolver.Resolve(xavi, ScoreBoard.Player, cuatroOros, ScoreBoard.Opponent, ctx);

            // Baza 2: siguiente carta es Deportista (Messi, base 50 -> 70) empata contra 6 clásico (70)
            var messi = SpecialCardCatalog.CreateMessi();
            var seisEspadas = new CardModel(Suit.Espadas, 6); // base 70
            var resDeporte = TrucResolver.Resolve(messi, ScoreBoard.Player, seisEspadas, ScoreBoard.Opponent, ctx);
            Assert.IsTrue(resDeporte.IsTie, "Xavi e Iniesta debe sumar +2 niveles (+20) si la siguiente carta es Deportes.");

            // Si la siguiente carta NO es Deportes, no suma y se consume el pendiente
            var ctx2 = new TrucContext(new ScoreBoard());
            TrucResolver.Resolve(SpecialCardCatalog.CreateXaviIniesta(), ScoreBoard.Player, cuatroOros, ScoreBoard.Opponent, ctx2);
            var cuatroCopas = new CardModel(Suit.Copas, 4); // Clásica, base 50
            var cincoCopas = new CardModel(Suit.Copas, 5); // base 60
            var resNoDeporte = TrucResolver.Resolve(cuatroCopas, ScoreBoard.Player, cincoCopas, ScoreBoard.Opponent, ctx2);
            Assert.AreEqual(ScoreBoard.Opponent, resNoDeporte.Winner, "Si la siguiente carta no es Deportes no recibe +2.");
            Assert.IsFalse(ctx2.TryGetPendingFamilyPowerBonus(ScoreBoard.Player, out _, out _));
        }

        [Test]
        public void Pikachu_AnulaEfectosPropiosEstaBazaSiVaPrimeroOSiguienteSiVaSegundo()
        {
            // Caso 1: Pikachu va PRIMERO contra Simone Biles (que sin silenciar sube a 140 y ganaría a Pikachu 100)
            var ctxFirst = new TrucContext(new ScoreBoard());
            var pikachu = SpecialCardCatalog.CreatePikachu(); // 7 Oros (base 100)
            var biles = SpecialCardCatalog.CreateBiles(); // 7 Copas (base 80, efecto propio sube a 140)
            var resFirst = TrucResolver.Resolve(pikachu, ScoreBoard.Player, biles, ScoreBoard.Opponent, ctxFirst);
            Assert.AreEqual(ScoreBoard.Player, resFirst.Winner, "Pikachu yendo primero debe anular el efecto propio de Biles (100 vs 80).");
            Assert.IsFalse(ctxFirst.IsNextCardSilenced(ScoreBoard.Opponent), "Al ir primero no debe silenciar además la baza siguiente.");

            // Caso 2: Pikachu va SEGUNDO contra Biles -> Biles SÍ aplica su efecto en esta baza, y la SIGUIENTE carta rival queda silenciada
            var ctxSecond = new TrucContext(new ScoreBoard());
            var resSecond = TrucResolver.Resolve(SpecialCardCatalog.CreateBiles(), ScoreBoard.Opponent, SpecialCardCatalog.CreatePikachu(), ScoreBoard.Player, ctxSecond);
            Assert.AreEqual(ScoreBoard.Opponent, resSecond.Winner, "Pikachu yendo segundo no silencia la carta rival ya jugada.");
            Assert.IsTrue(ctxSecond.IsNextCardSilenced(ScoreBoard.Opponent), "Pikachu yendo segundo debe silenciar la siguiente carta rival.");

            // Baza siguiente de la misma mano: Messi rival (perdiendo) queda silenciado -> base 50 pierde contra 5 clásico (60)
            var scoreLosing = new ScoreBoard(15);
            scoreLosing.Add(ScoreBoard.Player, 4); // Rival va perdiendo
            var ctxHand = new TrucContext(scoreLosing);
            ctxHand.SetSilenceNextCard(ScoreBoard.Opponent, true);
            var resNext = TrucResolver.Resolve(new CardModel(Suit.Oros, 5), ScoreBoard.Player, SpecialCardCatalog.CreateMessi(), ScoreBoard.Opponent, ctxHand);
            Assert.AreEqual(ScoreBoard.Player, resNext.Winner, "La siguiente carta rival (Messi) debe quedar silenciada.");
            Assert.IsFalse(ctxHand.IsNextCardSilenced(ScoreBoard.Opponent));

            // Al finalizar la mano, la anulación de Pikachu se limpia y no pasa a manos posteriores
            var hand = new TrucHand(
                new[] { new CardModel(Suit.Oros, 4), new CardModel(Suit.Copas, 5), new CardModel(Suit.Bastos, 6) },
                new[] { new CardModel(Suit.Espadas, 4), new CardModel(Suit.Oros, 5), new CardModel(Suit.Copas, 6) },
                ScoreBoard.Player,
                new MatchRules(),
                ctxHand);
            ctxHand.SetSilenceNextCard(ScoreBoard.Opponent, true);
            Assert.IsTrue(hand.TryApply(PlayerAction.Fold(ScoreBoard.Player)));
            Assert.IsFalse(ctxHand.IsNextCardSilenced(ScoreBoard.Opponent), "Al terminar la mano Pikachu no puede afectar a la mano siguiente.");
        }

        [Test]
        public void ReyRojo_SubeMas3ACriaturasSoloContraCriaturas()
        {
            var ctx = new TrucContext(new ScoreBoard());
            ctx.SetActiveKings(ScoreBoard.Player, new[] { SpecialCardCatalog.CreateRojo() });

            // Hidra (Criaturas, base 50) + Rojo (+30) = 80 vs Fénix (Criaturas, base 80) -> Empate!
            var resVsMonstruo = TrucResolver.Resolve(SpecialCardCatalog.CreateHidra(), ScoreBoard.Player, SpecialCardCatalog.CreateFenix(), ScoreBoard.Opponent, ctx);
            Assert.IsTrue(resVsMonstruo.IsTie, "Rojo debe dar +3 niveles (+30) a Criaturas contra otra Criatura.");

            // Contra carta NO Criatura (5 clásico, base 60): Hidra se queda en 50 y pierde
            var resVsClasica = TrucResolver.Resolve(SpecialCardCatalog.CreateHidra(), ScoreBoard.Player, new CardModel(Suit.Oros, 5), ScoreBoard.Opponent, ctx);
            Assert.AreEqual(ScoreBoard.Opponent, resVsClasica.Winner, "Rojo no debe activarse contra cartas que no sean Criaturas.");
        }

        [Test]
        public void ReyBalatro_SumaMas1PorCadaEfectoAPartirDelSegundoSinContarse()
        {
            // 1 efecto (solo Alcaraz segundo +10): Balatro da +0 -> 70 + 10 = 80 (empata con 7 Copas = 80)
            var ctx1 = new TrucContext(new ScoreBoard());
            ctx1.SetActiveKings(ScoreBoard.Player, new[] { SpecialCardCatalog.CreateBalatro() });
            var res1 = TrucResolver.Resolve(new CardModel(Suit.Copas, 7), ScoreBoard.Opponent, SpecialCardCatalog.CreateAlcaraz(), ScoreBoard.Player, ctx1);
            Assert.IsTrue(res1.IsTie, "Con solo 1 efecto (sin contar Balatro), Balatro no debe sumar.");

            // 2 efectos (Alcaraz +10 y Selección Española +10): Balatro suma +10 -> 70 + 10 + 10 + 10 = 100 (empata con 7 Oros = 100)
            var ctx2 = new TrucContext(new ScoreBoard());
            ctx2.SetActiveKings(ScoreBoard.Player, new[] { SpecialCardCatalog.CreateBalatro(), SpecialCardCatalog.CreateSeleccionEspanola() });
            var res2 = TrucResolver.Resolve(new CardModel(Suit.Oros, 7), ScoreBoard.Opponent, SpecialCardCatalog.CreateAlcaraz(), ScoreBoard.Player, ctx2);
            Assert.IsTrue(res2.IsTie, "Con 2 efectos (propio + 1 Rey), Balatro debe sumar +1 nivel (+10).");

            // 3 efectos (Alcaraz +10, Selección +10, bono pendiente +10): Balatro suma +20 -> 70 + 10 + 10 + 10 + 20 = 120 (empata con As Bastos = 120)
            var ctx3 = new TrucContext(new ScoreBoard());
            ctx3.SetActiveKings(ScoreBoard.Player, new[] { SpecialCardCatalog.CreateBalatro(), SpecialCardCatalog.CreateSeleccionEspanola() });
            ctx3.SetPendingPowerBonus(ScoreBoard.Player, 10);
            var res3 = TrucResolver.Resolve(new CardModel(Suit.Bastos, 1), ScoreBoard.Opponent, SpecialCardCatalog.CreateAlcaraz(), ScoreBoard.Player, ctx3);
            Assert.IsTrue(res3.IsTie, "Con 3 efectos, Balatro debe sumar +2 niveles (+20).");
        }

        [Test]
        public void Ike_DuplicaEfectosPropiosYDivideALaMitadLosDelRival()
        {
            // Escenario exacto: ambas cartas tienen +2 niveles (+20).
            // Ike (base 120) + 20 -> ×2 = +40 -> 160.
            // Rival: Quetzalcóatl (base 130) + 20 (baza 3) -> ÷2 = +10 -> 140.
            // Gana Ike (160 > 140).
            var ctx = new TrucContext(new ScoreBoard()) { CurrentTrucIndex = 2 };
            ctx.SetPendingPowerBonus(ScoreBoard.Player, 20); // +2 niveles a Ike
            var ike = SpecialCardCatalog.CreateIke(); // base 120
            var quetzal = SpecialCardCatalog.CreateQuetzalcoatl(); // base 130, +20 en baza 3

            var res = TrucResolver.Resolve(ike, ScoreBoard.Player, quetzal, ScoreBoard.Opponent, ctx);
            Assert.AreEqual(ScoreBoard.Player, res.Winner, "Ike (120 + 40 = 160) debe vencer a Quetzalcóatl (130 + 10 = 140).");

            // Verificación exacta de empate: Ike (base 120, +10 -> +20 = 140) vs As Espadas (base 130, +20 -> +10 = 140) -> Empate!
            var ctxTie = new TrucContext(new ScoreBoard());
            ctxTie.SetPendingPowerBonus(ScoreBoard.Player, 10);   // +1 -> ×2 = +2 (+20) => 140
            ctxTie.SetPendingPowerBonus(ScoreBoard.Opponent, 20); // +2 -> ÷2 = +1 (+10) => 140
            var resTie = TrucResolver.Resolve(SpecialCardCatalog.CreateIke(), ScoreBoard.Player, new CardModel(Suit.Espadas, 1), ScoreBoard.Opponent, ctxTie);
            Assert.IsTrue(resTie.IsTie, "Ike (+1->+2 = 140) debe empatar con As de Espadas (+2->+1 = 140).");
        }

        [Test]
        public void ReyGoku_ActivaMas2CuandoAlRivalLeQuedanMenosDe3Garbanzos()
        {
            // Rival con 12 de 15 (le quedan 3) -> Goku INACTIVO
            var board12 = new ScoreBoard(15);
            board12.Add(ScoreBoard.Opponent, 12);
            var ctx12 = new TrucContext(board12);
            ctx12.SetActiveKings(ScoreBoard.Player, new[] { SpecialCardCatalog.CreateGoku() });
            var res12 = TrucResolver.Resolve(new CardModel(Suit.Oros, 4), ScoreBoard.Player, new CardModel(Suit.Copas, 6), ScoreBoard.Opponent, ctx12);
            Assert.AreEqual(ScoreBoard.Opponent, res12.Winner, "Con rival en 12/15 (le quedan 3), Goku no debe activarse.");

            // Rival con 13 de 15 (le quedan 2 < 3) -> Goku ACTIVO (+20): 4 (50) + 20 = 70 empata con 6 (70)
            var board13 = new ScoreBoard(15);
            board13.Add(ScoreBoard.Opponent, 13);
            var ctx13 = new TrucContext(board13);
            ctx13.SetActiveKings(ScoreBoard.Player, new[] { SpecialCardCatalog.CreateGoku() });
            var res13 = TrucResolver.Resolve(new CardModel(Suit.Oros, 4), ScoreBoard.Player, new CardModel(Suit.Copas, 6), ScoreBoard.Opponent, ctx13);
            Assert.IsTrue(res13.IsTie, "Con rival en 13/15 (le quedan 2), Goku debe sumar +2 niveles (+20).");
        }

        [Test]
        public void ReyNaruto_MenorAnimeCopiaNivelBaseDeMayorAnimeEnLaMano()
        {
            // Mano: Luffy (Anime, base 50), 5 Oros (Clásica, base 60), Ike (Anime, base 120)
            // Menor = Luffy (Anime, 50), Mayor = Ike (Anime, 120) -> Luffy copia base 120 (empata con As Bastos 120)
            var ctx = new TrucContext(new ScoreBoard());
            ctx.SetActiveKings(ScoreBoard.Player, new[] { SpecialCardCatalog.CreateNaruto() });
            var luffy = SpecialCardCatalog.CreateLuffy();
            var cincoOros = new CardModel(Suit.Oros, 5);
            var ike = SpecialCardCatalog.CreateIke();

            var hand = new TrucHand(
                new[] { luffy, cincoOros, ike },
                new[] { new CardModel(Suit.Bastos, 1), new CardModel(Suit.Oros, 4), new CardModel(Suit.Copas, 4) },
                ScoreBoard.Player,
                new MatchRules(),
                ctx);

            // Jugar Luffy (index 0) vs As de Bastos rival (index 0, base 120) -> Empate!
            Assert.IsTrue(hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));
            Assert.IsTrue(hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0)));
            Assert.IsTrue(hand.LastTruc.IsTie, "Naruto debe hacer que Luffy (50) copie el nivel base de Ike (120).");

            // Si no hay 2 cartas de Anime en la mano -> no hace nada
            var ctxNoAnime = new TrucContext(new ScoreBoard());
            ctxNoAnime.SetActiveKings(ScoreBoard.Player, new[] { SpecialCardCatalog.CreateNaruto() });
            var luffySolo = SpecialCardCatalog.CreateLuffy();
            var handNoAnime = new TrucHand(
                new[] { luffySolo, new CardModel(Suit.Oros, 5), new CardModel(Suit.Espadas, 1) },
                new[] { new CardModel(Suit.Copas, 5), new CardModel(Suit.Oros, 4), new CardModel(Suit.Copas, 4) },
                ScoreBoard.Player,
                new MatchRules(),
                ctxNoAnime);
            Assert.IsTrue(handNoAnime.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));
            Assert.IsTrue(handNoAnime.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0)));
            Assert.AreEqual(ScoreBoard.Opponent, handNoAnime.LastTruc.Winner, "Sin 2 cartas de Anime, Naruto no debe hacer nada.");
        }

        [Test]
        public void DadoD20_OpcionSeguraOtorgaMas10SinLanzarDado()
        {
            var d20 = SpecialCardCatalog.CreateDadoD20();
            var mod = (DadoD20Modifier)d20.Modifier;
            mod.UseSafeBonus = true;

            var ctxFail = new TrucContext(null, new DeterministicMockRng(0)); // Sería pifia si tirase dado
            var res = TrucResolver.Resolve(d20, ScoreBoard.Player, new CardModel(Suit.Copas, 6), ScoreBoard.Opponent, ctxFail);

            // Base 60 + 10 = 70 empata con 6 de Copas (70)
            Assert.IsTrue(res.IsTie, "Con opción segura, Dado D20 debe sumar +10 (+1 nivel) sin lanzar d20.");
            Assert.AreEqual(0, mod.LastRoll);
        }

        [Test]
        public void DadoD20_RollNow_AplicaExactamenteLaTiradaMostrada()
        {
            var d20 = SpecialCardCatalog.CreateDadoD20();
            var mod = (DadoD20Modifier)d20.Modifier;
            mod.UseSafeBonus = false;

            int roll = mod.RollNow(new DeterministicMockRng(19)); // roll = 20 (Crítico +30)
            Assert.AreEqual(20, roll);
            Assert.AreEqual(20, mod.LastRoll);

            // Aunque el contexto tenga otra semilla (0 -> pifia), ModifyPower debe consumir el 20 pre-tirado
            var ctxOtro = new TrucContext(null, new DeterministicMockRng(0));
            Assert.AreEqual(90, mod.ModifyPower(d20, null, ScoreBoard.Player, ctxOtro, 60));
            Assert.AreEqual(20, mod.LastRoll);
        }

        [Test]
        public void PeonAjedrez_SetTrickWinsInDuel_PersisteCoronacionYPermiteElegirEscudoOBono()
        {
            var context = new TrucContext();
            context.SetPendingPowerPenalty(ScoreBoard.Player, 20);

            var peon = SpecialCardCatalog.CreatePeonAjedrez(); // Base 50
            var mod = (PeonAjedrezModifier)peon.Modifier;
            mod.SetTrickWinsInDuel(2);
            Assert.IsTrue(mod.IsPromoted);

            // Elegir escudo frente a bajadas: absorbe el -20 pendiente y empata con 4 de Oros (50)
            mod.PromotionChoice = PawnPromotionChoice.PenaltyShield;
            var resEscudo = TrucResolver.Resolve(peon, ScoreBoard.Player, new CardModel(Suit.Oros, 4), ScoreBoard.Opponent, context);
            Assert.IsTrue(resEscudo.IsTie, "Peón coronado con escudo debe absorber la bajada de nivel rival.");

            // Elegir +1 nivel: 50 + 10 = 60 vence a 4 de Oros (50)
            mod.PromotionChoice = PawnPromotionChoice.BonusPower;
            var resBono = TrucResolver.Resolve(peon, ScoreBoard.Player, new CardModel(Suit.Oros, 4), ScoreBoard.Opponent, new TrucContext());
            Assert.AreEqual(ScoreBoard.Player, resBono.Winner, "Peón coronado con bono debe subir 1 nivel (+10).");
        }

        [Test]
        public void Doraemon_SinAutoDisparoNoConsumeCargaEnPrimeraBaza()
        {
            var context = new TrucContext { CurrentTrucIndex = 0 };
            var doraemon = SpecialCardCatalog.CreateDoraemon();
            var mod = (DoraemonPocketModifier)doraemon.Modifier;
            mod.AutoTriggerProtectOnFirstTrick = false;

            context.SetActiveKings(ScoreBoard.Player, new[] { doraemon });
            TrucResolver.Resolve(new CardModel(Suit.Oros, 5), ScoreBoard.Player, new CardModel(Suit.Copas, 4), ScoreBoard.Opponent, context);

            Assert.IsTrue(mod.IsAvailableThisDuel, "Sin auto-disparo, Doraemon debe conservar su carga hasta que el jugador elija.");
            Assert.IsFalse(context.HasPenaltyShield(ScoreBoard.Player));
        }

        private sealed class DeterministicMockRng : Random
        {
            private readonly int fixedValue;
            public DeterministicMockRng(int fixedValue) => this.fixedValue = fixedValue;
            public override int Next(int maxValue) => fixedValue % maxValue;
        }
    }
}
