using System;
using System.Collections.Generic;

namespace Balatruc.Core.Common
{
    /// <summary>
    /// Sorteo por pesos sin repetir. Lo usan las pools de objetos (LootTable) y sirve para cualquier tabla con pesos.
    /// </summary>
    public static class WeightedPicker
    {
        /// <summary>
        /// Elige hasta <paramref name="count"/> índices distintos de <paramref name="weights"/>, cada uno con
        /// probabilidad proporcional a su peso entre los que quedan. Los pesos ≤ 0 (o no válidos) no salen nunca.
        /// Si no hay bastantes candidatos, devuelve los que haya. Misma semilla → mismo resultado.
        /// </summary>
        public static List<int> PickDistinct(SeededRng rng, IReadOnlyList<float> weights, int count)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            if (weights == null) throw new ArgumentNullException(nameof(weights));

            var picked = new List<int>(Math.Max(0, count));
            var remaining = new List<int>();
            double total = 0;
            for (int i = 0; i < weights.Count; i++)
            {
                if (!IsValid(weights[i])) continue;
                remaining.Add(i);
                total += weights[i];
            }

            while (picked.Count < count && remaining.Count > 0)
            {
                double roll = rng.NextDouble() * total;
                int slot = remaining.Count - 1; // por si el redondeo deja roll justo en el total
                for (int r = 0; r < remaining.Count; r++)
                {
                    roll -= weights[remaining[r]];
                    if (roll < 0) { slot = r; break; }
                }

                int index = remaining[slot];
                picked.Add(index);
                total -= weights[index];
                remaining.RemoveAt(slot);
            }

            return picked;
        }

        private static bool IsValid(float weight) => weight > 0f && !float.IsPositiveInfinity(weight);
    }
}
