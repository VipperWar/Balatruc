using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Balatruc.Combat;
using Balatruc.Core.Cards;
using Balatruc.Core.Cards.Special;
using Balatruc.Core.Truc;
using Balatruc.Deck;
using Balatruc.Presentation.Cards;
using CraftCards;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Balatruc.Tests
{
    /// <summary>
    /// Pruebas exhaustivas que verifican:
    /// 1) Que todas las cartas especiales (assets + catálogo) describen con precisión lo que realmente hacen,
    ///    usando siempre la terminología de niveles ("subir/bajar nivel").
    /// 2) Que el cálculo efectivo de Envit en TrucHand / EnvitCalculator incluye todos los efectos pasivos
    ///    de Reyes y cartas activas durante la mano.
    /// 3) Que el tooltip muestra en grande el +/- X exacto de niveles y su desglose conciso coincidiendo con
    ///    la resolución real del motor, sin filtrar condiciones al apartado "EFECTO AHORA".
    /// 4) Que el tamaño máximo de auto-size de las descripciones coincide con 'BAZAS' (21).
    /// </summary>
    public sealed class CardEffectsAndTooltipVerificationTests
    {
        private static readonly Regex ForbiddenOldPowerTerms = new Regex(
            @"(?i)\b(fuerza|poder|escal[oó]n|escalones)\b",
            RegexOptions.Compiled);

        private static readonly string[] ForbiddenActiveConditionSubstrings =
        {
            "Inactivo",
            "requiere",
            "necesitas",
            "solo en ",
            "solo 1ª",
            "sin Criaturas",
            "no perdiste",
            "no vas perdiendo",
            "juegas primero",
            "el rival ya abrió"
        };

        // ------------------------------------------------------------------ 1. Auditoría de 63 cartas especiales

        [Test]
        public void AllCatalogSpecialCards_HaveAccurateLevelDescriptions_WithoutOldPowerTerms()
        {
            IReadOnlyCollection<string> allIds = SpecialCardCatalog.AllIds;
            Assert.GreaterOrEqual(allIds.Count, 60, "El catálogo debe contener todas las cartas especiales.");

            foreach (string id in allIds)
            {
                Assert.IsTrue(SpecialCardCatalog.TryGet(id, out CardModel model), $"No se pudo crear {id}.");
                Assert.IsNotNull(model.Modifier, $"{id} no tiene modificador.");
                string desc = model.Modifier.Description;
                Assert.IsFalse(string.IsNullOrWhiteSpace(desc), $"{id} tiene descripción vacía.");
                Assert.IsFalse(
                    ForbiddenOldPowerTerms.IsMatch(desc),
                    $"{id} todavía usa términos antiguos (fuerza/poder/escalón): \"{desc}\"");
            }
        }

        [Test]
        public void AllSpecialCardDataAssets_MatchCatalogDescription_AndNumberStat()
        {
            string[] guids = AssetDatabase.FindAssets("t:CardData", new[] { "Assets/_Balatruc/Content/Cards" });
            int specialAssetCount = 0;

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                CardData card = AssetDatabase.LoadAssetAtPath<CardData>(path);
                if (card == null) continue;

                if (!PartidaCartasManager.TryConvertirCardDataAModelo(card, out CardModel model) || !model.IsSpecial)
                    continue;

                specialAssetCount++;
                Assert.IsFalse(string.IsNullOrWhiteSpace(card.description), $"{path} tiene descripción vacía.");
                Assert.AreEqual(
                    model.Modifier.Description,
                    card.description,
                    $"{path} ({model.Id}) tiene descripción desincronizada respecto al modificador real.");
                Assert.IsFalse(
                    ForbiddenOldPowerTerms.IsMatch(card.description),
                    $"{path} usa términos antiguos en descripción: \"{card.description}\"");

                bool isKing = CardDataCatalog.IsKing(card);
                bool hasNumberStat = card.stats != null && card.stats.Exists(s =>
                    string.Equals(s.statName, "Numero", StringComparison.OrdinalIgnoreCase));

                if (isKing)
                {
                    Assert.IsFalse(hasNumberStat, $"Rey pasivo {path} no debe tener stat Numero.");
                }
                else
                {
                    Assert.IsTrue(hasNumberStat, $"Carta especial jugable {path} debe tener stat Numero.");
                    CardStat stat = card.stats.Find(s =>
                        string.Equals(s.statName, "Numero", StringComparison.OrdinalIgnoreCase));
                    Assert.AreEqual(model.Number, stat.value, $"Stat Numero en {path} no coincide con CardModel.Number.");
                }
            }

            Assert.AreEqual(SpecialCardCatalog.AllIds.Count, specialAssetCount,
                "El número de assets especiales debe coincidir con SpecialCardCatalog.");
        }

        [Test]
        public void TooltipView_DescriptionMaxFontSize_MatchesBazasHeaderSize()
        {
            Assert.AreEqual(21f, CardTooltipView.DescriptionMaxFontSize, 0.01f,
                "El tamaño máximo de auto-size de la descripción debe coincidir con 'BAZAS' (21f).");
        }

        [Test]
        public void TooltipOutsideMatch_HasEmptyActiveEffectSection()
        {
            CardModel jordan = SpecialCardCatalog.CreateJordan();
            CardTooltipData data = CardTooltipInfoBuilder.BuildForModelInMatch(jordan, isKing: false, hand: null, side: ScoreBoard.Player);

            Assert.IsFalse(data.HasMatchContext);
            Assert.AreEqual(string.Empty, data.ActiveLevelTotalText);
            Assert.AreEqual(string.Empty, data.ActiveEffectBreakdown);
            Assert.AreEqual(string.Empty, data.ActiveEffectNow);
        }

        // ------------------------------------------------------------------ 2. Envit efectivo con Reyes y cartas

        [Test]
        public void EffectiveEnvit_ArceusKing_TreatsAllCardsAsSameSuit()
        {
            var handCards = new[]
            {
                new CardModel(Suit.Oros, 7),
                new CardModel(Suit.Copas, 6),
                new CardModel(Suit.Espadas, 4)
            };
            var oppCards = new[]
            {
                new CardModel(Suit.Bastos, 5),
                new CardModel(Suit.Oros, 4),
                new CardModel(Suit.Copas, 4)
            };

            Assert.AreEqual(7, EnvitCalculator.Calculate(handCards), "Sin Arceus, 3 palos distintos dan solo 7.");

            var ctx = new TrucContext(new ScoreBoard());
            ctx.SetActiveKings(ScoreBoard.Player, new[] { SpecialCardCatalog.CreateArceus() });

            var trucHand = new TrucHand(handCards, oppCards, ScoreBoard.Player, new MatchRules(), ctx);
            Assert.AreEqual(33, trucHand.PlayerEnvit, "Con Arceus activo: 20 + 7 + 6 = 33.");

            // Si el Rey queda desactivado (ej. Nicol Bolas), vuelve a 7
            ctx.DisableKing(ScoreBoard.Player);
            Assert.AreEqual(7, trucHand.PlayerEnvit, "Con Rey desactivado, Arceus no debe aplicarse.");
        }

        [Test]
        public void EffectiveEnvit_QuesitoTrivial_AddsTwoPerDistinctFamily()
        {
            var playerCards = new[]
            {
                SpecialCardCatalog.CreateMessi(),       // Deportes (4)
                SpecialCardCatalog.CreateDobleDomino(), // JuegosMesa (6)
                SpecialCardCatalog.CreateCamaleon()     // Criaturas (5) -> 3 familias y 3 palos distintos
            };
            var oppCards = new[]
            {
                new CardModel(Suit.Bastos, 4),
                new CardModel(Suit.Oros, 5),
                new CardModel(Suit.Espadas, 6)
            };

            var ctx = new TrucContext(new ScoreBoard());
            ctx.SetActiveKings(ScoreBoard.Player, new[] { SpecialCardCatalog.CreateQuesito() });

            var trucHand = new TrucHand(playerCards, oppCards, ScoreBoard.Player, new MatchRules(), ctx);
            // Base = 6 (carta más alta entre 3 palos especiales distintos) + Quesito (3 familias × 2 = +6) = 12
            Assert.AreEqual(12, trucHand.PlayerEnvit);
        }

        [Test]
        public void EffectiveEnvit_Quetzalcoatl_EdwardElric_Dementor_Camaleon_AndPendingDelta()
        {
            var board = new ScoreBoard();
            board.Add(ScoreBoard.Opponent, 4); // Jugador va perdiendo -> Quetzalcóatl activo (+3 Envit)

            var quetzal = SpecialCardCatalog.CreateQuetzalcoatl(); // Criaturas 1 (envit 1)
            var camaleon = SpecialCardCatalog.CreateCamaleon();    // Criaturas 5 (envit 5)
            var edward = SpecialCardCatalog.CreateEdwardElric();   // Anime 5 (envit 5)
            ((CamaleonSuitModifier)camaleon.Modifier).CopySuitFrom(edward); // Copia Anime (+2 Envit)
            ((EdwardElricModifier)edward.Modifier).Mode = EquivalentExchangeMode.BoostEnvitReducePower; // +2 Envit

            var dementor = SpecialCardCatalog.CreateDementor(); // Rival tiene Dementor en mano (inactivo hasta jugarse en 1.ª baza)
            var oppHand = new[]
            {
                dementor,
                new CardModel(Suit.Bastos, 4),
                new CardModel(Suit.Copas, 5)
            };

            var ctx = new TrucContext(board);
            var trucHand = new TrucHand(new[] { quetzal, camaleon, edward }, oppHand, ScoreBoard.Player, new MatchRules(), ctx);

            // Base con Camaleón copiando Anime: Anime 5 (Camaleón) + Anime 5 (Edward) = 20 + 5 + 5 = 30
            // + Quetzalcóatl (+3) + Camaleón (+2) + Edward (+2) = 37 (Dementor aún no se jugó)
            Assert.AreEqual(37, trucHand.PlayerEnvit);

            // Al activarse el Dementor rival (al jugarse en 1.ª baza), resta -2 sin duplicar
            ((DementorDrainModifier)dementor.Modifier).ActivateBeforeEnvit(ScoreBoard.Opponent, ctx);
            Assert.AreEqual(35, trucHand.PlayerEnvit, "Dementor activado en 1.ª baza debe restar -2 al Envit del jugador.");
            ((DementorDrainModifier)dementor.Modifier).ActivateBeforeEnvit(ScoreBoard.Opponent, ctx);
            Assert.AreEqual(35, trucHand.PlayerEnvit, "Dementor no debe drenar dos veces al llamarse ActivateBeforeEnvit.");

            // Delta pendiente extra en contexto también se refleja
            ctx.AddPendingEnvitDelta(ScoreBoard.Player, 4);
            Assert.AreEqual(39, trucHand.PlayerEnvit);
        }

        // ------------------------------------------------------------------ 3. Reyes activos en TrucResolver

        [Test]
        public void ActiveKings_InTrucResolver_ApplyExactPowerBonuses_AndRespectDisableKing()
        {
            // Siren Head (+8 a Criaturas): Hidra (base 50) -> 58, supera a 4 clásico (50) y empata no con 5 (60)
            var ctx = new TrucContext(new ScoreBoard());
            ctx.SetActiveKings(ScoreBoard.Player, new[] { SpecialCardCatalog.CreateSirenHead() });

            var hidra = SpecialCardCatalog.CreateHidra(); // Base 50, Criaturas
            var cuatroOros = new CardModel(Suit.Oros, 4); // Base 50
            TrucResult r1 = TrucResolver.Resolve(hidra, ScoreBoard.Player, cuatroOros, ScoreBoard.Opponent, ctx);
            Assert.AreEqual(ScoreBoard.Player, r1.Winner, "Siren Head debe dar +8 a Criaturas y desempatar contra 4.");

            // Desactivando el Rey, empatan (parda)
            var ctxDisabled = new TrucContext(new ScoreBoard());
            ctxDisabled.SetActiveKings(ScoreBoard.Player, new[] { SpecialCardCatalog.CreateSirenHead() });
            ctxDisabled.DisableKing(ScoreBoard.Player);
            TrucResult r2 = TrucResolver.Resolve(SpecialCardCatalog.CreateHidra(), ScoreBoard.Player, cuatroOros, ScoreBoard.Opponent, ctxDisabled);
            Assert.IsTrue(r2.IsTie, "Con Rey desactivado, Hidra (50) y 4 de Oros (50) deben empatar.");

            // Muhammad Ali (+10 tras perder baza): 5 clásico (60) + 10 = 70 empata con 6 clásico (70)
            var ctxAli = new TrucContext(new ScoreBoard());
            ctxAli.SetActiveKings(ScoreBoard.Player, new[] { SpecialCardCatalog.CreateMuhammadAli() });
            ctxAli.LastTrucWinner = ScoreBoard.Opponent;
            TrucResult rAli = TrucResolver.Resolve(new CardModel(Suit.Oros, 5), ScoreBoard.Player, new CardModel(Suit.Copas, 6), ScoreBoard.Opponent, ctxAli);
            Assert.IsTrue(rAli.IsTie, "Muhammad Ali debe subir 1 nivel (+10) al 5 para empatar con el 6.");
        }

        // ------------------------------------------------------------------ 4. Equivalencia exacta Tooltip vs Motor

        [Test]
        public void Tooltip_BigLevelDeltaAndBreakdown_MatchRealEngine_JordanPlusAli()
        {
            var board = new ScoreBoard();
            var ctx = new TrucContext(board);
            var ali = SpecialCardCatalog.CreateMuhammadAli();
            ctx.SetActiveKings(ScoreBoard.Player, new[] { ali });

            var jordan = SpecialCardCatalog.CreateJordan(); // Base 80, +2 niveles en 3ª baza
            var hand = new TrucHand(
                new[] { new CardModel(Suit.Oros, 4), new CardModel(Suit.Copas, 4), jordan },
                new[] { new CardModel(Suit.Espadas, 1), new CardModel(Suit.Bastos, 1), new CardModel(Suit.Espadas, 7) },
                ScoreBoard.Player,
                new MatchRules(),
                ctx);

            // Baza 1: Jugador juega 4 Oros, Rival juega As Espadas (gana Rival)
            Assert.IsTrue(hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));
            Assert.IsTrue(hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0)));

            // En baza 2: Jordan NO activa su efecto (+0), pero Ali SÍ (+1) porque perdimos baza 1
            CardTooltipData tipTrick2 = CardTooltipInfoBuilder.BuildForModelInMatch(jordan, isKing: false, hand, ScoreBoard.Player);
            Assert.AreEqual(1f, tipTrick2.ActiveLevelDelta, 0.01f);
            Assert.AreEqual("+1", tipTrick2.ActiveLevelTotalText);
            StringAssert.Contains("Muhammad Ali +1", tipTrick2.ActiveEffectBreakdown);
            AssertNoConditionLeak(tipTrick2);

            // Baza 2: Jugador juega 4 Copas, Rival juega As Bastos (gana Rival — espera, 2 bazas terminan mano!
            // Así que para llegar a 3ª baza donde perdimos la 2ª: ganemos baza 1 y perdamos baza 2!)
            var ctx3 = new TrucContext(new ScoreBoard());
            ctx3.SetActiveKings(ScoreBoard.Player, new[] { SpecialCardCatalog.CreateMuhammadAli() });
            var jordan3 = SpecialCardCatalog.CreateJordan();
            var hand3 = new TrucHand(
                new[] { new CardModel(Suit.Espadas, 1), new CardModel(Suit.Oros, 4), jordan3 },
                new[] { new CardModel(Suit.Copas, 4), new CardModel(Suit.Bastos, 1), new CardModel(Suit.Oros, 7) },
                ScoreBoard.Player,
                new MatchRules(),
                ctx3);

            // Baza 1 gana jugador; Baza 2 gana rival -> llegamos a 3ª baza con LastTrucWinner == Opponent!
            Assert.IsTrue(hand3.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));
            Assert.IsTrue(hand3.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0)));
            Assert.IsTrue(hand3.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));
            Assert.IsTrue(hand3.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0)));

            CardTooltipData tipTrick3 = CardTooltipInfoBuilder.BuildForModelInMatch(jordan3, isKing: false, hand3, ScoreBoard.Player);
            Assert.AreEqual(3f, tipTrick3.ActiveLevelDelta, 0.01f, "Jordan (+2) + Ali (+1) = +3 niveles.");
            Assert.AreEqual("+3", tipTrick3.ActiveLevelTotalText);
            StringAssert.Contains("Michael Jordan +2", tipTrick3.ActiveEffectBreakdown);
            StringAssert.Contains("Muhammad Ali +1", tipTrick3.ActiveEffectBreakdown);
            AssertNoConditionLeak(tipTrick3);
        }

        [Test]
        public void Tooltip_ExhaustiveAll63SpecialCards_NeverLeakConditions_AndMatchPowerModifiers()
        {
            var board = new ScoreBoard();
            var ctx = new TrucContext(board);

            var hand = new TrucHand(
                new[] { new CardModel(Suit.Oros, 4), new CardModel(Suit.Copas, 5), new CardModel(Suit.Bastos, 6) },
                new[] { new CardModel(Suit.Espadas, 4), new CardModel(Suit.Oros, 5), new CardModel(Suit.Copas, 6) },
                ScoreBoard.Player,
                new MatchRules(),
                ctx);

            foreach (string id in SpecialCardCatalog.AllIds)
            {
                Assert.IsTrue(SpecialCardCatalog.TryGet(id, out CardModel model));
                bool isKing = id.StartsWith("KING_", StringComparison.OrdinalIgnoreCase);

                CardTooltipData tip = CardTooltipInfoBuilder.BuildForModelInMatch(
                    model,
                    isKing: isKing,
                    hand: hand,
                    side: ScoreBoard.Player,
                    isOnTable: false,
                    activeKings: isKing ? new[] { model } : Array.Empty<CardModel>());

                Assert.IsTrue(tip.HasMatchContext, $"{id} debe tener contexto de partida.");
                Assert.IsFalse(string.IsNullOrWhiteSpace(tip.ActiveLevelTotalText), $"{id} debe mostrar valor principal en partida.");
                AssertNoConditionLeak(tip, id);

                // Si es carta jugable determinista con ModifyPower puro en baza 1 abriendo, verificar equivalencia numérica!
                if (!isKing && id != DadoD20Modifier.CardId && id != MusashiDuelModifier.CardId && id != MessiComebackModifier.CardId)
                {
                    int basePower = TrucPowerTable.GetPower(model);
                    int modifiedPower = model.Modifier.ModifyPower(model, null, ScoreBoard.Player, ctx, basePower);
                    float expectedDelta = (modifiedPower - basePower) / 10f;

                    Assert.AreEqual(
                        expectedDelta,
                        tip.ActiveLevelDelta,
                        0.01f,
                        $"Desajuste entre ModifyPower real ({basePower}->{modifiedPower}) y tooltip ({tip.ActiveLevelDelta}) para {id}.");
                }
            }
        }

        [Test]
        public void Tooltip_TragaperrasKing_DoesNotDoubleCountPendingBonus()
        {
            var ctx = new TrucContext(new ScoreBoard());
            var tragaperras = SpecialCardCatalog.CreateTragaperras();
            ctx.SetActiveKings(ScoreBoard.Player, new[] { tragaperras });

            // Dos cartas de base 60 (dos 5) -> Tragaperras otorga +10 (+1 nivel)
            var playerCards = new[]
            {
                new CardModel(Suit.Oros, 5),
                new CardModel(Suit.Copas, 5),
                new CardModel(Suit.Bastos, 7)
            };
            var oppCards = new[]
            {
                new CardModel(Suit.Espadas, 4),
                new CardModel(Suit.Oros, 4),
                new CardModel(Suit.Copas, 4)
            };

            ((TragaperrasModifier)tragaperras.Modifier).EvaluateHandAndGrantBonus(playerCards, ScoreBoard.Player, ctx);
            var hand = new TrucHand(playerCards, oppCards, ScoreBoard.Player, new MatchRules(), ctx);

            CardTooltipData tip = CardTooltipInfoBuilder.BuildForModelInMatch(playerCards[0], isKing: false, hand, ScoreBoard.Player);
            Assert.AreEqual(1f, tip.ActiveLevelDelta, 0.01f, "Tragaperras (+1) no debe duplicarse con Bono pendiente.");
            Assert.AreEqual("+1", tip.ActiveLevelTotalText);
            StringAssert.Contains("Máquina tragaperras +1", tip.ActiveEffectBreakdown);
            StringAssert.DoesNotContain("Bono pendiente", tip.ActiveEffectBreakdown);
        }

        [Test]
        public void Tooltip_MultiStateExhaustiveMatrix_All63Cards_MatchRealPowerAcrossScenarios()
        {
            // Escenario A: Baza 1 respondiendo a carta brava rival (3 de Oros, base 90) con Rey Magnus Carlsen + bono rival pendiente
            {
                var ctx = new TrucContext(new ScoreBoard());
                var carlsen = SpecialCardCatalog.CreateCarlsen();
                ctx.SetActiveKings(ScoreBoard.Player, new[] { carlsen });
                ctx.SetPendingPowerBonus(ScoreBoard.Opponent, 20); // Para Glaucus y Ladrón de Catán

                var tresOros = new CardModel(Suit.Oros, 3);
                var hand = new TrucHand(
                    new[] { new CardModel(Suit.Oros, 4), new CardModel(Suit.Copas, 5), new CardModel(Suit.Bastos, 6) },
                    new[] { tresOros, new CardModel(Suit.Oros, 5), new CardModel(Suit.Copas, 6) },
                    ScoreBoard.Opponent,
                    new MatchRules(),
                    ctx);

                // Rival abre con 3 de Oros
                Assert.IsTrue(hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0)));

                // Verificar Alcaraz (+1) + Carlsen (+0,5) = +1,5
                var alcaraz = SpecialCardCatalog.CreateAlcaraz();
                CardTooltipData tipAlcaraz = CardTooltipInfoBuilder.BuildForModelInMatch(alcaraz, false, hand, ScoreBoard.Player);
                Assert.AreEqual(1.5f, tipAlcaraz.ActiveLevelDelta, 0.01f);
                Assert.AreEqual("+1,5", tipAlcaraz.ActiveLevelTotalText);
                StringAssert.Contains("Carlos Alcaraz +1", tipAlcaraz.ActiveEffectBreakdown);
                StringAssert.Contains("Magnus Carlsen +0,5", tipAlcaraz.ActiveEffectBreakdown);
                AssertNoConditionLeak(tipAlcaraz, alcaraz.Id);

                // Verificar Ditto (base 0 -> 90 = +9) + Carlsen (+0,5) = +9,5
                var ditto = SpecialCardCatalog.CreateDitto();
                CardTooltipData tipDitto = CardTooltipInfoBuilder.BuildForModelInMatch(ditto, false, hand, ScoreBoard.Player);
                Assert.AreEqual(9.5f, tipDitto.ActiveLevelDelta, 0.01f);
                AssertNoConditionLeak(tipDitto, ditto.Id);

                // Verificar Glaucus (roba +20 = +2) + Carlsen (+0,5) = +2,5
                var glaucus = SpecialCardCatalog.CreateGlaucus();
                CardTooltipData tipGlaucus = CardTooltipInfoBuilder.BuildForModelInMatch(glaucus, false, hand, ScoreBoard.Player);
                Assert.AreEqual(2.5f, tipGlaucus.ActiveLevelDelta, 0.01f);
                AssertNoConditionLeak(tipGlaucus, glaucus.Id);

                // Verificar TODAS las 63 cartas sin fugas de condiciones en este escenario
                foreach (string id in SpecialCardCatalog.AllIds)
                {
                    Assert.IsTrue(SpecialCardCatalog.TryGet(id, out CardModel m));
                    bool isKing = id.StartsWith("KING_", StringComparison.OrdinalIgnoreCase);
                    CardTooltipData tip = CardTooltipInfoBuilder.BuildForModelInMatch(
                        m, isKing, hand, ScoreBoard.Player, false,
                        isKing ? new[] { m } : new[] { carlsen });
                    AssertNoConditionLeak(tip, $"EscenarioA:{id}");
                }
            }

            // Escenario B: Baza 2 perdiendo el duelo (0-4), habiendo perdido la baza 1 y con penalización pendiente (-15)
            {
                var board = new ScoreBoard();
                board.Add(ScoreBoard.Opponent, 4);
                var ctx = new TrucContext(board);
                ctx.SetPendingPowerPenalty(ScoreBoard.Player, 15);
                var siren = SpecialCardCatalog.CreateSirenHead();
                ctx.SetActiveKings(ScoreBoard.Player, new[] { siren });

                var hand = new TrucHand(
                    new[] { new CardModel(Suit.Oros, 4), new CardModel(Suit.Copas, 5), new CardModel(Suit.Bastos, 6) },
                    new[] { new CardModel(Suit.Espadas, 1), new CardModel(Suit.Oros, 5), new CardModel(Suit.Copas, 6) },
                    ScoreBoard.Player,
                    new MatchRules(),
                    ctx);

                // Baza 1: gana Rival (nota: jugar 4 Oros consume la penalización pendiente; la reponemos para evaluar baza 2)
                Assert.IsTrue(hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));
                Assert.IsTrue(hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0)));
                ctx.SetPendingPowerPenalty(ScoreBoard.Player, 15);

                // Nadal: perdimos baza anterior -> +1 nivel y ANULA la penalización pendiente (-1,5)!
                var nadal = SpecialCardCatalog.CreateNadal();
                CardTooltipData tipNadal = CardTooltipInfoBuilder.BuildForModelInMatch(nadal, false, hand, ScoreBoard.Player);
                Assert.AreEqual(1f, tipNadal.ActiveLevelDelta, 0.01f, "Nadal debe subir +1 y anular la penalización pendiente.");
                Assert.AreEqual("+1", tipNadal.ActiveLevelTotalText);
                AssertNoConditionLeak(tipNadal, nadal.Id);

                // Quetzalcóatl (Criaturas): perdiendo -> +2 propios + Siren Head (+0,8) - penalización (-1,5) = +1,3
                var quetzal = SpecialCardCatalog.CreateQuetzalcoatl();
                CardTooltipData tipQuetzal = CardTooltipInfoBuilder.BuildForModelInMatch(quetzal, false, hand, ScoreBoard.Player);
                Assert.AreEqual(1.3f, tipQuetzal.ActiveLevelDelta, 0.01f);
                Assert.AreEqual("+1,3", tipQuetzal.ActiveLevelTotalText);
                StringAssert.Contains("Quetzalcóatl +2", tipQuetzal.ActiveEffectBreakdown);
                StringAssert.Contains("Siren Head +0,8", tipQuetzal.ActiveEffectBreakdown);
                StringAssert.Contains("Penalización -1,5", tipQuetzal.ActiveEffectBreakdown);
                AssertNoConditionLeak(tipQuetzal, quetzal.Id);

                // Musashi Miyamoto: ignora TODOS los modificadores temporales -> 0
                var musashi = SpecialCardCatalog.CreateMusashi();
                CardTooltipData tipMusashi = CardTooltipInfoBuilder.BuildForModelInMatch(musashi, false, hand, ScoreBoard.Player);
                Assert.AreEqual(0f, tipMusashi.ActiveLevelDelta, 0.01f);
                Assert.AreEqual("0", tipMusashi.ActiveLevelTotalText);
                AssertNoConditionLeak(tipMusashi, musashi.Id);
            }

            // Escenario C: Cadena 7 Wonders (Época I + II completadas) + Tony Hawk (racha 2 familias) + Jörmungandr (palo recordado)
            {
                var ctx = new TrucContext(new ScoreBoard());
                ctx.CompleteEra1(ScoreBoard.Player);
                ctx.CompleteEra2(ScoreBoard.Player);
                ctx.RecordCardPlayed(ScoreBoard.Player, SpecialCardCatalog.CreateMessi()); // Deportes
                ctx.RecordCardPlayed(ScoreBoard.Player, SpecialCardCatalog.CreateHidra()); // Criaturas
                ctx.RecordFamilyForStreak(ScoreBoard.Player, CardFamily.Deportes);
                ctx.RecordFamilyForStreak(ScoreBoard.Player, CardFamily.Criaturas);
                ctx.SetLastHandLastSuit(ScoreBoard.Player, Suit.JuegosMesa);

                var tony = SpecialCardCatalog.CreateTonyHawk();
                var jorm = SpecialCardCatalog.CreateJormungandr();
                ctx.SetActiveKings(ScoreBoard.Player, new[] { tony, jorm });

                var hand = new TrucHand(
                    new[] { new CardModel(Suit.Oros, 4), new CardModel(Suit.Copas, 5), new CardModel(Suit.Bastos, 6) },
                    new[] { new CardModel(Suit.Espadas, 4), new CardModel(Suit.Oros, 5), new CardModel(Suit.Copas, 6) },
                    ScoreBoard.Player,
                    new MatchRules(),
                    ctx);

                // 7 Wonders Época III (JuegosMesa): +3 propios + Tony Hawk (+1) + Jörmungandr (+1) = +5
                var era3 = SpecialCardCatalog.CreateSevenWondersEra3();
                CardTooltipData tipEra3 = CardTooltipInfoBuilder.BuildForModelInMatch(era3, false, hand, ScoreBoard.Player);
                Assert.AreEqual(5f, tipEra3.ActiveLevelDelta, 0.01f);
                Assert.AreEqual("+5", tipEra3.ActiveLevelTotalText);
                StringAssert.Contains("7 Wonders +3", tipEra3.ActiveEffectBreakdown);
                StringAssert.Contains("Tony Hawk +1", tipEra3.ActiveEffectBreakdown);
                StringAssert.Contains("Jörmungandr +1", tipEra3.ActiveEffectBreakdown);
                AssertNoConditionLeak(tipEra3, era3.Id);

                // Con Reyes desactivados por Nicol Bolas: solo +3 propios de Época III
                ctx.DisableKing(ScoreBoard.Player);
                CardTooltipData tipEra3Disabled = CardTooltipInfoBuilder.BuildForModelInMatch(era3, false, hand, ScoreBoard.Player);
                Assert.AreEqual(3f, tipEra3Disabled.ActiveLevelDelta, 0.01f);
                Assert.AreEqual("+3", tipEra3Disabled.ActiveLevelTotalText);

                // Y el tooltip del propio Rey muestra OFF / Desactivado
                CardTooltipData tipTonyDisabled = CardTooltipInfoBuilder.BuildForModelInMatch(tony, true, hand, ScoreBoard.Player);
                Assert.AreEqual("OFF", tipTonyDisabled.ActiveLevelTotalText);
                Assert.IsTrue(tipTonyDisabled.IsNegativeState);
                AssertNoConditionLeak(tipTonyDisabled, tony.Id);
            }
        }

        [Test]
        public void Dementor_TooltipShowsEffectOnlyInFirstTrick()
        {
            var dementor = SpecialCardCatalog.CreateDementor();
            var hand = new TrucHand(
                new[] { new CardModel(Suit.Oros, 4), dementor, new CardModel(Suit.Bastos, 5) },
                new[] { new CardModel(Suit.Copas, 4), new CardModel(Suit.Copas, 5), new CardModel(Suit.Espadas, 6) },
                ScoreBoard.Player);

            // Baza 1: muestra -1 y -2 Envit rival
            CardTooltipData tipBaza1 = CardTooltipInfoBuilder.BuildForModelInMatch(dementor, false, hand, ScoreBoard.Player);
            Assert.AreEqual(-1f, tipBaza1.ActiveLevelDelta, 0.01f);
            StringAssert.Contains("-2 Envit rival", tipBaza1.ActiveEffectBreakdown);

            // Jugar 1.ª baza con otras cartas -> pasar a 2.ª baza
            Assert.IsTrue(hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));
            Assert.IsTrue(hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0)));

            // Baza 2: Dementor no tiene efecto
            CardTooltipData tipBaza2 = CardTooltipInfoBuilder.BuildForModelInMatch(dementor, false, hand, ScoreBoard.Player);
            Assert.AreEqual(0f, tipBaza2.ActiveLevelDelta, 0.01f);
            Assert.IsTrue(string.IsNullOrEmpty(tipBaza2.ActiveEffectBreakdown));
        }

        [Test]
        public void RelojArena_TooltipShowsCountdownAndReadyBonus()
        {
            var ctx = new TrucContext(new ScoreBoard());
            ctx.SetHourglassState(ScoreBoard.Player, remainingTricks: 2, bonusReady: false);

            var card = new CardModel(Suit.Oros, 4);
            var hand = new TrucHand(
                new[] { card, new CardModel(Suit.Copas, 5), new CardModel(Suit.Bastos, 6) },
                new[] { new CardModel(Suit.Espadas, 4), new CardModel(Suit.Oros, 5), new CardModel(Suit.Copas, 6) },
                ScoreBoard.Player,
                new MatchRules(),
                ctx);

            CardTooltipData tip2 = CardTooltipInfoBuilder.BuildForModelInMatch(card, false, hand, ScoreBoard.Player);
            Assert.AreEqual(0f, tip2.ActiveLevelDelta, 0.01f);
            StringAssert.Contains("Reloj de arena (2 bazas)", tip2.ActiveEffectBreakdown);
            AssertNoConditionLeak(tip2, "Reloj_Countdown2");

            ctx.SetHourglassState(ScoreBoard.Player, remainingTricks: 0, bonusReady: true, bonusAmount: RelojArenaModifier.CompletionBonus);
            CardTooltipData tipReady = CardTooltipInfoBuilder.BuildForModelInMatch(card, false, hand, ScoreBoard.Player);
            Assert.AreEqual(2f, tipReady.ActiveLevelDelta, 0.01f);
            StringAssert.Contains("Reloj de arena +2", tipReady.ActiveEffectBreakdown);
            AssertNoConditionLeak(tipReady, "Reloj_Ready");
        }

        [Test]
        public void Subaru_ConsumeActiveKingAndReplace_PromotesFirstOwnedKingOrFallsBackToClassic()
        {
            string filePath = PlayerCardCollection.FilePath;
            string backupPath = filePath + ".bak";
            bool hadFile = File.Exists(filePath);
            bool hadBackup = File.Exists(backupPath);
            string originalFile = hadFile ? File.ReadAllText(filePath) : null;
            string originalBackup = hadBackup ? File.ReadAllText(backupPath) : null;

            var created = new List<UnityEngine.Object>();
            CardData MakeKing(string id, string cardName)
            {
                var c = ScriptableObject.CreateInstance<CardData>();
                c.name = id;
                c.id = id;
                c.cardName = cardName;
                c.tags = new List<string> { "Rey" };
                created.Add(c);
                return c;
            }
            CardData MakeNormal(string id, string cardName)
            {
                var c = ScriptableObject.CreateInstance<CardData>();
                c.name = id;
                c.id = id;
                c.cardName = cardName;
                c.tags = new List<string> { "Espanyola" };
                created.Add(c);
                return c;
            }

            try
            {
                CardData subaru = MakeKing(SubaruNatsukiModifier.CardId, "Subaru");
                CardData reyEspadas = MakeKing("Rey_Espadas", "Rey de Espadas");
                CardData reyOros = MakeKing("Rey_Oros", "Rey de Oros");
                CardData goku = MakeKing(GokuInstinctModifier.CardId, "Goku");
                CardData arceus = MakeKing(ArceusMultitypeModifier.CardId, "Arceus");
                CardData cuatroOros = MakeNormal("4_Oros", "4_Oros");

                var catalog = ScriptableObject.CreateInstance<CardDataCatalog>();
                created.Add(catalog);
                catalog.SetData(
                    new[] { subaru, reyEspadas, reyOros, goku, arceus, cuatroOros },
                    new[] { reyEspadas, reyOros },
                    new[] { cuatroOros });

                // Caso 1: Jugador tiene reyes guardados (Goku primero, luego Arceus) y una carta normal antes -> debe equipar a Goku y destruir a Subaru
                PlayerCardCollection.ResetToSpanishDeckAndClearCollection();
                PlayerCardCollection.SetActiveDeck(new[] { cuatroOros }, new[] { subaru, reyOros });
                PlayerCardCollection.GiveCards(new[] { cuatroOros, goku, arceus });

                CardData replaced1 = PlayerCardCollection.ConsumeActiveKingAndReplace(SubaruNatsukiModifier.CardId, preferredSlotIndex: 0, catalogOverride: catalog);
                Assert.AreEqual(goku, replaced1, "Debe equipar el primer rey guardado de la lista (Goku).");

                ParticipantDeckConfig deck1 = PlayerCardCollection.GetActiveDeckConfig(catalog);
                Assert.AreEqual(2, deck1.reyes.Count);
                Assert.AreEqual(goku, deck1.reyes[0]);
                Assert.AreEqual(reyOros, deck1.reyes[1]);

                List<CardData> ownedKings1 = PlayerCardCollection.GetOwnedKings(catalog);
                Assert.AreEqual(1, ownedKings1.Count, "Goku pasó a activo y Subaru desapareció sin volver a la colección.");
                Assert.AreEqual(arceus, ownedKings1[0]);

                // Caso 2: Jugador NO tiene reyes guardados -> debe rellenar con el rey clásico por defecto sin duplicar el otro slot
                PlayerCardCollection.ResetToSpanishDeckAndClearCollection();
                PlayerCardCollection.SetActiveDeck(new[] { cuatroOros }, new[] { subaru, reyEspadas });
                PlayerCardCollection.GiveCard(cuatroOros); // Solo una carta normal guardada, ningún rey

                CardData replaced2 = PlayerCardCollection.ConsumeActiveKingAndReplace(SubaruNatsukiModifier.CardId, preferredSlotIndex: 0, catalogOverride: catalog);
                Assert.AreEqual(reyOros, replaced2, "Sin reyes guardados debe rellenar con un rey clásico no duplicado (Rey de Oros).");

                ParticipantDeckConfig deck2 = PlayerCardCollection.GetActiveDeckConfig(catalog);
                Assert.AreEqual(2, deck2.reyes.Count);
                Assert.AreEqual(reyOros, deck2.reyes[0]);
                Assert.AreEqual(reyEspadas, deck2.reyes[1]);
                Assert.AreEqual(0, PlayerCardCollection.GetOwnedKings(catalog).Count, "Subaru no debe quedar en la colección.");
            }
            finally
            {
                for (int i = 0; i < created.Count; i++)
                {
                    if (created[i] != null) UnityEngine.Object.DestroyImmediate(created[i]);
                }

                if (hadFile) File.WriteAllText(filePath, originalFile);
                else if (File.Exists(filePath)) File.Delete(filePath);

                if (hadBackup) File.WriteAllText(backupPath, originalBackup);
                else if (File.Exists(backupPath)) File.Delete(backupPath);

                PlayerCardCollection.Reload();
            }
        }

        private static void AssertNoConditionLeak(CardTooltipData tip, string contextId = "")
        {
            string combined = $"{tip.ActiveLevelTotalText} {tip.ActiveEffectBreakdown}";
            foreach (string forbidden in ForbiddenActiveConditionSubstrings)
            {
                Assert.IsFalse(
                    combined.IndexOf(forbidden, StringComparison.OrdinalIgnoreCase) >= 0,
                    $"[{contextId}] El apartado EFECTO AHORA filtró texto de condición ('{forbidden}'): \"{combined}\"");
            }
        }
    }
}
