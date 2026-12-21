using System;
using System.Collections.Generic;
using System.IO;
using Balatruc.Combat;
using CraftCards;
using UnityEngine;

namespace Balatruc.Deck
{
    /// <summary>
    /// Entrada de la colección del jugador con su índice exacto dentro de <see cref="PlayerCardCollection.OwnedCardIds"/>
    /// para poder intercambiar sin ambigüedad incluso cuando existen cartas repetidas.
    /// </summary>
    public readonly struct OwnedCardEntry
    {
        public readonly int OwnedIndex;
        public readonly CardData Card;

        public OwnedCardEntry(int ownedIndex, CardData card)
        {
            OwnedIndex = ownedIndex;
            Card = card;
        }
    }

    /// <summary>
    /// Guarda y gestiona la colección de cartas que posee el jugador aparte de su baraja activa
    /// (admitiendo cartas repetidas), así como la baraja activa y los 2 reyes activos.
    /// Se persiste en JSON (<c>Application.persistentDataPath/player_cards.json</c>) con escritura atómica
    /// y copia de seguridad (<c>.bak</c>), para funcionar tanto desde el menú principal como desde las mazmorras.
    /// </summary>
    public static class PlayerCardCollection
    {
        public const int FormatVersion = 1;
        private const string FileName = "player_cards.json";

        [Serializable]
        private sealed class SaveData
        {
            public int version = FormatVersion;
            public List<string> activeKingIds = new List<string>();
            public List<string> deckCardIds = new List<string>();
            public List<string> ownedCardIds = new List<string>();
        }

        private static bool _loaded;
        private static SaveData _data;

        /// <summary>Se dispara cuando cambia la lista de cartas recibidas o la baraja activa.</summary>
        public static event Action Changed;

