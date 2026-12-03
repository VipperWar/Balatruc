using System;
using System.Collections.Generic;
using Balatruc.Core.Common;
using UnityEngine;
using UnityEngine.Serialization;

namespace Balatruc.Data
{
    /// <summary>
    /// Pool: qué objetos y cartas (LootDefinition) pueden salir en un sitio (tienda, sala secreta, eventos,
    /// recompensas) y con qué peso. Todas las pools son assets de esta misma clase (Content/LootTables/Pool_*).
    /// Quien la usa (la tienda, un cofre, un evento) le pide lo que sale con Roll; la tienda además cobra PriceOf.
    /// </summary>
    [CreateAssetMenu(fileName = "Pool_", menuName = "Balatruc/Objetos/Pool de objetos")]
    public sealed class LootTable : ScriptableObject
    {
        [Tooltip("Objetos o cartas que pueden salir y su peso: con peso 2 sale el doble que con 1, y con 0 no sale.")]
        [SerializeField] private List<Entry> entries = new List<Entry>();

        [Tooltip("Multiplica el precio base (1 = precio normal).")]
        [Min(0f)] [SerializeField] private float priceMultiplier = 1f;

        public IReadOnlyList<Entry> Entries => entries;
        public float PriceMultiplier => priceMultiplier;

        /// <summary>
        /// Hasta <paramref name="count"/> objetos o cartas distintos al azar según su peso. <paramref name="allowed"/>
        /// descarta lo que no puede salir; en una run, pasa RunInventory.CanAppear (quita lo que se ha perdido y lo que
        /// ya se tiene; los instantáneos sí pueden repetirse). Usa el rng de botín de la sala (SeedService.Create(RngSystem.Loot, ...)) para que
        /// al recargar salga lo mismo. Si algo está varias veces en la lista, sale una sola vez y sus pesos se suman.
        /// </summary>
        public List<LootDefinition> Roll(SeededRng rng, int count, Func<LootDefinition, bool> allowed = null)
        {
            var weights = new float[entries.Count];
            var firstIndex = new Dictionary<LootDefinition, int>();
            for (int i = 0; i < entries.Count; i++)
            {
                var loot = entries[i].loot;
                if (loot == null || entries[i].weight <= 0f) continue;

                if (firstIndex.TryGetValue(loot, out int first))
                {
                    if (weights[first] > 0f) weights[first] += entries[i].weight;
                    continue;
                }

                firstIndex.Add(loot, i);
                if (allowed == null || allowed(loot)) weights[i] = entries[i].weight;
            }

            var result = new List<LootDefinition>();
            foreach (int index in WeightedPicker.PickDistinct(rng, weights, count))
                result.Add(entries[index].loot);
            return result;
        }

        /// <summary>Precio en esta pool, en garbanzos.</summary>
        public int PriceOf(LootDefinition loot) => Mathf.RoundToInt(loot.BasePrice * priceMultiplier);

        [Serializable]
        public sealed class Entry
        {
            [Tooltip("Un objeto (ItemDefinition) o una carta (CardDefinition).")]
            [FormerlySerializedAs("item")]
            public LootDefinition loot;

            [Min(0f)] public float weight = 1f;
        }
    }
}
