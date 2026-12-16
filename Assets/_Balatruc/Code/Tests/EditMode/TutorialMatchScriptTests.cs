using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Balatruc.Combat;
using Balatruc.Core.Cards;
using Balatruc.Core.Truc;
using Balatruc.Deck;
using Balatruc.Presentation.Cards;
using Balatruc.Tutorial;
using CraftCards;
using NUnit.Framework;
using UnityEditor.Localization;

namespace Balatruc.Tests.EditMode
{
    /// <summary>
    /// Verifica de principio a fin las 7 manos guionizadas del tutorial (0 → 15 garbanzos),
    /// comprobando reglas reales de TrucHand/TrucResolver/ScoreBoard, el apilamiento de efectos
    /// en CardTooltipInfoBuilder (+3,5 en la Mano 7) y la existencia de todos los assets en CardDataCatalog.
    /// </summary>
    public sealed class TutorialMatchScriptTests
    {
        [Test]
        public void AllTutorialCardsExistInCatalog()
        {
            CardDataCatalog catalog = CardDataCatalog.Instance;
            Assert.IsNotNull(catalog, "CardDataCatalog debe existir en Resources.");

            string[] keys =
            {
                "As_Espadas", "As_Bastos",
                "7_Espadas", "7_Oros", "7_Copas", "7_Bastos",
                "3_Espadas", "3_Oros", "3_Copas", "3_Bastos",
                "6_Espadas", "6_Oros", "6_Copas", "6_Bastos",
                "5_Espadas", "5_Oros", "5_Copas", "5_Bastos",
                "4_Oros", "4_Copas", "4_Bastos",
                "DEP_BOLT_START", "SPC_UNO_REVERSE", "DEP_ALONSO_PITSTOP",
                "DEP_ALCARAZ_RETURN", "DEP_JORDAN_CLUTCH",
                "KING_MUHAMMAD_ALI", "KING_MAGNUS_CARLSEN"
            };

            for (int i = 0; i < keys.Length; i++)
            {
                CardData card = catalog.Find(keys[i]);
                Assert.IsNotNull(card, $"Falta la carta '{keys[i]}' en CardDataCatalog.");
            }
        }

        [Test]
        public void EveryLineIsInTheUiTableInAllLanguages()
        {
            string source = File.ReadAllText("Assets/_Balatruc/Code/Tutorial/TutorialMatchController.cs");
            var keys = new HashSet<string> { "speaker" };
            foreach (Match match in Regex.Matches(source, "\"((?:[1-7]|end)\\.[a-z.]+|continue|understood|trucar\\.hint)\""))
                keys.Add(match.Groups[1].Value);
            Assert.Greater(keys.Count, 100, "No se han encontrado las claves del guion.");

            foreach (var table in LocalizationEditorSettings.GetStringTableCollection("UI").StringTables)
                foreach (string key in keys)
                    Assert.IsFalse(string.IsNullOrWhiteSpace(table.GetEntry(TutorialMatchOverlayView.KeyPrefix + key)?.Value),
                                   $"Falta {TutorialMatchOverlayView.KeyPrefix}{key} en {table.LocaleIdentifier.Code}.");
        }

