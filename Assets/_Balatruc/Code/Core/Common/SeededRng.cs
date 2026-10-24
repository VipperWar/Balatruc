using System;
using System.Collections.Generic;

namespace Balatruc.Core.Common
{
    /// <summary>
    /// Envoltorio de System.Random con semilla. Una instancia por sistema.
    /// Misma semilla → misma secuencia, en el editor, en la build y en los tests.
    /// </summary>
    public sealed class SeededRng
    {
        private readonly Random random;

        public int Seed { get; }

        public SeededRng(int seed)
        {
            Seed = seed;
            random = new Random(seed);
        }

        /// <summary>Entero en [0, maxExclusive).</summary>
        public int Next(int maxExclusive) => random.Next(maxExclusive);

        /// <summary>Entero en [minInclusive, maxExclusive).</summary>
        public int Next(int minInclusive, int maxExclusive) => random.Next(minInclusive, maxExclusive);

        /// <summary>Decimal en [0, 1).</summary>
        public double NextDouble() => random.NextDouble();

        /// <summary>true con la probabilidad indicada (0 = nunca, 1 = siempre).</summary>
        public bool Chance(double probability) => random.NextDouble() < probability;

        public T Pick<T>(IReadOnlyList<T> items)
        {
            if (items == null || items.Count == 0) throw new ArgumentException("La lista está vacía.", nameof(items));
            return items[random.Next(items.Count)];
        }

        /// <summary>Baraja la lista en el sitio (Fisher-Yates).</summary>
        public void Shuffle<T>(IList<T> items)
        {
            for (int i = items.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (items[i], items[j]) = (items[j], items[i]);
            }
        }

        /// <summary>
        /// Semilla derivada estable a partir de una semilla y unos números (sistema, piso, intento...).
        /// No usa string.GetHashCode, que en .NET cambia entre ejecuciones.
        /// </summary>
        public static int Derive(int seed, params int[] salt)
        {
            unchecked
            {
                uint hash = 2166136261u; // FNV-1a
                hash = Mix(hash, seed);
                foreach (int value in salt) hash = Mix(hash, value);
                return (int)hash;
            }
        }

        private static uint Mix(uint hash, int value)
        {
            unchecked
            {
                for (int i = 0; i < 4; i++)
                {
                    hash ^= (byte)(value >> (8 * i));
                    hash *= 16777619u;
                }
                return hash;
            }
        }
    }
}
