using NUnit.Framework;
using Balatruc.Core.Cards;

namespace Balatruc.Tests
{
    public sealed class TrickPowerTableTests
    {
        [Test]
        public void Jerarquia_RespetaLasCartasBravas()
        {
            Assert.That(TrickPowerTable.Compare(Card(Suit.Espadas, 1), Card(Suit.Bastos, 1)), Is.GreaterThan(0));
            Assert.That(TrickPowerTable.Compare(Card(Suit.Bastos, 1), Card(Suit.Espadas, 7)), Is.GreaterThan(0));
            Assert.That(TrickPowerTable.Compare(Card(Suit.Espadas, 7), Card(Suit.Oros, 7)), Is.GreaterThan(0));
            Assert.That(TrickPowerTable.Compare(Card(Suit.Oros, 7), Card(Suit.Oros, 3)), Is.GreaterThan(0));
        }

        [Test]
        public void CartasDelMismoGrupo_Empatan()
        {
            Assert.That(TrickPowerTable.Compare(Card(Suit.Oros, 3), Card(Suit.Copas, 3)), Is.EqualTo(0));
            Assert.That(TrickPowerTable.Compare(Card(Suit.Copas, 7), Card(Suit.Bastos, 7)), Is.EqualTo(0));
            Assert.That(TrickPowerTable.Compare(Card(Suit.Oros, 6), Card(Suit.Espadas, 6)), Is.EqualTo(0));
        }

        private static CardModel Card(Suit suit, int number) => new CardModel(suit, number);
    }
}