        [Test]
        public void SevenHandTutorialScriptReachesExact15To2AndStacksEffects()
        {
            var rules = MatchRules.Default;
            var board = new ScoreBoard(15);

            // ---------------- MANO 1: Bases y Parda (0-0 -> 1-0) ----------------
            var hand1 = new TrucHand(
                new[] { new CardModel(Suit.Espadas, 1), new CardModel(Suit.Copas, 6), new CardModel(Suit.Oros, 4) },
                new[] { new CardModel(Suit.Oros, 7), new CardModel(Suit.Bastos, 6), new CardModel(Suit.Espadas, 5) },
                ScoreBoard.Player, rules, new TrucContext(board));

            Assert.IsTrue(hand1.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));   // As Espadas
            Assert.IsTrue(hand1.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0))); // 7 Oros -> gana Jugador
            Assert.AreEqual(ScoreBoard.Player, hand1.TrucWinners[0]);

            Assert.IsTrue(hand1.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));   // 6 Copas
            Assert.IsTrue(hand1.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0))); // 6 Bastos -> Parda
            Assert.AreEqual(-1, hand1.TrucWinners[1]);

            Assert.IsTrue(hand1.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));   // 4 Oros
            Assert.IsTrue(hand1.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0))); // 5 Espadas -> gana mano Jugador por 1.ª baza
            Assert.AreEqual(HandPhase.Finished, hand1.Phase);
            Assert.AreEqual(ScoreBoard.Player, hand1.Winner);
            board.ApplyHand(hand1);
            Assert.AreEqual(1, board.PlayerScore);
            Assert.AreEqual(0, board.OpponentScore);

            // ---------------- MANO 2: Envit 33, Torne y Truc (1-0 -> 6-0) ----------------
            var hand2 = new TrucHand(
                new[] { new CardModel(Suit.Copas, 7), new CardModel(Suit.Copas, 6), new CardModel(Suit.Oros, 3) },
                new[] { new CardModel(Suit.Bastos, 7), new CardModel(Suit.Bastos, 5), new CardModel(Suit.Bastos, 1) },
                ScoreBoard.Opponent, rules, new TrucContext(board));

            Assert.AreEqual(33, hand2.PlayerEnvit);
            Assert.AreEqual(32, hand2.OpponentEnvit);

            Assert.IsTrue(hand2.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0))); // 7 Bastos
            Assert.IsTrue(hand2.TryApply(PlayerAction.CallEnvit(ScoreBoard.Player, EnvitLevel.Envit)));
            Assert.IsTrue(hand2.TryApply(PlayerAction.CallEnvit(ScoreBoard.Opponent, EnvitLevel.Torne)));
            Assert.IsTrue(hand2.TryApply(PlayerAction.Accept(ScoreBoard.Player)));        // Vull Torne (+3 Jugador)
            Assert.AreEqual(ScoreBoard.Player, hand2.EnvitWinner);
            Assert.AreEqual(3, hand2.EnvitPointsAwarded);

            Assert.IsTrue(hand2.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 2)));   // 3 Oros > 7 Bastos
            Assert.IsTrue(hand2.TryApply(PlayerAction.CallTruc(ScoreBoard.Player)));      // Trucar (2)
            Assert.IsTrue(hand2.TryApply(PlayerAction.Accept(ScoreBoard.Opponent)));      // Vull
            Assert.IsTrue(hand2.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));   // 7 Copas
            Assert.IsTrue(hand2.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 1))); // As Bastos > 7 Copas
            Assert.IsTrue(hand2.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0))); // 5 Bastos
            Assert.IsTrue(hand2.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));   // 6 Copas > 5 Bastos
            Assert.AreEqual(HandPhase.Finished, hand2.Phase);
            board.ApplyHand(hand2);
            Assert.AreEqual(6, board.PlayerScore);
            Assert.AreEqual(0, board.OpponentScore);

            // ---------------- MANO 3: Umbrales, No vull y M'en vaig (6-0 -> 6-2) ----------------
            var hand3 = new TrucHand(
                new[] { new CardModel(Suit.Bastos, 4), new CardModel(Suit.Oros, 5), new CardModel(Suit.Espadas, 6) },
                new[] { new CardModel(Suit.Espadas, 7), new CardModel(Suit.Espadas, 1), new CardModel(Suit.Copas, 3) },
                ScoreBoard.Player, rules, new TrucContext(board));

            Assert.AreEqual(6, hand3.PlayerEnvit);
            Assert.IsTrue(hand3.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));   // 4 Bastos
            Assert.IsTrue(hand3.TryApply(PlayerAction.CallEnvit(ScoreBoard.Opponent, EnvitLevel.Envit)));
            Assert.IsTrue(hand3.TryApply(PlayerAction.Reject(ScoreBoard.Player)));        // No vull Envit (+1 Rival)
            Assert.IsTrue(hand3.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0))); // 7 Espadas > 4 Bastos
            Assert.IsTrue(hand3.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0))); // As Espadas
            Assert.IsTrue(hand3.TryApply(PlayerAction.Fold(ScoreBoard.Player)));          // M'en vaig (+1 Rival)
            Assert.AreEqual(HandPhase.Finished, hand3.Phase);
            board.ApplyHand(hand3);
            Assert.AreEqual(6, board.PlayerScore);
            Assert.AreEqual(2, board.OpponentScore);

            // ---------------- MANO 4: El Farol (6-2 -> 7-2) ----------------
            var hand4 = new TrucHand(
                new[] { new CardModel(Suit.Espadas, 7), new CardModel(Suit.Copas, 4), new CardModel(Suit.Bastos, 5) },
                new[] { new CardModel(Suit.Oros, 6), new CardModel(Suit.Copas, 7), new CardModel(Suit.Bastos, 3) },
                ScoreBoard.Opponent, rules, new TrucContext(board));

            Assert.IsTrue(hand4.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0))); // 6 Oros
            Assert.IsTrue(hand4.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));   // 7 Espadas > 6 Oros
            Assert.IsTrue(hand4.TryApply(PlayerAction.CallTruc(ScoreBoard.Player)));      // Farol!
            Assert.IsTrue(hand4.TryApply(PlayerAction.Reject(ScoreBoard.Opponent)));      // No vull (+1 Jugador)
            Assert.AreEqual(HandPhase.Finished, hand4.Phase);
            board.ApplyHand(hand4);
            Assert.AreEqual(7, board.PlayerScore);
            Assert.AreEqual(2, board.OpponentScore);

            // ---------------- MANO 5: Cartas Especiales (7-2 -> 9-2) ----------------
            var bolt = SpecialCardCatalog.CreateUsainBolt();
            var unoReverse = SpecialCardCatalog.CreateUnoReverse();
            var rivalAlcaraz = SpecialCardCatalog.CreateAlcaraz();
            var hand5 = new TrucHand(
                new[] { bolt, new CardModel(Suit.Oros, 6), unoReverse },
                new[] { new CardModel(Suit.Copas, 4), rivalAlcaraz, new CardModel(Suit.Espadas, 1) },
                ScoreBoard.Player, rules, new TrucContext(board));

            // Verificar tooltip de Bolt en 1.ª baza (+1)
            CardTooltipData boltTip = CardTooltipInfoBuilder.BuildForModelInMatch(bolt, false, hand5, ScoreBoard.Player);
            Assert.AreEqual("+1", boltTip.ActiveLevelTotalText);

            Assert.IsTrue(hand5.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));   // Bolt (50+10=60)
            Assert.IsTrue(hand5.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0))); // 4 Copas (50) -> gana Jugador
            Assert.AreEqual(ScoreBoard.Player, hand5.TrucWinners[0]);

            Assert.IsTrue(hand5.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));   // 6 Oros (70)
            Assert.IsTrue(hand5.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0))); // Alcaraz (70+10=80) -> gana Rival
            Assert.AreEqual(ScoreBoard.Opponent, hand5.TrucWinners[1]);

            Assert.IsTrue(hand5.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0))); // As Espadas (100)
            Assert.IsTrue(hand5.TryApply(PlayerAction.CallTruc(ScoreBoard.Player)));
            Assert.IsTrue(hand5.TryApply(PlayerAction.Accept(ScoreBoard.Opponent)));
            Assert.IsTrue(hand5.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));   // UNO Reverse (0 vs 100 invertido -> gana Jugador!)
            Assert.AreEqual(HandPhase.Finished, hand5.Phase);
            Assert.AreEqual(ScoreBoard.Player, hand5.Winner);
            board.ApplyHand(hand5);
            Assert.AreEqual(9, board.PlayerScore);
            Assert.AreEqual(2, board.OpponentScore);

            // ---------------- MANO 6: 1.er Rey Muhammad Ali (9-2 -> 11-2) ----------------
            var ali = SpecialCardCatalog.CreateMuhammadAli();
            var ctx6 = new TrucContext(board);
            ctx6.SetActiveKings(ScoreBoard.Player, new[] { ali });
            var tresBastos = new CardModel(Suit.Bastos, 3);
            var hand6 = new TrucHand(
                new[] { new CardModel(Suit.Copas, 4), tresBastos, new CardModel(Suit.Oros, 7) },
                new[] { new CardModel(Suit.Espadas, 5), new CardModel(Suit.Oros, 3), new CardModel(Suit.Copas, 7) },
                ScoreBoard.Opponent, rules, ctx6);

            Assert.IsTrue(hand6.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0))); // 5 Espadas (60)
            Assert.IsTrue(hand6.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));   // 4 Copas (50) -> pierde Baza 1 (activa Ali!)
            Assert.AreEqual(ScoreBoard.Opponent, hand6.TrucWinners[0]);

            // Verificar que un 3 (+1 nivel de Ali = 100) NO vence al 7 de Espadas (110)
            var checkCtx = new TrucContext { LastTrucWinner = ScoreBoard.Opponent };
            checkCtx.SetActiveKings(ScoreBoard.Player, new[] { ali });
            var vsSieteEspadas = TrucResolver.Resolve(new CardModel(Suit.Espadas, 7), ScoreBoard.Opponent, new CardModel(Suit.Bastos, 3), ScoreBoard.Player, checkCtx);
            Assert.AreEqual(ScoreBoard.Opponent, vsSieteEspadas.Winner, "Un 3 con +1 nivel (100 = 7 de Oros) debe perder contra el 7 de Espadas (110).");

            Assert.IsTrue(hand6.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0))); // 3 Oros (90)
            CardTooltipData tresTip = CardTooltipInfoBuilder.BuildForModelInMatch(tresBastos, false, hand6, ScoreBoard.Player);
            Assert.AreEqual("+1", tresTip.ActiveLevelTotalText);

            Assert.IsTrue(hand6.TryApply(PlayerAction.CallTruc(ScoreBoard.Player)));
            Assert.IsTrue(hand6.TryApply(PlayerAction.Accept(ScoreBoard.Opponent)));
            Assert.IsTrue(hand6.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));   // 3 Bastos (90+10=100 > 90!)
            Assert.AreEqual(ScoreBoard.Player, hand6.TrucWinners[1]);

            Assert.IsTrue(hand6.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));   // 7 Oros (100)
            Assert.IsTrue(hand6.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0))); // 7 Copas (80)
            Assert.AreEqual(HandPhase.Finished, hand6.Phase);
            Assert.AreEqual(ScoreBoard.Player, hand6.Winner);
            board.ApplyHand(hand6);
            Assert.AreEqual(11, board.PlayerScore);
            Assert.AreEqual(2, board.OpponentScore);

            // ---------------- MANO 7: Apilamiento 2 Cartas + 2 Reyes + Quatre val (11-2 -> 15-2!) ----------------
            var carlsen = SpecialCardCatalog.CreateCarlsen();
            var ctx7 = new TrucContext(board);
            ctx7.SetActiveKings(ScoreBoard.Player, new[] { ali, carlsen });
            var alonso = SpecialCardCatalog.CreateAlonso();
            var alcaraz = SpecialCardCatalog.CreateAlcaraz();
            var jordan = SpecialCardCatalog.CreateJordan();
            var hand7 = new TrucHand(
                new[] { alonso, alcaraz, jordan },
                new[] { new CardModel(Suit.Copas, 5), new CardModel(Suit.Oros, 7), new CardModel(Suit.Espadas, 3) },
                ScoreBoard.Player, rules, ctx7);

            // Baza 1: Alonso sacrifica baza -> +10 bono pendiente + Ali activo
            Assert.IsTrue(hand7.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));   // Alonso (0 en baza 1)
            Assert.IsTrue(hand7.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0))); // 5 Copas (60) -> gana Rival
            Assert.AreEqual(ScoreBoard.Opponent, hand7.TrucWinners[0]);

            // Baza 2: Rival abre con 7 de Oros (100)
            Assert.IsTrue(hand7.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0))); // 7 Oros (100)

            // Comprobar el apilamiento exacto en el tooltip de Carlos Alcaraz: +3,5!!
            CardTooltipData alcarazTip = CardTooltipInfoBuilder.BuildForModelInMatch(alcaraz, false, hand7, ScoreBoard.Player);
            Assert.AreEqual("+3,5", alcarazTip.ActiveLevelTotalText);
            StringAssert.Contains("Alcaraz", alcarazTip.ActiveEffectBreakdown);
            StringAssert.Contains("Muhammad Ali", alcarazTip.ActiveEffectBreakdown);
            StringAssert.Contains("Magnus Carlsen", alcarazTip.ActiveEffectBreakdown);
            StringAssert.Contains("Bono pendiente", alcarazTip.ActiveEffectBreakdown);

            // Escalada hasta Quatre val (4 garbanzos)
            Assert.IsTrue(hand7.TryApply(PlayerAction.CallTruc(ScoreBoard.Player)));
            Assert.IsTrue(hand7.TryApply(PlayerAction.Raise(ScoreBoard.Opponent, (int)TrucLevel.Retruc)));
            Assert.IsTrue(hand7.TryApply(PlayerAction.Raise(ScoreBoard.Player, (int)TrucLevel.QuatreVal)));
            Assert.IsTrue(hand7.TryApply(PlayerAction.Accept(ScoreBoard.Opponent)));

            // Carlos Alcaraz (70+10+10+5+10 = 105) derrota al 7 de Oros (100)!
            Assert.IsTrue(hand7.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));
            Assert.AreEqual(ScoreBoard.Player, hand7.TrucWinners[1]);

            // Baza 3: Jordan (80 + 20 en 3.ª baza + 5 Magnus Carlsen = 105) vence a 3 de Espadas (90)
            Assert.IsTrue(hand7.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));
            Assert.IsTrue(hand7.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0)));
            Assert.AreEqual(HandPhase.Finished, hand7.Phase);
            Assert.AreEqual(ScoreBoard.Player, hand7.Winner);
            Assert.AreEqual(4, hand7.PointsAwarded);

            board.ApplyHand(hand7);
            Assert.AreEqual(15, board.PlayerScore);
            Assert.AreEqual(2, board.OpponentScore);
            Assert.IsTrue(board.IsFinished);
            Assert.AreEqual(ScoreBoard.Player, board.Winner);
        }
    }
}
