using System.Collections.Generic;
using Balatruc.Core.Cards;
using Balatruc.Deck;
using Balatruc.Presentation.Cards;
using Balatruc.Rewards;
using CraftCards;
using NUnit.Framework;
using UnityEngine;

namespace Balatruc.Tests
{
    public sealed class RewardPoolTests
    {
        private List<CardData> _createdCards;

        [SetUp]
        public void SetUp()
        {
            _createdCards = new List<CardData>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_createdCards == null) return;
            for (int i = 0; i < _createdCards.Count; i++)
            {
                if (_createdCards[i] != null) Object.DestroyImmediate(_createdCards[i]);
            }
            _createdCards.Clear();
        }

        private CardData MakeCard(string id, string cardName, params string[] tags)
        {
            var card = ScriptableObject.CreateInstance<CardData>();
            card.name = id;
            card.id = id;
            card.cardName = cardName;
            card.tags = new List<string>(tags);
            _createdCards.Add(card);
            return card;
        }

        private List<CardData> BuildSyntheticCatalog()
        {
            return new List<CardData>
            {
                // Especiales Oros
                MakeCard("TEST_ORO_1", "Carta Oro 1", "Anime", "Oros"),
                MakeCard("TEST_ORO_2", "Carta Oro 2", "Anime", "Oros"),
                MakeCard("TEST_ORO_3", "Carta Oro 3", "Deportes", "Oros"),
                // Especiales Copas
                MakeCard("TEST_COPA_1", "Carta Copa 1", "JuegosMesa", "Copas"),
                MakeCard("TEST_COPA_2", "Carta Copa 2", "JuegosMesa", "Copas"),
                MakeCard("TEST_COPA_3", "Carta Copa 3", "Deportes", "Copas"),
                // Especiales Espadas
                MakeCard("TEST_ESP_1", "Carta Espada 1", "Criaturas", "Espadas"),
                MakeCard("TEST_ESP_2", "Carta Espada 2", "Criaturas", "Espadas"),
                MakeCard("TEST_ESP_3", "Carta Espada 3", "Criaturas", "Espadas"),
                // Especiales Bastos
                MakeCard("TEST_BAS_1", "Carta Basto 1", "Deportes", "Bastos"),
                MakeCard("TEST_BAS_2", "Carta Basto 2", "Anime", "Bastos"),
                MakeCard("TEST_BAS_3", "Carta Basto 3", "Deportes", "Bastos"),
                // Rey especial
                MakeCard("KING_TEST_1", "Rey Prueba", "Rey", "Anime", "Oros"),
                // Clásica española
                MakeCard("4_Oros", "4_Oros", "Espanyola")
            };
        }

        [Test]
        public void BuildCardChoices_RespetaFiltroDePalosYSinDuplicados()
        {
            List<CardData> catalog = BuildSyntheticCatalog();
            var round = new RewardRoundConfig
            {
                mode = RewardMode.ChooseCard,
                cardsToOffer = 3,
                allowedSuits = new List<Suit> { Suit.Oros, Suit.Copas },
                includeClassicSpanishCards = false,
                includeKings = false
            };

            List<CardData> picked = RewardCardPool.BuildCardChoices(round, catalog, new System.Random(42));

            Assert.AreEqual(3, picked.Count);
            var uniqueIds = new HashSet<string>();
            for (int i = 0; i < picked.Count; i++)
            {
                Assert.IsTrue(uniqueIds.Add(picked[i].id), "No debe repetir cartas cuando el pool es suficiente.");
                Assert.IsTrue(RewardCardPool.TryGetSpanishSuit(picked[i], out Suit suit));
                Assert.IsTrue(suit == Suit.Oros || suit == Suit.Copas, $"Palo inesperado: {suit}");
                Assert.IsFalse(CardDataCatalog.IsKing(picked[i]), "No debe incluir reyes cuando includeKings es false.");
                Assert.IsFalse(RewardCardPool.IsClassicSpanishCard(picked[i]), "No debe incluir cartas clásicas por defecto.");
            }
        }

