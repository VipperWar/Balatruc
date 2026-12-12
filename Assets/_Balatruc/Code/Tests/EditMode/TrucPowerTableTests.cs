using NUnit.Framework;
using Balatruc.Core.Cards;

namespace Balatruc.Tests
{
    public sealed class TrucPowerTableTests
    {
        [Test]
        public void Jerarquia_RespetaLasCartasBravas()
        {
            Assert.That(TrucPowerTable.Compare(Card(Suit.Espadas, 1), Card(Suit.Bastos, 1)), Is.GreaterThan(0));
            Assert.That(TrucPowerTable.Compare(Card(Suit.Bastos, 1), Card(Suit.Espadas, 7)), Is.GreaterThan(0));
            Assert.That(TrucPowerTable.Compare(Card(Suit.Espadas, 7), Card(Suit.Oros, 7)), Is.GreaterThan(0));
            Assert.That(TrucPowerTable.Compare(Card(Suit.Oros, 7), Card(Suit.Oros, 3)), Is.GreaterThan(0));
        }

        [Test]
        public void CartasDelMismoGrupo_Empatan()
        {
            Assert.That(TrucPowerTable.Compare(Card(Suit.Oros, 3), Card(Suit.Copas, 3)), Is.EqualTo(0));
            Assert.That(TrucPowerTable.Compare(Card(Suit.Copas, 7), Card(Suit.Bastos, 7)), Is.EqualTo(0));
            Assert.That(TrucPowerTable.Compare(Card(Suit.Oros, 6), Card(Suit.Espadas, 6)), Is.EqualTo(0));
        }

        [Test]
        public void EscaleraUniforme_DiezPuntosPorNivel()
        {
            int[] ladder =
            {
                TrucPowerTable.GetPower(Card(Suit.Oros, 4)),
                TrucPowerTable.GetPower(Card(Suit.Oros, 5)),
                TrucPowerTable.GetPower(Card(Suit.Oros, 6)),
                TrucPowerTable.GetPower(Card(Suit.Copas, 7)),
                TrucPowerTable.GetPower(Card(Suit.Bastos, 3)),
                TrucPowerTable.GetPower(Card(Suit.Oros, 7)),
                TrucPowerTable.GetPower(Card(Suit.Espadas, 7)),
                TrucPowerTable.GetPower(Card(Suit.Bastos, 1)),
                TrucPowerTable.GetPower(Card(Suit.Espadas, 1))
            };

            for (int i = 1; i < ladder.Length; i++)
            {
                Assert.AreEqual(
                    TrucPowerTable.PowerPerLevel,
                    ladder[i] - ladder[i - 1],
                    $"Cada salto en la escalera del Truc debe valer exactamente {TrucPowerTable.PowerPerLevel} puntos (índice {i - 1} -> {i}).");
            }

            // Un 3 (+1 nivel = +10) debe igualar al 7 de Oros y NO superar al 7 de Espadas
            int tresMasUno = TrucPowerTable.GetPower(Card(Suit.Bastos, 3)) + TrucPowerTable.PowerPerLevel;
            Assert.AreEqual(TrucPowerTable.GetPower(Card(Suit.Oros, 7)), tresMasUno);
            Assert.Less(tresMasUno, TrucPowerTable.GetPower(Card(Suit.Espadas, 7)));
        }

        private static CardModel Card(Suit suit, int number) => new CardModel(suit, number);
    }
}
