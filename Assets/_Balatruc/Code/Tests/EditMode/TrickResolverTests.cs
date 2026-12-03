using NUnit.Framework;
using Balatruc.Core.Cards;
using Balatruc.Core.Truc;

namespace Balatruc.Tests
{
    public sealed class TrickResolverTests
    {
        [Test]
        public void Resolve_DevuelveElLadoDeLaCartaMasFuerte()
        {
            var result = TrickResolver.Resolve(
                new CardModel(Suit.Oros, 3), ScoreBoard.Player,
                new CardModel(Suit.Copas, 7), ScoreBoard.Opponent);

            Assert.That(result.IsTie, Is.False);
            Assert.That(result.Winner, Is.EqualTo(ScoreBoard.Player));
        }

        [Test]
        public void Resolve_DevuelvePardaCuandoLasCartasEmpatan()
        {
            var result = TrickResolver.Resolve(
                new CardModel(Suit.Oros, 3), ScoreBoard.Player,
                new CardModel(Suit.Bastos, 3), ScoreBoard.Opponent);

            Assert.That(result.IsTie, Is.True);
            Assert.That(result.Winner, Is.EqualTo(-1));
        }

        [Test]
        public void Resolve_RechazaUnLadoInvalido()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => TrickResolver.Resolve(
                new CardModel(Suit.Oros, 3), 2,
                new CardModel(Suit.Copas, 4), ScoreBoard.Opponent));
        }
    }
}
