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
        public void NadalComeback_GanaBonoSiVaPerdiendoMarcador()
        {
            var scoreBoard = new ScoreBoard(maxPoints: 24);
            scoreBoard.AddPoints(ScoreBoard.Opponent, 5); // Rival va 5 a 0
            var context = new TrickContext(scoreBoard);

            var nadal = SpecialCardCatalog.CreateNadal(); // Base 110 + 25 = 135
            int power = nadal.Modifier.ModifyPower(nadal, null, ScoreBoard.Player, context, 110);
            Assert.AreEqual(135, power);
        }

        [Test]
        public void BilesRoutine_GanaBaza_OtorgaBonoEnvit()
        {
            var context = new TrickContext();
            var biles = SpecialCardCatalog.CreateBiles();
            var cuatroOros = new CardModel(Suit.Oros, 4); // Base 50

            var res = TrickResolver.Resolve(biles, ScoreBoard.Player, cuatroOros, ScoreBoard.Opponent, context);
            Assert.AreEqual(ScoreBoard.Player, res.Winner);
            int envitPoints = biles.Modifier.ModifyEnvitPoints(biles, ScoreBoard.Player, context, 7);
            Assert.AreEqual(12, envitPoints); // 7 + 5 = 12
        }

        [Test]
        public void MagnusCarlsen_ReyPasivo_BonificaJuegosMesa()
        {
            var carlsen = SpecialCardCatalog.CreateCarlsen();
            var cdmCard = new CardModel("CATAN_CARD", "Catán", CardFamily.JuegosMesa, CardRarity.Comun, Suit.Copas, 5, 60, true, 5, null);

            int power = carlsen.Modifier.ModifyPower(cdmCard, null, ScoreBoard.Player, null, 60);
            Assert.AreEqual(65, power); // 60 + 5
        }

        [Test]
        public void VioletLetter_CopiaEnvitRival_YBonifica()
        {
            var context = new TrickContext();
            var rivalCard = new CardModel(Suit.Copas, 7); // Envit 7
            context.RecordCardPlayed(ScoreBoard.Opponent, rivalCard);

            var violet = SpecialCardCatalog.CreateViolet();
            int envitPoints = violet.Modifier.ModifyEnvitPoints(violet, ScoreBoard.Player, context, 6);
            Assert.AreEqual(10, envitPoints); // 7 rival + 3 bono = 10
        }

        [Test]
        public void SubaruNatsuki_RetornoPorLaMuerte_Baza3()
        {
            var context = new TrickContext { CurrentTrickIndex = 2 }; // Baza decisiva
            var subaru = SpecialCardCatalog.CreateSubaru();

            int power = subaru.Modifier.ModifyPower(subaru, null, ScoreBoard.Player, context, 70);
            Assert.AreEqual(85, power); // 70 + 15
        }

        [Test]
        public void ArceusMultitype_BonoUniversal()
        {
            var arceus = SpecialCardCatalog.CreateArceus();
            int power = arceus.Modifier.ModifyPower(arceus, null, ScoreBoard.Player, null, 70);
            Assert.AreEqual(80, power); // 70 + 10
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

        private sealed class DeterministicMockRng : Random
        {
            private readonly int fixedValue;
            public DeterministicMockRng(int fixedValue) => this.fixedValue = fixedValue;
            public override int Next(int maxValue) => fixedValue % maxValue;
        }
    }
}