        [Test]
        public void BuildCardChoices_RespetaFiltroDeFamiliasEspeciales()
        {
            List<CardData> catalog = BuildSyntheticCatalog();
            var round = new RewardRoundConfig
            {
                mode = RewardMode.ChooseCard,
                cardsToOffer = 3,
                allowedFamilies = new List<CardFamily> { CardFamily.Criaturas }
            };

            List<CardData> picked = RewardCardPool.BuildCardChoices(round, catalog, new System.Random(7));

            Assert.AreEqual(3, picked.Count);
            for (int i = 0; i < picked.Count; i++)
            {
                Assert.AreEqual(CardFamily.Criaturas, RewardCardPool.GetFamily(picked[i]));
            }
        }

        [Test]
        public void BuildPackOffers_CreaXSobresConYCartasDelPaloDelSobre()
        {
            List<CardData> catalog = BuildSyntheticCatalog();
            var round = new RewardRoundConfig
            {
                mode = RewardMode.ChooseBoosterPack,
                packsToOffer = 3,
                cardsPerPack = 2,
                showPackSuit = true,
                allowedSuits = new List<Suit> { Suit.Oros, Suit.Copas, Suit.Espadas }
            };

            List<RewardPackOffer> packs = RewardCardPool.BuildPackOffers(round, catalog, new System.Random(99));

            Assert.AreEqual(3, packs.Count);
            var seenSuits = new HashSet<Suit>();
            for (int i = 0; i < packs.Count; i++)
            {
                RewardPackOffer pack = packs[i];
                Assert.IsTrue(pack.ShowSuit);
                Assert.IsTrue(pack.SpanishSuit.HasValue);
                Assert.IsTrue(seenSuits.Add(pack.SpanishSuit.Value), "Los 3 sobres deben repartirse entre los 3 palos distintos.");
                Assert.AreEqual(2, pack.Cards.Count);

                for (int c = 0; c < pack.Cards.Count; c++)
                {
                    Assert.IsTrue(RewardCardPool.TryGetSpanishSuit(pack.Cards[c], out Suit cardSuit));
                    Assert.AreEqual(pack.SpanishSuit.Value, cardSuit);
                }
            }
        }

        [Test]
        public void BuildPackOffers_OcultaPaloCuandoShowPackSuitEsFalse()
        {
            List<CardData> catalog = BuildSyntheticCatalog();
            var round = new RewardRoundConfig
            {
                mode = RewardMode.ChooseBoosterPack,
                packsToOffer = 2,
                cardsPerPack = 3,
                showPackSuit = false,
                allowedSuits = new List<Suit> { Suit.Bastos, Suit.Espadas }
            };

            List<RewardPackOffer> packs = RewardCardPool.BuildPackOffers(round, catalog, new System.Random(15));

            Assert.AreEqual(2, packs.Count);
            for (int i = 0; i < packs.Count; i++)
            {
                Assert.IsFalse(packs[i].ShowSuit);
                Assert.AreEqual("Misterioso", packs[i].DisplayLabel);
                Assert.IsNull(packs[i].EmblemSprite);
                Assert.AreEqual(3, packs[i].Cards.Count);
            }
        }

        [Test]
        public void RewardSetup_BuildRounds_SoportaRondasRepetidasYPersonalizadas()
        {
            RewardSetup repeated = RewardSetup.CreateBoosterChoice(
                packsToOffer: 3,
                cardsPerPack: 4,
                showPackSuit: true,
                rounds: 3,
                allowedSuits: new[] { Suit.Oros });

            List<RewardRoundConfig> builtRepeated = repeated.BuildRounds();
            Assert.AreEqual(3, builtRepeated.Count);
            for (int i = 0; i < builtRepeated.Count; i++)
            {
                Assert.AreEqual(RewardMode.ChooseBoosterPack, builtRepeated[i].mode);
                Assert.AreEqual(3, builtRepeated[i].packsToOffer);
                Assert.AreEqual(4, builtRepeated[i].cardsPerPack);
                Assert.IsTrue(builtRepeated[i].showPackSuit);
                Assert.Contains(Suit.Oros, builtRepeated[i].allowedSuits);
            }

            RewardSetup custom = RewardSetup.CreateCustomRounds(new[]
            {
                new RewardRoundConfig { mode = RewardMode.ChooseBoosterPack, packsToOffer = 2, cardsPerPack = 3, showPackSuit = false },
                new RewardRoundConfig { mode = RewardMode.ChooseCard, cardsToOffer = 4, cardsToPick = 1 }
            });

            List<RewardRoundConfig> builtCustom = custom.BuildRounds();
            Assert.AreEqual(2, builtCustom.Count);
            Assert.AreEqual(RewardMode.ChooseBoosterPack, builtCustom[0].mode);
            Assert.IsFalse(builtCustom[0].showPackSuit);
            Assert.AreEqual(RewardMode.ChooseCard, builtCustom[1].mode);
            Assert.AreEqual(4, builtCustom[1].cardsToOffer);
        }

