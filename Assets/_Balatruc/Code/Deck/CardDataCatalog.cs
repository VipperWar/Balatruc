using System;
using System.Collections.Generic;
using CraftCards;
using UnityEngine;

namespace Balatruc.Deck
{
    /// <summary>
    /// Catálogo central con todos los <see cref="CardData"/> del proyecto, para resolver cualquier carta a partir
    /// de su id al cargar la colección y el mazo guardados del jugador.
    /// Vive en <c>Resources/CardDataCatalog.asset</c> y se actualiza automáticamente desde el editor.
    /// </summary>
    [CreateAssetMenu(fileName = "CardDataCatalog", menuName = "Balatruc/Mazo/Catálogo de cartas")]
    public sealed class CardDataCatalog : ScriptableObject
    {
        public const string ResourcePath = "CardDataCatalog";

        [SerializeField] private List<CardData> cards = new List<CardData>();
        [SerializeField] private List<CardData> defaultActiveKings = new List<CardData>();
        [SerializeField] private List<CardData> defaultDeckCards = new List<CardData>();

        private static CardDataCatalog _loaded;
        private Dictionary<string, CardData> _byKey;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _loaded = null;

        public static CardDataCatalog Instance
        {
            get
            {
                if (_loaded == null) _loaded = Resources.Load<CardDataCatalog>(ResourcePath);
                return _loaded;
            }
        }

        public IReadOnlyList<CardData> Cards => cards;
        public IReadOnlyList<CardData> DefaultActiveKings => defaultActiveKings;
        public IReadOnlyList<CardData> DefaultDeckCards => defaultDeckCards;

        /// <summary>Identificador persistente estable de una carta (usa <c>id</c> o el nombre del asset si está vacío).</summary>
        public static string GetCardKey(CardData card)
        {
            if (card == null) return string.Empty;
            if (!string.IsNullOrEmpty(card.id)) return card.id;
            return card.name ?? string.Empty;
        }

        /// <summary>True si la carta es un Rey (reyes de la baraja española o reyes especiales).</summary>
        public static bool IsKing(CardData card)
        {
            if (card == null) return false;
            if (card.HasTag("Rey") || card.HasTag("King")) return true;
            if (!string.IsNullOrEmpty(card.id) &&
                card.id.StartsWith("KING_", StringComparison.OrdinalIgnoreCase)) return true;
            if (!string.IsNullOrEmpty(card.name) &&
                (card.name.StartsWith("Rey_", StringComparison.OrdinalIgnoreCase) ||
                 card.name.StartsWith("KING_", StringComparison.OrdinalIgnoreCase))) return true;
            if (!string.IsNullOrEmpty(card.cardName) &&
                card.cardName.StartsWith("Rey_", StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        /// <summary>Busca una carta por su id o nombre de asset. Devuelve null si no existe.</summary>
        public CardData Find(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            EnsureIndex();
            return _byKey.TryGetValue(key, out var found) ? found : null;
        }

        private void EnsureIndex()
        {
            if (_byKey != null) return;
            _byKey = new Dictionary<string, CardData>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < cards.Count; i++)
            {
                CardData card = cards[i];
                if (card == null) continue;

                if (!string.IsNullOrEmpty(card.id) && !_byKey.ContainsKey(card.id))
                    _byKey.Add(card.id, card);
                if (!string.IsNullOrEmpty(card.name) && !_byKey.ContainsKey(card.name))
                    _byKey.Add(card.name, card);
            }
        }

        public void SetData(IEnumerable<CardData> allCards, IEnumerable<CardData> kings, IEnumerable<CardData> deck)
        {
            cards = allCards != null ? new List<CardData>(allCards) : new List<CardData>();
            defaultActiveKings = kings != null ? new List<CardData>(kings) : new List<CardData>();
            defaultDeckCards = deck != null ? new List<CardData>(deck) : new List<CardData>();
            _byKey = null;
        }

        private void OnValidate() => _byKey = null;
    }
}
