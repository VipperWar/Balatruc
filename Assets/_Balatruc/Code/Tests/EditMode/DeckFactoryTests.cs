using System.Collections.Generic;
using NUnit.Framework;
using Balatruc.Core.Cards;
using Balatruc.Core.Common;

namespace Balatruc.Tests
{
    public sealed class DeckFactoryTests
    {
        [Test]
        public void CreateBaseDeck_Contiene22CartasValidasSinDuplicados()
        {
            List<CardModel> deck = DeckFactory.CreateBaseDeck();

            Assert.AreEqual(DeckFactory.BaseDeckSize, deck.Count);

            var seen = new HashSet<(Suit, int)>();
            foreach (CardModel card in deck)
            {
                Assert.IsNotNull(card);
                Assert.IsTrue(seen.Add((card.Suit, card.Number)), $"Carta duplicada: {card.Number} de {card.Suit}");
                Assert.DoesNotThrow(() => TrickPowerTable.GetPower(card));
            }

            Assert.IsTrue(seen.Contains((Suit.Espadas, 1)));
            Assert.IsTrue(seen.Contains((Suit.Bastos, 1)));
            Assert.IsFalse(seen.Contains((Suit.Oros, 1)));
            Assert.IsFalse(seen.Contains((Suit.Copas, 1)));
        }

        [Test]
        public void CreateShuffledDeck_MismaSemillaProduceMismoOrden()
        {
            List<CardModel> first = DeckFactory.CreateShuffledDeck(new SeededRng(12345));
            List<CardModel> second = DeckFactory.CreateShuffledDeck(new SeededRng(12345));

            Assert.AreEqual(first.Count, second.Count);
            for (int i = 0; i < first.Count; i++)
            {
                Assert.AreEqual(first[i].Suit, second[i].Suit);
                Assert.AreEqual(first[i].Number, second[i].Number);
            }
        }
    }
}