        [Test]
        public void BuildPackOffers_PorDefectoAgrupaPorPalosEspeciales()
        {
            List<CardData> catalog = BuildSyntheticCatalog();
            var round = new RewardRoundConfig
            {
                mode = RewardMode.ChooseBoosterPack,
                packsToOffer = 4,
                cardsPerPack = 2,
                showPackSuit = true
            };

            List<RewardPackOffer> packs = RewardCardPool.BuildPackOffers(round, catalog, new System.Random(21), CardTooltipAssets.Instance);

            Assert.AreEqual(4, packs.Count);
            var seenFamilies = new HashSet<CardFamily>();
            for (int i = 0; i < packs.Count; i++)
            {
                RewardPackOffer pack = packs[i];
                Assert.IsTrue(pack.ShowSuit);
                Assert.IsTrue(pack.SpecialFamily.HasValue, "Por defecto los sobres deben agruparse por palo especial.");
                Assert.IsTrue(seenFamilies.Add(pack.SpecialFamily.Value), "Los 4 sobres deben cubrir los 4 palos especiales distintos.");
                Assert.AreEqual(2, pack.Cards.Count);

                for (int c = 0; c < pack.Cards.Count; c++)
                {
                    Assert.AreEqual(pack.SpecialFamily.Value, RewardCardPool.GetFamily(pack.Cards[c]));
                }
            }
        }

        [Test]
        public void RealCatalog_TieneLogosPropiosParaPalosEspeciales()
        {
            CardTooltipAssets assets = CardTooltipAssets.Instance;
            if (assets == null)
            {
                Assert.Inconclusive("CardTooltipAssets no cargado en Resources.");
                return;
            }

            Sprite espadas = assets.LogoEspadas;
            Sprite anime = assets.GetSpecialFamilySprite(CardFamily.Anime);
            Sprite deportes = assets.GetSpecialFamilySprite(CardFamily.Deportes);
            Sprite criaturas = assets.GetSpecialFamilySprite(CardFamily.Criaturas);
            Sprite juegosMesa = assets.GetSpecialFamilySprite(CardFamily.JuegosMesa);

            Assert.IsNotNull(anime);
            Assert.IsNotNull(deportes);
            Assert.IsNotNull(criaturas);
            Assert.IsNotNull(juegosMesa);
            Assert.AreNotEqual(espadas, anime, "Anime debe usar su logo propio.");
            Assert.AreNotEqual(espadas, deportes, "Deportes debe usar su logo propio.");
            Assert.AreNotEqual(espadas, criaturas, "Criaturas debe usar su logo propio.");
            Assert.AreNotEqual(espadas, juegosMesa, "Juegos de Mesa debe usar su logo propio.");
        }

        [Test]
        public void RealCatalog_TieneCartasParaTodosLosPalosEspanoles()
        {
            CardDataCatalog catalog = CardDataCatalog.Instance;
            if (catalog == null || catalog.Cards == null || catalog.Cards.Count == 0)
            {
                Assert.Inconclusive("CardDataCatalog no cargado en Resources.");
                return;
            }

            Suit[] suits = { Suit.Oros, Suit.Copas, Suit.Espadas, Suit.Bastos };
            for (int i = 0; i < suits.Length; i++)
            {
                var round = new RewardRoundConfig
                {
                    mode = RewardMode.ChooseCard,
                    cardsToOffer = 3,
                    allowedSuits = new List<Suit> { suits[i] }
                };

                List<CardData> choices = RewardCardPool.BuildCardChoices(round, catalog.Cards, new System.Random(100 + i));
                Assert.AreEqual(3, choices.Count, $"Debe encontrar 3 cartas para el palo {suits[i]}.");
            }
        }
    }
}
