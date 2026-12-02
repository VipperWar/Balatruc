using System.Linq;
using Balatruc.Core.Common;
using NUnit.Framework;

namespace Balatruc.Tests
{
    /// <summary>Sorteo por pesos de las pools de objetos: sin repetidos, respeta los pesos y es determinista.</summary>
    public sealed class WeightedPickerTests
    {
        [Test]
        public void PickDistinct_NeverRepeats()
        {
            var weights = new[] { 1f, 1f, 1f, 1f, 1f };
            for (int seed = 0; seed < 200; seed++)
            {
                var picked = WeightedPicker.PickDistinct(new SeededRng(seed), weights, 3);
                Assert.AreEqual(3, picked.Count, $"Semilla {seed}");
                Assert.AreEqual(3, picked.Distinct().Count(), $"Semilla {seed}: hay repetidos");
            }
        }

        [Test]
        public void PickDistinct_SkipsZeroAndNegativeWeights()
        {
            var weights = new[] { 0f, 2f, -1f, 1f, float.NaN };
            for (int seed = 0; seed < 200; seed++)
            {
                var picked = WeightedPicker.PickDistinct(new SeededRng(seed), weights, 5);
                CollectionAssert.AreEquivalent(new[] { 1, 3 }, picked, $"Semilla {seed}");
            }
        }

        [Test]
        public void PickDistinct_ReturnsWhatThereIsWhenAskedForMore()
        {
            var picked = WeightedPicker.PickDistinct(new SeededRng(1), new[] { 1f, 1f }, 10);
            Assert.AreEqual(2, picked.Count);
            Assert.IsEmpty(WeightedPicker.PickDistinct(new SeededRng(1), new float[0], 3));
        }

        [Test]
        public void PickDistinct_SameSeedSameResult()
        {
            var weights = new[] { 1f, 5f, 2f, 0.5f, 3f, 1f };
            for (int seed = 0; seed < 50; seed++)
                CollectionAssert.AreEqual(
                    WeightedPicker.PickDistinct(new SeededRng(seed), weights, 4),
                    WeightedPicker.PickDistinct(new SeededRng(seed), weights, 4),
                    $"Semilla {seed}");
        }

        [Test]
        public void PickDistinct_HeavierWeightComesUpMoreOften()
        {
            var weights = new[] { 9f, 1f };
            var rng = new SeededRng(12345);
            int heavy = Enumerable.Range(0, 2000)
                .Count(_ => WeightedPicker.PickDistinct(rng, weights, 1)[0] == 0);
            // Esperado: 90 % (1800). Margen amplio para que el test no sea frágil.
            Assert.That(heavy, Is.InRange(1650, 1950));
        }
    }
}
