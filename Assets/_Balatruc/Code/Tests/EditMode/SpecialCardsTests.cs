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
            Assert.AreEqual(Suit.Copas, messi.Suit);
            Assert.IsTrue(messi.CountsForEnvit);
            Assert.AreEqual(4, messi.EnvitValue);

            Assert.IsTrue(SpecialCardCatalog.TryGet(CreeperExplosionModifier.CardId, out var creeper));
            Assert.AreEqual(CardFamily.Videojuegos, creeper.Family);

            Assert.IsTrue(SpecialCardCatalog.TryGet(UnoReverseModifier.CardId, out var uno));
            Assert.AreEqual(CardFamily.JuegosMesa, uno.Family);

            Assert.IsTrue(SpecialCardCatalog.TryGet(DittoTransformModifier.CardId, out var ditto));
            Assert.AreEqual(CardFamily.TGCAnime, ditto.Family);

            Assert.IsTrue(SpecialCardCatalog.TryGet(BlueShellModifier.CardId, out var blueShell));
            Assert.AreEqual(CardFamily.Videojuegos, blueShell.Family);

            Assert.IsTrue(SpecialCardCatalog.TryGet(SonicRingModifier.CardId, out var sonic));
            Assert.AreEqual(CardFamily.Videojuegos, sonic.Family);

            Assert.IsTrue(SpecialCardCatalog.TryGet(LuffyGearFifthModifier.CardId, out var luffy));
            Assert.AreEqual(CardFamily.TGCAnime, luffy.Family);
            Assert.AreEqual(Suit.Bastos, luffy.Suit);

            // Nuevas cartas
            Assert.IsTrue(SpecialCardCatalog.TryGet(JordanClutchModifier.CardId, out var jordan));
            Assert.AreEqual(CardFamily.Deportes, jordan.Family);
            Assert.AreEqual(Suit.Bastos, jordan.Suit);

            Assert.IsTrue(SpecialCardCatalog.TryGet(AlcarazReturnModifier.CardId, out var alcaraz));
            Assert.AreEqual(CardFamily.Deportes, alcaraz.Family);

            Assert.IsTrue(SpecialCardCatalog.TryGet(KitsuneDisguiseModifier.CardId, out var kitsune));
            Assert.AreEqual(CardFamily.Criaturas, kitsune.Family);

            Assert.IsTrue(SpecialCardCatalog.TryGet(LadronCatanModifier.CardId, out var ladron));
            Assert.AreEqual(CardFamily.JuegosMesa, ladron.Family);

            Assert.IsTrue(SpecialCardCatalog.TryGet(UnoPlusFourModifier.CardId, out var uno4));
            Assert.AreEqual(CardFamily.JuegosMesa, uno4.Family);

            Assert.IsTrue(SpecialCardCatalog.TryGet(BlackLotusModifier.CardId, out var lotus));
            Assert.AreEqual(CardFamily.TGCAnime, lotus.Family);

            Assert.IsTrue(SpecialCardCatalog.TryGet(LeeroyJenkinsModifier.CardId, out var leeroy));
            Assert.AreEqual(CardFamily.TGCAnime, leeroy.Family);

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

            // Messi es 4 de Copas; con un 7 de Copas debe formar pareja: 20 + 7 + 4 = 31
            var messi = SpecialCardCatalog.CreateMessi();
            var sieteCopas = new CardModel(Suit.Copas, 7);
            var tresEspadas = new CardModel(Suit.Espadas, 3);
            int envitMessi = EnvitCalculator.Calculate(new[] { messi, sieteCopas, tresEspadas });
            Assert.AreEqual(31, envitMessi);
        }

        [Test]
        public void Messi_GanaAutomaticamenteSiVaPerdiendoElDuelo()
        {
            var score = new ScoreBoard(15);
            score.Add(ScoreBoard.Opponent, 2); // Jugador: 0, Rival: 2 -> Jugador va perdiendo
            var context = new TrickContext(score);

            var messi = SpecialCardCatalog.CreateMessi();
            var asEspadas = new CardModel(Suit.Espadas, 1); // La carta más fuerte del juego (100)

            var result = TrickResolver.Resolve(messi, ScoreBoard.Player, asEspadas, ScoreBoard.Opponent, context);

            Assert.IsFalse(result.IsTie);
            Assert.AreEqual(ScoreBoard.Player, result.Winner);
            Assert.IsTrue(result.SpecialMessage.Contains("remontada"));
        }

        [Test]
        public void Messi_NoGanaAutomaticamenteSiVaGanandoOEmpatado()
        {
            var score = new ScoreBoard(15);
            score.Add(ScoreBoard.Player, 2); // Jugador va ganando
            var context = new TrickContext(score);

            var messi = SpecialCardCatalog.CreateMessi(); // Fuerza base equivalente a un 4 (50)
            var sieteEspadas = new CardModel(Suit.Espadas, 7); // Poder 98

            var result = TrickResolver.Resolve(messi, ScoreBoard.Player, sieteEspadas, ScoreBoard.Opponent, context);

            Assert.IsFalse(result.IsTie);
            Assert.AreEqual(ScoreBoard.Opponent, result.Winner);
        }

        [Test]
        public void Creeper_AplicaPenalizacionDeFuerzaALaSiguienteCartaRival()
        {
            var context = new TrickContext();
            var creeper = SpecialCardCatalog.CreateCreeper();
            var asBastos = new CardModel(Suit.Bastos, 1);

            // Baza 1: Creeper pierde
            var res1 = TrickResolver.Resolve(creeper, ScoreBoard.Player, asBastos, ScoreBoard.Opponent, context);
            Assert.AreEqual(ScoreBoard.Opponent, res1.Winner);
            Assert.AreEqual(15, context.GetPendingPowerPenalty(ScoreBoard.Opponent));

            // Baza 2: Rival juega As de Bastos (poder base 99, con penalización -15 pasa a 84)
            // Jugador juega 3 de Oros (poder base 90). 90 > 84 -> ¡Jugador gana la baza!
            var tresOros = new CardModel(Suit.Oros, 3);
            var segundoAsBastos = new CardModel(Suit.Bastos, 1);
            var res2 = TrickResolver.Resolve(tresOros, ScoreBoard.Player, segundoAsBastos, ScoreBoard.Opponent, context);

            Assert.AreEqual(ScoreBoard.Player, res2.Winner);
            Assert.AreEqual(0, context.GetPendingPowerPenalty(ScoreBoard.Opponent)); // Consumida
        }

        [Test]
        public void UnoReverse_InvierteLaComparacionDeFuerzaHaciendoGanarALaCartaMenor()
        {
            var context = new TrickContext();
            var unoReverse = SpecialCardCatalog.CreateUnoReverse();
            var asEspadas = new CardModel(Suit.Espadas, 1); // Poder 100

            // Al jugar UNO Reverse contra As de Espadas, la carta más baja gana (UNO Reverse tiene poder 0 vs 100)
            var result = TrickResolver.Resolve(unoReverse, ScoreBoard.Player, asEspadas, ScoreBoard.Opponent, context);

            Assert.AreEqual(ScoreBoard.Player, result.Winner);
            Assert.IsTrue(result.SpecialMessage.Contains("UNO Reverse"));
        }

        [Test]
        public void Ditto_CopiaLaFuerzaBaseDeLaCartaRivalYProduceParda()
        {
            var context = new TrickContext();
            var ditto = SpecialCardCatalog.CreateDitto();
            var sieteEspadas = new CardModel(Suit.Espadas, 7); // Poder 98

            var result = TrickResolver.Resolve(ditto, ScoreBoard.Player, sieteEspadas, ScoreBoard.Opponent, context);

            Assert.IsTrue(result.IsTie);
            Assert.AreEqual(-1, result.Winner);
            Assert.IsTrue(result.SpecialMessage.Contains("98"));
        }

        [Test]
        public void CaparazonAzul_RestaDosTantosAlRivalSiAventajaPorTresOMas()
        {
            var score = new ScoreBoard(15);
            score.Add(ScoreBoard.Opponent, 5);
            score.Add(ScoreBoard.Player, 1); // Diferencia: 4 (>= 3)
            var context = new TrickContext(score);

            var blueShell = SpecialCardCatalog.CreateBlueShell();
            var tresCopas = new CardModel(Suit.Copas, 3);

            var result = TrickResolver.Resolve(blueShell, ScoreBoard.Player, tresCopas, ScoreBoard.Opponent, context);

            Assert.AreEqual(ScoreBoard.Opponent, result.Winner); // Pierde la baza
            Assert.AreEqual(3, score.OpponentScore); // 5 - 2 = 3
        }

        [Test]
        public void CaparazonAzul_NoRestaTantosSiLaDiferenciaEsMenorA3()
        {
            var score = new ScoreBoard(15);
            score.Add(ScoreBoard.Opponent, 2);
            score.Add(ScoreBoard.Player, 1); // Diferencia: 1 (< 3)
            var context = new TrickContext(score);

            var blueShell = SpecialCardCatalog.CreateBlueShell();
            var tresCopas = new CardModel(Suit.Copas, 3);

            TrickResolver.Resolve(blueShell, ScoreBoard.Player, tresCopas, ScoreBoard.Opponent, context);

            Assert.AreEqual(2, score.OpponentScore); // No cambia
        }

        [Test]
        public void Moneda5050_CaraOtorgaVictoriaInstantanea()
        {
            var score = new ScoreBoard(15);
            // Mock de RNG que devuelve 0 (Cara)
            var deterministicRng = new DeterministicMockRng(0);
            var context = new TrickContext(score, deterministicRng);

            var coinFlip = SpecialCardCatalog.CreateCoinFlip();
            var cuatroOros = new CardModel(Suit.Oros, 4);

            var result = TrickResolver.Resolve(coinFlip, ScoreBoard.Player, cuatroOros, ScoreBoard.Opponent, context);

            Assert.IsTrue(result.InstantMatchOver);
            Assert.AreEqual(ScoreBoard.Player, result.MatchWinner);
            Assert.IsTrue(score.IsFinished);
            Assert.AreEqual(ScoreBoard.Player, score.Winner);
        }

        [Test]
        public void Moneda5050_CruzOtorgaDerrotaInstantanea()
        {
            var score = new ScoreBoard(15);
            // Mock de RNG que devuelve 1 (Cruz)
            var deterministicRng = new DeterministicMockRng(1);
            var context = new TrickContext(score, deterministicRng);

            var coinFlip = SpecialCardCatalog.CreateCoinFlip();
            var cuatroOros = new CardModel(Suit.Oros, 4);

            var result = TrickResolver.Resolve(coinFlip, ScoreBoard.Player, cuatroOros, ScoreBoard.Opponent, context);

            Assert.IsTrue(result.InstantMatchOver);
            Assert.AreEqual(ScoreBoard.Opponent, result.MatchWinner);
            Assert.IsTrue(score.IsFinished);
            Assert.AreEqual(ScoreBoard.Opponent, score.Winner);
        }

        [Test]
        public void LuffyGearFifth_ReutilizaLaFuerzaDeUnaCartaNormalJugadaEnLaMismaMano()
        {
            var context = new TrickContext();

            // En la baza 1, el jugador jugó As de Espadas (fuerza 100)
            var asEspadas = new CardModel(Suit.Espadas, 1);
            var sieteOros = new CardModel(Suit.Oros, 7);
            TrickResolver.Resolve(asEspadas, ScoreBoard.Player, sieteOros, ScoreBoard.Opponent, context);

            // En la baza 2, el jugador juega Luffy Gear Fifth contra un 3 (fuerza 90)
            // Luffy reutiliza la fuerza del As de Espadas (100) y supera al 3 (90)
            var luffy = SpecialCardCatalog.CreateLuffy();
            var tresCopas = new CardModel(Suit.Copas, 3);
            var result = TrickResolver.Resolve(luffy, ScoreBoard.Player, tresCopas, ScoreBoard.Opponent, context);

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
            var context = new TrickContext { CurrentTrickIndex = 2 }; // Tercera baza
            var jordan = SpecialCardCatalog.CreateJordan(); // Poder base 80 -> con bono +20 pasa a 100
            var sieteEspadas = new CardModel(Suit.Espadas, 7); // Poder 98

            var result = TrickResolver.Resolve(jordan, ScoreBoard.Player, sieteEspadas, ScoreBoard.Opponent, context);

            Assert.AreEqual(ScoreBoard.Player, result.Winner);
            Assert.IsTrue(result.SpecialMessage.Contains("Jordan"));
        }

        [Test]
        public void Alcaraz_GanaBonoAlJugarAlResto()
        {
            var context = new TrickContext();
            var alcaraz = SpecialCardCatalog.CreateAlcaraz(); // Poder base 70
            var seisOros = new CardModel(Suit.Oros, 6); // Poder base 70

            // Rival juega primero seis de oros, Alcaraz responde de segundo: +10 bono (70 -> 80)
            var result = TrickResolver.Resolve(seisOros, ScoreBoard.Opponent, alcaraz, ScoreBoard.Player, context);

            Assert.AreEqual(ScoreBoard.Player, result.Winner);
            Assert.IsTrue(result.SpecialMessage.Contains("Alcaraz"));
        }

        [Test]
        public void UnoPlusFour_AplicaPenalizacionDeFuerzaAlRival()
        {
            var context = new TrickContext();
            var uno4 = SpecialCardCatalog.CreateUnoPlusFour();
            var tresOros = new CardModel(Suit.Oros, 3);

            var res1 = TrickResolver.Resolve(uno4, ScoreBoard.Player, tresOros, ScoreBoard.Opponent, context);

            Assert.AreEqual(ScoreBoard.Opponent, res1.Winner);
            Assert.AreEqual(20, context.GetPendingPowerPenalty(ScoreBoard.Opponent));
        }

        [Test]
        public void BlackLotus_OtorgaBonoAlRestoDeLaMano()
        {
            var context = new TrickContext();
            var lotus = SpecialCardCatalog.CreateBlackLotus();
            var tresOros = new CardModel(Suit.Oros, 3);

            // Baza 1: Loto se sacrifica
            var res1 = TrickResolver.Resolve(lotus, ScoreBoard.Player, tresOros, ScoreBoard.Opponent, context);
            Assert.AreEqual(ScoreBoard.Opponent, res1.Winner);
            Assert.AreEqual(15, context.GetPendingPowerBonus(ScoreBoard.Player));

            // Baza 2: Jugador juega 6 de Oros (poder 70 + 15 bono = 85) contra 7 de Copas (poder 80) -> ¡Gana!
            var seisOros = new CardModel(Suit.Oros, 6);
            var sieteCopas = new CardModel(Suit.Copas, 7);
            var res2 = TrickResolver.Resolve(seisOros, ScoreBoard.Player, sieteCopas, ScoreBoard.Opponent, context);

            Assert.AreEqual(ScoreBoard.Player, res2.Winner);
        }

        [Test]
        public void LeeroyJenkins_GanaBonoEnPrimeraBaza()
        {
            var context = new TrickContext { CurrentTrickIndex = 0 }; // Primera baza
            var leeroy = SpecialCardCatalog.CreateLeeroy(); // 80 + 15 = 95
            var tresOros = new CardModel(Suit.Oros, 3); // Poder 90

            var result = TrickResolver.Resolve(leeroy, ScoreBoard.Player, tresOros, ScoreBoard.Opponent, context);

            Assert.AreEqual(ScoreBoard.Player, result.Winner);
            Assert.IsTrue(result.SpecialMessage.Contains("LEEEEROY"));
        }

        [Test]
        public void MuhammadAli_GanaFuerzaTrasPerderBaza()
        {
            var context = new TrickContext { LastTrickWinner = ScoreBoard.Opponent }; // Perdió la baza previa
            var aliCard = SpecialCardCatalog.CreateMuhammadAli();
            var cuatroOros = new CardModel(Suit.Oros, 4); // Poder 50
            var cincoCopas = new CardModel(Suit.Copas, 5); // Poder 60

            // Cuatro de Oros con Ali como Rey / pasivo: 50 + 10 = 60 -> Parda contra cincoCopas
            var res = TrickResolver.Resolve(cuatroOros, ScoreBoard.Player, cincoCopas, ScoreBoard.Opponent, context);
            // El modificador de Ali se puede invocar en ModifyPower
            int powerWithAli = aliCard.Modifier.ModifyPower(cuatroOros, cincoCopas, ScoreBoard.Player, context, 50);
            Assert.AreEqual(60, powerWithAli);
        }

        [Test]
        public void AlonsoPitstop_SacrificaPrimeraBaza_YOtorgaBonoEnSegunda()
        {
            var context = new TrickContext { CurrentTrickIndex = 0 };
            var alonso = SpecialCardCatalog.CreateAlonso();
            var cuatroOros = new CardModel(Suit.Oros, 4);

            var res1 = TrickResolver.Resolve(alonso, ScoreBoard.Player, cuatroOros, ScoreBoard.Opponent, context);
            Assert.AreEqual(ScoreBoard.Opponent, res1.Winner);
            Assert.AreEqual(10, context.GetPendingPowerBonus(ScoreBoard.Player));

            context.CurrentTrickIndex = 1;
            var cincoOros = new CardModel(Suit.Oros, 5); // Base 60 + 10 = 70
            var seisCopas = new CardModel(Suit.Copas, 6); // Base 70
            var res2 = TrickResolver.Resolve(cincoOros, ScoreBoard.Player, seisCopas, ScoreBoard.Opponent, context);
            Assert.IsTrue(res2.IsTie); // 70 vs 70 parda
        }

        [Test]
        public void NadalComeback_GanaBonoYLimpiaPenalizacionTrasPerderBaza()
        {
            var context = new TrickContext { LastTrickWinner = ScoreBoard.Opponent };
            context.SetPendingPowerPenalty(ScoreBoard.Player, 15);

            var nadal = SpecialCardCatalog.CreateNadal();
            int power = nadal.Modifier.ModifyPower(nadal, null, ScoreBoard.Player, context, 110);
            Assert.AreEqual(120, power); // 110 + 10
            Assert.AreEqual(0, context.GetPendingPowerPenalty(ScoreBoard.Player)); // Penalización limpiada
        }

        [Test]
        public void BilesRoutine_AlcanzaPoderPerfecto101()
        {
            var context = new TrickContext();
            var biles = SpecialCardCatalog.CreateBiles();
            var asEspadas = new CardModel(Suit.Espadas, 1); // Base 100

            var res = TrickResolver.Resolve(biles, ScoreBoard.Player, asEspadas, ScoreBoard.Opponent, context);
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
            var context = new TrickContext();
            var violet = SpecialCardCatalog.CreateViolet();
            var cuatroOros = new CardModel(Suit.Oros, 4);

            TrickResolver.Resolve(violet, ScoreBoard.Player, cuatroOros, ScoreBoard.Opponent, context);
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
        }

        [Test]
        public void ArceusMultitype_ExisteEnCatalogoConModificador()
        {
            Assert.IsTrue(SpecialCardCatalog.TryGet(ArceusMultitypeModifier.CardId, out var arceus));
            Assert.IsNotNull(arceus.Modifier);
            Assert.AreEqual(CardFamily.TGCAnime, arceus.Family);
        }

        [Test]
        public void DullahanMark_AplicaPenalizacionSiRivalGana()
        {
            var context = new TrickContext();
            var dullahan = SpecialCardCatalog.CreateDullahan(); // Poder 90
            var asEspadas = new CardModel(Suit.Espadas, 1); // As de Espadas poder 140 -> Gana rival

            var res = TrickResolver.Resolve(dullahan, ScoreBoard.Player, asEspadas, ScoreBoard.Opponent, context);
            Assert.AreEqual(ScoreBoard.Opponent, res.Winner);
            Assert.AreEqual(25, context.GetPendingPowerPenalty(ScoreBoard.Opponent));
        }

        [Test]
        public void QuetzalcoatlRenewal_Baza3_BonificaPoderYEnvit()
        {
            var context = new TrickContext { CurrentTrickIndex = 2 };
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
            var context = new TrickContext();
            var uno2 = SpecialCardCatalog.CreateUnoPlusTwo();
            var cuatroOros = new CardModel(Suit.Oros, 4);

            var res = TrickResolver.Resolve(uno2, ScoreBoard.Player, cuatroOros, ScoreBoard.Opponent, context);
            Assert.AreEqual(10, context.GetPendingPowerPenalty(ScoreBoard.Opponent));
        }

        [Test]
        public void QuesitoTrivial_BonificaEnvitPorFamiliasDistintas()
        {
            var context = new TrickContext();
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
            var context = new TrickContext { CurrentTrickIndex = 0 };
            context.SetLastHandLastSuit(ScoreBoard.Player, Suit.Espadas);

            var jorm = SpecialCardCatalog.CreateJormungandr();
            var cincoEspadas = new CardModel(Suit.Espadas, 5);
            int power = jorm.Modifier.ModifyPower(cincoEspadas, null, ScoreBoard.Player, context, 60);
            Assert.AreEqual(70, power);
        }

        [Test]
        public void Glaucus_RobaBonoTemporalDeFuerzaRival()
        {
            var context = new TrickContext();
            context.SetPendingPowerBonus(ScoreBoard.Opponent, 15);

            var glaucus = SpecialCardCatalog.CreateGlaucus(); // Base 50 + 15 robado = 65
            var cincoCopas = new CardModel(Suit.Copas, 5); // Base 60 (sin bono porque fue robado)

            var res = TrickResolver.Resolve(cincoCopas, ScoreBoard.Opponent, glaucus, ScoreBoard.Player, context);
            Assert.AreEqual(ScoreBoard.Player, res.Winner);
            Assert.AreEqual(0, context.GetPendingPowerBonus(ScoreBoard.Opponent));
        }

        [Test]
        public void Mimic_ActivaConservacionDeManoYBonoAlPerder()
        {
            var context = new TrickContext();
            var mimic = SpecialCardCatalog.CreateMimic(); // Base 60
            var asEspadas = new CardModel(Suit.Espadas, 1); // Base 100

            var res = TrickResolver.Resolve(mimic, ScoreBoard.Player, asEspadas, ScoreBoard.Opponent, context);
            Assert.AreEqual(ScoreBoard.Opponent, res.Winner);
            Assert.IsTrue(context.ShouldPreserveHandOnLoss(ScoreBoard.Player));
            Assert.AreEqual(10, context.GetPendingPowerBonus(ScoreBoard.Player));
        }

        [Test]
        public void Dementor_DrenaEnvitRivalACambioDeFuerzaPropia()
        {
            var context = new TrickContext();
            var dementor = SpecialCardCatalog.CreateDementor();
            var mod = (DementorDrainModifier)dementor.Modifier;

            mod.ActivateBeforeEnvit(ScoreBoard.Player, context);
            Assert.AreEqual(-2, context.GetPendingEnvitDelta(ScoreBoard.Opponent));
            Assert.AreEqual(60, mod.ModifyPower(dementor, null, ScoreBoard.Player, context, 70));
            Assert.AreEqual(25, mod.ModifyEnvitPoints(dementor, ScoreBoard.Opponent, context, 27));
        }

        [Test]
        public void Fenix_AlGanarBazaRecuperaHabilidadYPreparaBono()
        {
            var context = new TrickContext();
            var fenix = SpecialCardCatalog.CreateFenix(); // Base 80
            var cuatroOros = new CardModel(Suit.Oros, 4); // Base 50

            var res = TrickResolver.Resolve(fenix, ScoreBoard.Player, cuatroOros, ScoreBoard.Opponent, context);
            Assert.AreEqual(ScoreBoard.Player, res.Winner);
            Assert.IsTrue(context.HasRecoveredDuelAbility(ScoreBoard.Player));
            Assert.AreEqual(10, context.GetPendingPowerBonus(ScoreBoard.Player));
        }

        [Test]
        public void Hidra_CreceConDerrotasHastaMaximoDeMas20()
        {
            var context = new TrickContext();
            var hidra = SpecialCardCatalog.CreateHidra(); // Base 50
            var asEspadas = new CardModel(Suit.Espadas, 1);

            TrickResolver.Resolve(hidra, ScoreBoard.Player, asEspadas, ScoreBoard.Opponent, context);
            Assert.AreEqual(60, hidra.Modifier.ModifyPower(hidra, null, ScoreBoard.Player, context, 50));

            TrickResolver.Resolve(hidra, ScoreBoard.Player, asEspadas, ScoreBoard.Opponent, context);
            Assert.AreEqual(70, hidra.Modifier.ModifyPower(hidra, null, ScoreBoard.Player, context, 50));

            // Tercera derrota no supera el tope de +20
            TrickResolver.Resolve(hidra, ScoreBoard.Player, asEspadas, ScoreBoard.Opponent, context);
            Assert.AreEqual(70, hidra.Modifier.ModifyPower(hidra, null, ScoreBoard.Player, context, 50));
        }

        [Test]
        public void Basilisco_BloqueaOrdenYMarcaPaloRival()
        {
            var context = new TrickContext();
            var basilisco = SpecialCardCatalog.CreateBasilisco();
            var cincoCopas = new CardModel(Suit.Copas, 5);

            TrickResolver.Resolve(basilisco, ScoreBoard.Player, cincoCopas, ScoreBoard.Opponent, context);
            Assert.IsTrue(context.IsOrderBlocked(ScoreBoard.Opponent));
            Assert.AreEqual(Suit.Copas, context.GetMarkedWeakSuit(ScoreBoard.Opponent));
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
        }

        [Test]
        public void CarolinaMarin_BloqueaPenalizacionRivalTrasGanarBazaAnterior()
        {
            var context = new TrickContext { LastTrickWinner = ScoreBoard.Player };
            context.SetPendingPowerPenalty(ScoreBoard.Player, 20);

            var marin = SpecialCardCatalog.CreateCarolinaMarin(); // Base 60 (protegida)
            var cuatroOros = new CardModel(Suit.Oros, 4); // Base 50

            var res = TrickResolver.Resolve(marin, ScoreBoard.Player, cuatroOros, ScoreBoard.Opponent, context);
            Assert.AreEqual(ScoreBoard.Player, res.Winner); // Sin escudo habría bajado a 40 y perdido
        }

        [Test]
        public void TonyHawk_TerceraFamiliaDistintaSeguidasOtorgaMas10()
        {
            var context = new TrickContext();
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
            var context = new TrickContext();
            var faker = SpecialCardCatalog.CreateFaker(); // Base 80
            ((FakerReadModifier)faker.Modifier).PredictedSuit = Suit.Espadas;
            var tresEspadas = new CardModel(Suit.Espadas, 3); // Base 90

            // Faker abre y acierta Espadas: 80 + 20 = 100 > 90
            var res = TrickResolver.Resolve(faker, ScoreBoard.Player, tresEspadas, ScoreBoard.Opponent, context);
            Assert.AreEqual(ScoreBoard.Player, res.Winner);
        }

        [Test]
        public void UsainBolt_AlAbrirPrimeraBazaGanaMas10()
        {
            var context = new TrickContext { CurrentTrickIndex = 0 };
            var bolt = SpecialCardCatalog.CreateUsainBolt(); // Base 50 + 10 = 60
            var cincoCopas = new CardModel(Suit.Copas, 5); // Base 60

            var res = TrickResolver.Resolve(bolt, ScoreBoard.Player, cincoCopas, ScoreBoard.Opponent, context);
            Assert.IsTrue(res.IsTie); // 60 vs 60
        }

        [Test]
        public void NicolBolas_DesactivaReyRivalAlGanarConTrucAceptado()
        {
            var context = new TrickContext { HasTrucAccepted = true };
            var bolas = SpecialCardCatalog.CreateNicolBolas(); // Base 90
            var cuatroOros = new CardModel(Suit.Oros, 4);

            var res = TrickResolver.Resolve(bolas, ScoreBoard.Player, cuatroOros, ScoreBoard.Opponent, context);
            Assert.AreEqual(ScoreBoard.Player, res.Winner);
            Assert.IsTrue(context.IsKingDisabled(ScoreBoard.Opponent));
        }

        [Test]
        public void Doraemon_UsaHerramientaEscudoUnaVezPorDuelo()
        {
            var context = new TrickContext();
            var doraemon = SpecialCardCatalog.CreateDoraemon();
            var mod = (DoraemonPocketModifier)doraemon.Modifier;

            Assert.IsTrue(mod.UseGadget(ScoreBoard.Player, context, DoraemonGadget.ProtectFirstCard));
            Assert.IsTrue(context.HasPenaltyShield(ScoreBoard.Player));
            Assert.IsFalse(mod.UseGadget(ScoreBoard.Player, context, DoraemonGadget.SwapCard)); // Ya gastado
        }

        [Test]
        public void Musashi_IgnoraBonosYPenalizacionesTemporalesEnLaBaza()
        {
            var context = new TrickContext();
            context.SetPendingPowerBonus(ScoreBoard.Opponent, 30); // Rival tiene +30 pendiente

            var musashi = SpecialCardCatalog.CreateMusashi(); // Base 80
            var seisOros = new CardModel(Suit.Oros, 6); // Base 70 (sin Musashi sería 100)

            var res = TrickResolver.Resolve(musashi, ScoreBoard.Player, seisOros, ScoreBoard.Opponent, context);
            Assert.AreEqual(ScoreBoard.Player, res.Winner); // 80 > 70 en duelo puro
        }

        [Test]
        public void DioBrando_DetieneSiguienteEfectoRival()
        {
            var context = new TrickContext();
            var dio = SpecialCardCatalog.CreateDio();
            var cuatroOros = new CardModel(Suit.Oros, 4);

            TrickResolver.Resolve(dio, ScoreBoard.Player, cuatroOros, ScoreBoard.Opponent, context);
            Assert.IsTrue(context.IsNextEffectDelayed(ScoreBoard.Opponent));

            // Rival intenta jugar Creeper, pero Dio detiene su explosión
            var creeper = SpecialCardCatalog.CreateCreeper();
            var cincoCopas = new CardModel(Suit.Copas, 5);
            TrickResolver.Resolve(cincoCopas, ScoreBoard.Player, creeper, ScoreBoard.Opponent, context);
            Assert.AreEqual(0, context.GetPendingPowerPenalty(ScoreBoard.Player));
        }

        [Test]
        public void Magikarp_EvolucionaAGyaradosTrasDosDerrotas()
        {
            var context = new TrickContext();
            var magikarp = SpecialCardCatalog.CreateMagikarp(); // Base 50
            var tresOros = new CardModel(Suit.Oros, 3); // Base 90

            TrickResolver.Resolve(magikarp, ScoreBoard.Player, tresOros, ScoreBoard.Opponent, context);
            TrickResolver.Resolve(magikarp, ScoreBoard.Player, tresOros, ScoreBoard.Opponent, context);
            Assert.IsTrue(((MagikarpEvolutionModifier)magikarp.Modifier).IsGyarados);

            // Ahora como Gyarados (99) vence al 3 de Oros (90)
            var res = TrickResolver.Resolve(magikarp, ScoreBoard.Player, tresOros, ScoreBoard.Opponent, context);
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
            var context = new TrickContext();
            var rudeus = SpecialCardCatalog.CreateRudeus();
            var cuatroOros = new CardModel(Suit.Oros, 4);

            TrickResolver.Resolve(rudeus, ScoreBoard.Player, cuatroOros, ScoreBoard.Opponent, context);
            Assert.AreEqual(3, context.GetPremonitionTurns(ScoreBoard.Player));
        }

        [Test]
        public void Exodia_CincoPiezasDistintasOtorganVictoriaInstantanea()
        {
            var score = new ScoreBoard(15);
            score.Add(ScoreBoard.Opponent, 14); // Rival a 1 punto de ganar
            var context = new TrickContext(score);
            var rivalCard = new CardModel(Suit.Oros, 4);

            var pieces = new[]
            {
                SpecialCardCatalog.CreateExodiaHead(),
                SpecialCardCatalog.CreateExodiaLeftArm(),
                SpecialCardCatalog.CreateExodiaRightArm(),
                SpecialCardCatalog.CreateExodiaLeftLeg(),
                SpecialCardCatalog.CreateExodiaRightLeg()
            };

            // Jugar 4 piezas (y repetir una) no debe completar Exodia
            for (int i = 0; i < 4; i++)
            {
                var r = TrickResolver.Resolve(pieces[i], ScoreBoard.Player, rivalCard, ScoreBoard.Opponent, context);
                Assert.IsFalse(r.InstantMatchOver);
            }
            var dup = TrickResolver.Resolve(pieces[0], ScoreBoard.Player, rivalCard, ScoreBoard.Opponent, context);
            Assert.IsFalse(dup.InstantMatchOver);
            Assert.AreEqual(4, context.GetExodiaPieceCount(ScoreBoard.Player));

            // 5ª pieza distinta -> ¡VICTORIA INSTANTÁNEA!
            var finalRes = TrickResolver.Resolve(pieces[4], ScoreBoard.Player, rivalCard, ScoreBoard.Opponent, context);
            Assert.IsTrue(finalRes.InstantMatchOver);
            Assert.AreEqual(ScoreBoard.Player, finalRes.MatchWinner);
            Assert.AreEqual(ScoreBoard.Player, score.Winner);
        }

        [Test]
        public void ReinaAjedrez_SoportaSusTresModos()
        {
            var context = new TrickContext();
            var reina = SpecialCardCatalog.CreateReinaAjedrez();
            var mod = (ReinaAjedrezModifier)reina.Modifier;

            mod.Mode = ChessQueenMode.BoostSelf;
            Assert.AreEqual(90, mod.ModifyPower(reina, null, ScoreBoard.Player, context, 80));

            mod.Mode = ChessQueenMode.AssistNextCard;
            TrickResolver.Resolve(reina, ScoreBoard.Player, new CardModel(Suit.Oros, 4), ScoreBoard.Opponent, context);
            Assert.AreEqual(10, context.GetPendingPowerBonus(ScoreBoard.Player));
        }

        [Test]
        public void SevenWonders_CadenaEpoca1_2_3_OtorgaMas30YEscudo()
        {
            var context = new TrickContext();
            var ep1 = SpecialCardCatalog.CreateSevenWondersEra1();
            var ep2 = SpecialCardCatalog.CreateSevenWondersEra2();
            var ep3 = SpecialCardCatalog.CreateSevenWondersEra3();
            var rivalCard = new CardModel(Suit.Oros, 4);

            TrickResolver.Resolve(ep1, ScoreBoard.Player, rivalCard, ScoreBoard.Opponent, context);
            Assert.IsTrue(context.HasCompletedEra1(ScoreBoard.Player));

            Assert.AreEqual(80, ep2.Modifier.ModifyPower(ep2, rivalCard, ScoreBoard.Player, context, 60)); // +20
            TrickResolver.Resolve(ep2, ScoreBoard.Player, rivalCard, ScoreBoard.Opponent, context);
            Assert.IsTrue(context.HasCompletedEra2(ScoreBoard.Player));

            Assert.AreEqual(100, ep3.Modifier.ModifyPower(ep3, rivalCard, ScoreBoard.Player, context, 70)); // +30
            TrickResolver.Resolve(ep3, ScoreBoard.Player, rivalCard, ScoreBoard.Opponent, context);
            Assert.IsFalse(context.HasCompletedEra2(ScoreBoard.Player)); // Cadena consumida
        }

        [Test]
        public void GatoExplosivo_PasaBombaAlGanarYDetonaEnTerceraBaza()
        {
            var context = new TrickContext { CurrentTrickIndex = 2 };
            var gato = SpecialCardCatalog.CreateGatoExplosivo(); // Base 90 -> gana y pasa bomba al rival
            var cuatroOros = new CardModel(Suit.Oros, 4);

            var res = TrickResolver.Resolve(gato, ScoreBoard.Player, cuatroOros, ScoreBoard.Opponent, context);
            Assert.AreEqual(ScoreBoard.Player, res.Winner);
            Assert.AreEqual(10, context.GetPendingPowerPenalty(ScoreBoard.Opponent));
        }

        [Test]
        public void Tragaperras_PremiaParejaConMas10YTrioConMas20()
        {
            var context = new TrickContext();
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
            var context = new TrickContext();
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
            var context = new TrickContext();
            var peon = SpecialCardCatalog.CreatePeonAjedrez(); // Base 50
            var mod = (PeonAjedrezModifier)peon.Modifier;
            var rivalDebil = SpecialCardCatalog.CreateExodiaHead(); // Base 0

            TrickResolver.Resolve(peon, ScoreBoard.Player, rivalDebil, ScoreBoard.Opponent, context);
            Assert.IsFalse(mod.IsPromoted);

            TrickResolver.Resolve(peon, ScoreBoard.Player, rivalDebil, ScoreBoard.Opponent, context);
            Assert.IsTrue(mod.IsPromoted);
            Assert.AreEqual(60, mod.ModifyPower(peon, rivalDebil, ScoreBoard.Player, context, 50));
        }

        [Test]
        public void DobleDomino_GanaMas10SiCoincideFuerzaBaseConAnterior()
        {
            var context = new TrickContext();
            var seisOros = new CardModel(Suit.Oros, 6); // Base 70
            var cuatroBastos = new CardModel(Suit.Bastos, 4);
            TrickResolver.Resolve(seisOros, ScoreBoard.Player, cuatroBastos, ScoreBoard.Opponent, context);

            var domino = SpecialCardCatalog.CreateDobleDomino(); // Base 70 + 10 = 80
            var sieteCopas = new CardModel(Suit.Copas, 7); // Base 80
            var res = TrickResolver.Resolve(domino, ScoreBoard.Player, sieteCopas, ScoreBoard.Opponent, context);
            Assert.IsTrue(res.IsTie); // 80 vs 80
        }

        [Test]
        public void DadoD20_CriticoYPifiaFuncionanCorrectamente()
        {
            var d20 = SpecialCardCatalog.CreateDadoD20();
            var mod = (DadoD20Modifier)d20.Modifier;

            // Mock devuelve 19 -> roll = 20 (Crítico +30)
            var ctxCrit = new TrickContext(null, new DeterministicMockRng(19));
            Assert.AreEqual(90, mod.ModifyPower(d20, null, ScoreBoard.Player, ctxCrit, 60));

            // Mock devuelve 0 -> roll = 1 (Pifia -10)
            var ctxFail = new TrickContext(null, new DeterministicMockRng(0));
            Assert.AreEqual(50, mod.ModifyPower(d20, null, ScoreBoard.Player, ctxFail, 60));
        }

        [Test]
        public void RelojArena_CuentaAtrasDe2BazasYOtorgaMas20()
        {
            var context = new TrickContext();
            var reloj = SpecialCardCatalog.CreateRelojArena();
            var c4 = new CardModel(Suit.Oros, 4);

            // Baza 1: se juega Reloj -> inicia cuenta en 2
            TrickResolver.Resolve(reloj, ScoreBoard.Player, c4, ScoreBoard.Opponent, context);
            Assert.AreEqual(2, context.GetHourglassRemaining(ScoreBoard.Player));

            // Baza 2: baja a 1
            TrickResolver.Resolve(c4, ScoreBoard.Player, c4, ScoreBoard.Opponent, context);
            Assert.AreEqual(1, context.GetHourglassRemaining(ScoreBoard.Player));

            // Baza 3: llega a 0 -> otorga +20 de bono para la siguiente carta
            TrickResolver.Resolve(c4, ScoreBoard.Player, c4, ScoreBoard.Opponent, context);
            Assert.AreEqual(0, context.GetHourglassRemaining(ScoreBoard.Player));
            Assert.AreEqual(20, context.GetPendingPowerBonus(ScoreBoard.Player));
        }

        private sealed class DeterministicMockRng : Random
        {
            private readonly int fixedValue;
            public DeterministicMockRng(int fixedValue) => this.fixedValue = fixedValue;
            public override int Next(int maxValue) => fixedValue % maxValue;
        }
    }
}
