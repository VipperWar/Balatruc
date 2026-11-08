using NUnit.Framework;
using Balatruc.Core.Cards;

namespace Balatruc.Tests
{
    public sealed class EnvitCalculatorTests
    {
        [Test]
        public void ParejaDePalo_SumaVeinteYLasDosMayores()
        {
            var hand = new[] { new CardModel(Suit.Oros, 7), new CardModel(Suit.Oros, 3), new CardModel(Suit.Copas, 6) };
            Assert.AreEqual(30, EnvitCalculator.Calculate(hand));
        }

        [Test]
        public void TresDelMismoPalo_UsaLasDosMayores()
        {
            var hand = new[] { new CardModel(Suit.Bastos, 7), new CardModel(Suit.Bastos, 6), new CardModel(Suit.Bastos, 3) };
            Assert.AreEqual(33, EnvitCalculator.Calculate(hand));
        }

        [Test]
        public void SinPareja_UsaLaCartaMasAlta()
        {
            var hand = new[] { new CardModel(Suit.Oros, 3), new CardModel(Suit.Copas, 7), new CardModel(Suit.Espadas, 5) };
            Assert.AreEqual(7, EnvitCalculator.Calculate(hand));
        }

        [Test]
        public void EmpateDeEnvit_GanaQuienEsMano()
        {
            Assert.AreEqual(1, EnvitCalculator.Winner(25, 25, 1));
            Assert.AreEqual(0, EnvitCalculator.Winner(27, 25, 1));
        }
    }
}