        public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);
        private static string BackupPath => FilePath + ".bak";
        private static string TempPath => FilePath + ".tmp";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _loaded = false;
            _data = null;
            Changed = null;
        }

        // ------------------------------------------------------------------ Lectura

        /// <summary>Ids de todas las cartas que se le han dado al jugador (puede contener repetidas).</summary>
        public static IReadOnlyList<string> OwnedCardIds
        {
            get
            {
                EnsureLoaded();
                return _data.ownedCardIds;
            }
        }

        /// <summary>Devuelve todas las cartas que posee el jugador (incluyendo copias repetidas).</summary>
        public static List<CardData> GetOwnedCards(CardDataCatalog catalogOverride = null)
        {
            EnsureLoaded();
            return ResolveList(_data.ownedCardIds, catalogOverride);
        }

        /// <summary>Devuelve solo los reyes que posee el jugador (incluyendo copias repetidas).</summary>
        public static List<CardData> GetOwnedKings(CardDataCatalog catalogOverride = null)
        {
            List<OwnedCardEntry> entries = GetOwnedKingEntries(catalogOverride);
            var kings = new List<CardData>(entries.Count);
            for (int i = 0; i < entries.Count; i++) kings.Add(entries[i].Card);
            return kings;
        }

        /// <summary>Devuelve los reyes que posee el jugador junto con su índice exacto en la colección.</summary>
        public static List<OwnedCardEntry> GetOwnedKingEntries(CardDataCatalog catalogOverride = null)
        {
            return GetOwnedEntriesFiltered(wantKings: true, catalogOverride);
        }

        /// <summary>Devuelve todas las cartas no-rey que posee el jugador (incluyendo copias repetidas).</summary>
        public static List<CardData> GetOwnedOtherCards(CardDataCatalog catalogOverride = null)
        {
            List<OwnedCardEntry> entries = GetOwnedOtherCardEntries(catalogOverride);
            var others = new List<CardData>(entries.Count);
            for (int i = 0; i < entries.Count; i++) others.Add(entries[i].Card);
            return others;
        }

        /// <summary>Devuelve las cartas no-rey que posee el jugador junto con su índice exacto en la colección.</summary>
        public static List<OwnedCardEntry> GetOwnedOtherCardEntries(CardDataCatalog catalogOverride = null)
        {
            return GetOwnedEntriesFiltered(wantKings: false, catalogOverride);
        }

        private static List<OwnedCardEntry> GetOwnedEntriesFiltered(bool wantKings, CardDataCatalog catalogOverride)
        {
            EnsureLoaded();
            var result = new List<OwnedCardEntry>();
            if (_data.ownedCardIds == null || _data.ownedCardIds.Count == 0) return result;

            CardDataCatalog catalog = catalogOverride != null ? catalogOverride : CardDataCatalog.Instance;
            if (catalog == null) return result;

            for (int i = 0; i < _data.ownedCardIds.Count; i++)
            {
                CardData card = catalog.Find(_data.ownedCardIds[i]);
                if (card == null) continue;
                if (CardDataCatalog.IsKing(card) == wantKings)
                {
                    result.Add(new OwnedCardEntry(i, card));
                }
            }

            return result;
        }

        /// <summary>Devuelve la configuración de baraja activa del jugador (reyes y cartas jugables, con fallback a baraja española).</summary>
        public static ParticipantDeckConfig GetActiveDeckConfig(CardDataCatalog catalogOverride = null)
        {
            EnsureLoaded();
            CardDataCatalog catalog = catalogOverride != null ? catalogOverride : CardDataCatalog.Instance;

            List<CardData> deckCards = ResolveList(_data.deckCardIds, catalog);
            List<CardData> activeKings = ResolveList(_data.activeKingIds, catalog);

            if (deckCards.Count == 0 && catalog != null && catalog.DefaultDeckCards != null)
            {
                for (int i = 0; i < catalog.DefaultDeckCards.Count; i++)
                {
                    if (catalog.DefaultDeckCards[i] != null) deckCards.Add(catalog.DefaultDeckCards[i]);
                }
            }

            if (activeKings.Count == 0 && catalog != null && catalog.DefaultActiveKings != null)
            {
                for (int i = 0; i < catalog.DefaultActiveKings.Count; i++)
                {
                    if (catalog.DefaultActiveKings[i] != null) activeKings.Add(catalog.DefaultActiveKings[i]);
                }
            }

            return new ParticipantDeckConfig(deckCards, activeKings);
        }

        // ------------------------------------------------------------------ Modificación

        /// <summary>Añade una carta a la lista de cartas del jugador (permite duplicados) y guarda en disco.</summary>
        public static bool GiveCard(CardData card)
        {
            string key = CardDataCatalog.GetCardKey(card);
            return GiveCardById(key);
        }

        /// <summary>Añade una carta por su id/nombre a la lista de cartas del jugador (permite duplicados) y guarda.</summary>
        public static bool GiveCardById(string cardKey)
        {
            if (string.IsNullOrEmpty(cardKey)) return false;
            EnsureLoaded();
            _data.ownedCardIds.Add(cardKey);
            Save();
            Changed?.Invoke();
            return true;
        }

        /// <summary>Añade varias cartas a la lista de cartas del jugador (permite duplicados) y guarda una sola vez.</summary>
        public static int GiveCards(IEnumerable<CardData> cards)
        {
            if (cards == null) return 0;
            EnsureLoaded();
            int added = 0;
            foreach (CardData card in cards)
            {
                string key = CardDataCatalog.GetCardKey(card);
                if (string.IsNullOrEmpty(key)) continue;
                _data.ownedCardIds.Add(key);
                added++;
            }

            if (added > 0)
            {
                Save();
                Changed?.Invoke();
            }

            return added;
        }

        /// <summary>Elimina una única copia de la carta indicada de la colección del jugador.</summary>
        public static bool RemoveOwnedCard(CardData card)
        {
            string key = CardDataCatalog.GetCardKey(card);
            if (string.IsNullOrEmpty(key)) return false;

            EnsureLoaded();
            int index = _data.ownedCardIds.FindIndex(id => string.Equals(id, key, StringComparison.OrdinalIgnoreCase));
            if (index < 0) return false;

            _data.ownedCardIds.RemoveAt(index);
            Save();
            Changed?.Invoke();
            return true;
        }

        /// <summary>Elimina la carta en el índice exacto de la lista de cartas del jugador.</summary>
        public static bool RemoveOwnedCardAt(int index)
        {
            EnsureLoaded();
            if (index < 0 || index >= _data.ownedCardIds.Count) return false;
            _data.ownedCardIds.RemoveAt(index);
            Save();
            Changed?.Invoke();
            return true;
        }

        /// <summary>Actualiza la baraja activa (cartas jugables y reyes activos) y la guarda en disco.</summary>
        public static void SetActiveDeck(IEnumerable<CardData> deckCards, IEnumerable<CardData> activeKings)
        {
            EnsureLoaded();

            if (deckCards != null)
            {
                _data.deckCardIds.Clear();
                foreach (CardData card in deckCards)
                {
                    string key = CardDataCatalog.GetCardKey(card);
                    if (!string.IsNullOrEmpty(key)) _data.deckCardIds.Add(key);
                }
            }

            if (activeKings != null)
            {
                _data.activeKingIds.Clear();
                foreach (CardData king in activeKings)
                {
                    string key = CardDataCatalog.GetCardKey(king);
                    if (!string.IsNullOrEmpty(key)) _data.activeKingIds.Add(key);
                }
            }

            Save();
            Changed?.Invoke();
        }

        /// <summary>
        /// Intercambia una carta de la baraja activa (rey activo o carta del mazo) con una carta de la colección
        /// en <paramref name="ownedIndex"/> y guarda inmediatamente el cambio en disco.
        /// </summary>
        public static bool SwapActiveAndOwnedCard(bool isKing, int activeSlotIndex, int ownedIndex, CardDataCatalog catalogOverride = null)
        {
            EnsureLoaded();
            CardDataCatalog catalog = catalogOverride != null ? catalogOverride : CardDataCatalog.Instance;
            EnsureActiveDeckMaterialized(catalog);

            List<string> activeList = isKing ? _data.activeKingIds : _data.deckCardIds;
            if (activeList == null || activeSlotIndex < 0 || activeSlotIndex >= activeList.Count) return false;
            if (_data.ownedCardIds == null || ownedIndex < 0 || ownedIndex >= _data.ownedCardIds.Count) return false;

            string activeId = activeList[activeSlotIndex];
            string ownedId = _data.ownedCardIds[ownedIndex];

            activeList[activeSlotIndex] = ownedId;
            _data.ownedCardIds[ownedIndex] = activeId;

            Save();
            Changed?.Invoke();
            return true;
        }

        /// <summary>
        /// Consume permanentemente un rey activo del mazo del jugador (ej. Subaru tras activarse),
        /// eliminándolo sin devolverlo a la colección y rellenando su hueco con el primer rey guardado
        /// en <see cref="OwnedCardIds"/> o, si no hay ninguno guardado, con un rey clásico por defecto.
        /// Devuelve la carta de reemplazo si el rey existía en el mazo activo, o null si no estaba equipado.
        /// </summary>
        public static CardData ConsumeActiveKingAndReplace(
            string kingKey,
            int preferredSlotIndex = -1,
            CardDataCatalog catalogOverride = null)
        {
            if (string.IsNullOrEmpty(kingKey)) return null;

            EnsureLoaded();
            CardDataCatalog catalog = catalogOverride != null ? catalogOverride : CardDataCatalog.Instance;
            EnsureActiveDeckMaterialized(catalog);

            int activeIndex = -1;
            if (preferredSlotIndex >= 0 &&
                preferredSlotIndex < _data.activeKingIds.Count &&
                string.Equals(_data.activeKingIds[preferredSlotIndex], kingKey, StringComparison.OrdinalIgnoreCase))
            {
                activeIndex = preferredSlotIndex;
            }
            else
            {
                activeIndex = _data.activeKingIds.FindIndex(id => string.Equals(id, kingKey, StringComparison.OrdinalIgnoreCase));
            }

            if (activeIndex < 0) return null;

            CardData replacement = null;
            string replacementKey = null;

            // 1. Buscar el primer rey guardado en la colección del jugador
            if (_data.ownedCardIds != null && catalog != null)
            {
                for (int i = 0; i < _data.ownedCardIds.Count; i++)
                {
                    CardData candidate = catalog.Find(_data.ownedCardIds[i]);
                    if (candidate != null && CardDataCatalog.IsKing(candidate))
                    {
                        replacement = candidate;
                        replacementKey = _data.ownedCardIds[i];
                        _data.ownedCardIds.RemoveAt(i);
                        break;
                    }
                }
            }

            // 2. Si no hay reyes guardados, rellenar con un rey clásico por defecto del catálogo
            if (replacement == null && catalog != null && catalog.DefaultActiveKings != null && catalog.DefaultActiveKings.Count > 0)
            {
                CardData fallback = PickDefaultReplacementKing(catalog.DefaultActiveKings, activeIndex);
                if (fallback != null)
                {
                    replacement = fallback;
                    replacementKey = CardDataCatalog.GetCardKey(fallback);
                }
            }

            if (!string.IsNullOrEmpty(replacementKey))
            {
                _data.activeKingIds[activeIndex] = replacementKey;
            }
            else
            {
                _data.activeKingIds.RemoveAt(activeIndex);
            }

            Save();
            Changed?.Invoke();
            return replacement;
        }

        private static CardData PickDefaultReplacementKing(IReadOnlyList<CardData> defaults, int activeIndex)
        {
            if (defaults == null || defaults.Count == 0) return null;

            // Preferir el rey por defecto del mismo hueco si no está ya repetido en otro hueco activo
            if (activeIndex >= 0 && activeIndex < defaults.Count && defaults[activeIndex] != null)
            {
                string preferredKey = CardDataCatalog.GetCardKey(defaults[activeIndex]);
                if (!IsKingActiveInOtherSlot(preferredKey, activeIndex))
                {
                    return defaults[activeIndex];
                }
            }

            // Si ya estaba en el otro hueco, buscar otro rey por defecto no repetido
            for (int i = 0; i < defaults.Count; i++)
            {
                if (defaults[i] == null) continue;
                string candidateKey = CardDataCatalog.GetCardKey(defaults[i]);
                if (!IsKingActiveInOtherSlot(candidateKey, activeIndex))
                {
                    return defaults[i];
                }
            }

            // Último recurso: el rey del índice correspondiente o el primero válido
            if (activeIndex >= 0 && activeIndex < defaults.Count && defaults[activeIndex] != null)
                return defaults[activeIndex];

            for (int i = 0; i < defaults.Count; i++)
            {
                if (defaults[i] != null) return defaults[i];
            }

            return null;
        }

        private static bool IsKingActiveInOtherSlot(string candidateKey, int excludedSlotIndex)
        {
            if (string.IsNullOrEmpty(candidateKey) || _data?.activeKingIds == null) return false;
            for (int i = 0; i < _data.activeKingIds.Count; i++)
            {
                if (i == excludedSlotIndex) continue;
                if (string.Equals(_data.activeKingIds[i], candidateKey, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        /// <summary>Vacía la lista de cartas recibidas del jugador y guarda.</summary>
        public static void ClearOwnedCards()
        {
            EnsureLoaded();
            _data.ownedCardIds.Clear();
            Save();
            Changed?.Invoke();
        }

        /// <summary>
        /// Resetea la baraja activa y los 2 reyes a la baraja española por defecto y vacía por completo
        /// la colección de cartas guardadas del jugador.
        /// </summary>
        public static void ResetToSpanishDeckAndClearCollection()
        {
            EnsureLoaded();
            _data.activeKingIds.Clear();
            _data.deckCardIds.Clear();
            _data.ownedCardIds.Clear();
            Save();
            Changed?.Invoke();
        }

        /// <summary>Recarga los datos desde disco.</summary>
        public static void Reload()
        {
            _loaded = false;
            EnsureLoaded();
            Changed?.Invoke();
        }

        // ------------------------------------------------------------------ Persistencia

        private static void EnsureActiveDeckMaterialized(CardDataCatalog catalog)
        {
            if (catalog == null) return;

            if (_data.deckCardIds.Count == 0 && catalog.DefaultDeckCards != null)
            {
                for (int i = 0; i < catalog.DefaultDeckCards.Count; i++)
                {
                    string key = CardDataCatalog.GetCardKey(catalog.DefaultDeckCards[i]);
                    if (!string.IsNullOrEmpty(key)) _data.deckCardIds.Add(key);
                }
            }

            if (_data.activeKingIds.Count == 0 && catalog.DefaultActiveKings != null)
            {
                for (int i = 0; i < catalog.DefaultActiveKings.Count; i++)
                {
                    string key = CardDataCatalog.GetCardKey(catalog.DefaultActiveKings[i]);
                    if (!string.IsNullOrEmpty(key)) _data.activeKingIds.Add(key);
                }
            }
        }

        private static void EnsureLoaded()
        {
            if (_loaded && _data != null) return;
            _loaded = true;

            if (TryRead(FilePath, out _data)) return;
            if (TryRead(BackupPath, out _data)) return;

            _data = new SaveData();
        }

        private static bool Save()
        {
            if (_data == null) return false;
            try
            {
                string dir = Path.GetDirectoryName(FilePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);

                _data.version = FormatVersion;
                File.WriteAllText(TempPath, JsonUtility.ToJson(_data, prettyPrint: true));
                if (File.Exists(FilePath)) File.Copy(FilePath, BackupPath, overwrite: true);
                File.Copy(TempPath, FilePath, overwrite: true);
                File.Delete(TempPath);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[PlayerCardCollection] No se pudo guardar en {FilePath}: {e.Message}");
                return false;
            }
        }

        private static bool TryRead(string path, out SaveData data)
        {
            data = null;
            if (!File.Exists(path)) return false;
            try
            {
                var parsed = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                if (parsed == null || parsed.version != FormatVersion) return false;
                parsed.activeKingIds ??= new List<string>();
                parsed.deckCardIds ??= new List<string>();
                parsed.ownedCardIds ??= new List<string>();
                data = parsed;
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[PlayerCardCollection] Error leyendo {path}: {e.Message}");
                return false;
            }
        }

        private static List<CardData> ResolveList(List<string> keys, CardDataCatalog catalogOverride)
        {
            var result = new List<CardData>();
            if (keys == null || keys.Count == 0) return result;

            CardDataCatalog catalog = catalogOverride != null ? catalogOverride : CardDataCatalog.Instance;
            if (catalog == null)
            {
                Debug.LogWarning($"[PlayerCardCollection] Falta Resources/{CardDataCatalog.ResourcePath}. Ejecuta Balatruc > Mazo > Actualizar catálogo de cartas.");
                return result;
            }

            for (int i = 0; i < keys.Count; i++)
            {
                CardData card = catalog.Find(keys[i]);
                if (card != null) result.Add(card);
            }

            return result;
        }
    }
}
