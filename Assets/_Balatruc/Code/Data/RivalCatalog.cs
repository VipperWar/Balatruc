using System;
using System.Collections.Generic;
using UnityEngine;

namespace Balatruc.Data
{
    /// <summary>Papel de un rival en el mapa. Un modelo puede valer para varios.</summary>
    [Flags]
    public enum RivalRole
    {
        None = 0,

        /// <summary>Rival normal de un pasillo o de una sala.</summary>
        Normal = 1,

        /// <summary>Guardián (subjefe).</summary>
        Guardian = 2,

        /// <summary>Jefe del piso.</summary>
        Boss = 4
    }

    /// <summary>
    /// Catálogo de personajes: los prefabs de los modelos de los rivales. RivalModel pone uno en cada duelo, en lugar
    /// de los cubos de color. Para añadir un personaje, añade una entrada con su prefab (pies en el origen, mirando a +Z,
    /// con su Animator) y los papeles que puede hacer.
    /// </summary>
    [CreateAssetMenu(fileName = "RivalCatalog", menuName = "Balatruc/Mapa/Catálogo de personajes")]
    public sealed class RivalCatalog : ScriptableObject
    {
        [SerializeField] private List<Entry> entries = new List<Entry>();

        public IReadOnlyList<Entry> Entries => entries;

        /// <summary>El personaje con ese id, o null.</summary>
        public Entry Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var entry in entries)
                if (entry.id == id && entry.prefab != null) return entry;
            return null;
        }

        /// <summary>
        /// Personaje para un papel. <paramref name="seed"/> decide el orden y <paramref name="index"/> la posición en él:
        /// con la misma semilla e índices seguidos no se repite ninguno hasta que han salido todos. null si no hay.
        /// </summary>
        public Entry Pick(RivalRole role, int seed, int index)
        {
            var candidates = new List<Entry>();
            foreach (var entry in entries)
                if (entry.prefab != null && (entry.roles & role) != 0) candidates.Add(entry);
            if (candidates.Count == 0) return null;

            new Core.Common.SeededRng(seed).Shuffle(candidates);
            return candidates[((index % candidates.Count) + candidates.Count) % candidates.Count];
        }

        /// <summary>Lo usan las herramientas de editor.</summary>
        public void SetEntries(IEnumerable<Entry> all) => entries = new List<Entry>(all);

        [Serializable]
        public sealed class Entry
        {
            [Tooltip("Identificador estable (p. ej. «gorra»). Sirve para pedir este personaje en concreto.")]
            public string id;

            [Tooltip("Modelo: pies en el origen y mirando a +Z.")]
            public GameObject prefab;

            [Tooltip("En qué duelos puede salir.")]
            public RivalRole roles = RivalRole.Normal;
        }
    }
}
