using System.Collections.Generic;
using Balatruc.Core.Cards;
using NUnit.Framework;

namespace Balatruc.Tests
{
    /// <summary>Rotulador permanente: la carta pintada cambia de palo solo para el envit.</summary>
    public sealed class CardPaintTests
    {
        [Test]
        public void PaintedCard_CountsWithItsNewSuitForTheEnvit()
        {
            var sevenOfCups = new CardModel(Suit.Copas, 7);
            var fiveOfSwords = new CardModel(Suit.Espadas, 5);
            var fourOfClubs = new CardModel(Suit.Bastos, 4);

            Assert.AreEqual(7, EnvitCalculator.Calculate(sevenOfCups, fiveOfSwords, fourOfClubs));
            Assert.AreEqual(32, EnvitCalculator.Calculate(sevenOfCups.WithEnvitSuit(Suit.Espadas), fiveOfSwords, fourOfClubs));
        }

        [Test]
        public void PaintedCard_KeepsItsStrengthAndName()
        {
            var sevenOfCups = new CardModel(Suit.Copas, 7);
            var painted = sevenOfCups.WithEnvitSuit(Suit.Espadas);

            Assert.AreEqual(Suit.Copas, painted.Suit);
            Assert.AreEqual(Suit.Espadas, painted.EnvitSuit);
            Assert.IsTrue(painted.IsPainted);
            Assert.AreEqual(TrucPowerTable.GetPower(sevenOfCups), TrucPowerTable.GetPower(painted)); // no es el 7 de espadas
            Assert.Less(TrucPowerTable.GetPower(painted), TrucPowerTable.GetPower(new CardModel(Suit.Espadas, 7)));
            Assert.AreEqual(sevenOfCups.Name, painted.Name);
            Assert.AreEqual(sevenOfCups.EnvitValue, painted.EnvitValue);
        }

        [Test]
        public void UnpaintedCard_UsesItsRealSuit()
        {
            var card = new CardModel(Suit.Oros, 4);
            Assert.AreEqual(Suit.Oros, card.EnvitSuit);
            Assert.IsFalse(card.IsPainted);
            Assert.IsFalse(card.WithEnvitSuit(Suit.Oros).IsPainted);
        }

        [Test]
        public void Paint_ReplacesThePreviousColour_AndTheRealSuitClearsIt()
        {
            var paints = new List<CardPaint>();

            CardPaints.Paint(paints, "026", Suit.Espadas, realSuit: Suit.Copas);
            CardPaints.Paint(paints, "026", Suit.Oros, realSuit: Suit.Copas);
            Assert.AreEqual(1, paints.Count);
            Assert.IsTrue(CardPaints.TryGet(paints, "026", out Suit suit));
            Assert.AreEqual(Suit.Oros, suit);

            CardPaints.Paint(paints, "026", Suit.Copas, realSuit: Suit.Copas);
            Assert.AreEqual(0, paints.Count);
        }

        [Test]
        public void PaintedSlots_OnlyTheFirstCopyInTheDeck()
        {
            var paints = new List<CardPaint> { new CardPaint { cardKey = "B", suit = Suit.Oros } };
            var deck = new List<string> { "A", "B", "C", "B" };

            var slots = CardPaints.PaintedSlots(deck, paints);

            Assert.AreEqual(1, slots.Count);
            Assert.AreEqual(Suit.Oros, slots[1]);
            Assert.AreEqual(0, CardPaints.PaintedSlots(new List<string> { "A", "C" }, paints).Count); // no está en el mazo
        }

        [Test]
        public void PaintedCard_SupportsSpecialSuitsInBothDirections()
        {
            var sevenOfCups = new CardModel(Suit.Copas, 7);
            var luffy = SpecialCardCatalog.CreateLuffy(); // Anime 4
            var fourOfClubs = new CardModel(Suit.Bastos, 4);

            // Sin pintar no hacen Envit (Copas vs Anime vs Bastos)
            Assert.AreEqual(7, EnvitCalculator.Calculate(sevenOfCups, luffy, fourOfClubs));

            // Pintando el 7 de Copas a Anime -> pareja Anime: 20 + 7 + 4 = 31
            Assert.AreEqual(31, EnvitCalculator.Calculate(sevenOfCups.WithEnvitSuit(Suit.Anime), luffy, fourOfClubs));

            // Pintando Luffy (Anime) a Copas -> pareja Copas: 20 + 7 + 4 = 31
            Assert.AreEqual(31, EnvitCalculator.Calculate(sevenOfCups, luffy.WithEnvitSuit(Suit.Copas), fourOfClubs));
        }
    }
}
