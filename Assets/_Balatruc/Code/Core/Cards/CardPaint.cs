using System.Collections.Generic;

namespace Balatruc.Core.Cards
{
    /// <summary>
    /// Carta pintada con el Rotulador permanente: cuenta con otro palo para el envit durante la expedición
    /// (RunState.cardPaints). Se identifica por la clave de la carta (CardDataCatalog.GetCardKey); si el mazo tiene varias
    /// copias, se pinta la primera.
    /// </summary>
    [System.Serializable]
    public sealed class CardPaint
    {
        public string cardKey = "";
        public Suit suit;
    }

    /// <summary>Reglas de las cartas pintadas, sin Unity, para la run, el duelo y la gestión de mazo.</summary>
    public static class CardPaints
    {
        /// <summary>Pinta una carta (o le cambia el palo pintado). Volver a su palo real la deja sin pintar.</summary>
        public static void Paint(List<CardPaint> paints, string cardKey, Suit suit, Suit realSuit)
        {
            if (paints == null || string.IsNullOrEmpty(cardKey)) return;
            paints.RemoveAll(p => p == null || p.cardKey == cardKey);
            if (suit != realSuit) paints.Add(new CardPaint { cardKey = cardKey, suit = suit });
        }

        /// <summary>El palo pintado de una carta, si lo tiene.</summary>
        public static bool TryGet(IReadOnlyList<CardPaint> paints, string cardKey, out Suit suit)
        {
            suit = Suit.Oros;
            if (paints == null || string.IsNullOrEmpty(cardKey)) return false;
            for (int i = 0; i < paints.Count; i++)
            {
                if (paints[i] == null || paints[i].cardKey != cardKey) continue;
                suit = paints[i].suit;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Qué posiciones de un mazo (claves de sus cartas, en orden) van pintadas y de qué palo: la primera copia de cada
        /// carta pintada. Las cartas pintadas que no están en el mazo no salen.
        /// </summary>
        public static Dictionary<int, Suit> PaintedSlots(IReadOnlyList<string> deckKeys, IReadOnlyList<CardPaint> paints)
        {
            var slots = new Dictionary<int, Suit>();
            if (deckKeys == null || paints == null || paints.Count == 0) return slots;
            var seen = new HashSet<string>();
            for (int i = 0; i < deckKeys.Count; i++)
            {
                string key = deckKeys[i];
                if (string.IsNullOrEmpty(key) || !seen.Add(key)) continue;
                if (TryGet(paints, key, out Suit suit)) slots[i] = suit;
            }
            return slots;
        }
    }
}
