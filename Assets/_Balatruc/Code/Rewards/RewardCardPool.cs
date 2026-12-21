using System;
using System.Collections.Generic;
using Balatruc.Combat;
using Balatruc.Core.Cards;
using Balatruc.Deck;
using Balatruc.Presentation.Cards;
using CraftCards;
using UnityEngine;

namespace Balatruc.Rewards
{
    /// <summary>
    /// Metadatos resueltos de un sobre individual ofrecido en una ronda de recompensa.
    /// </summary>
    public sealed class RewardPackOffer
    {
        public bool ShowSuit { get; }
        public Suit? SpanishSuit { get; }
        public CardFamily? SpecialFamily { get; }
        public string DisplayLabel { get; }
        public Color AccentColor { get; }
        public Sprite EmblemSprite { get; }
        public List<CardData> Cards { get; }

        public RewardPackOffer(
            bool showSuit,
            Suit? spanishSuit,
            CardFamily? specialFamily,
            string displayLabel,
            Color accentColor,
            Sprite emblemSprite,
            List<CardData> cards)
        {
            ShowSuit = showSuit;
            SpanishSuit = spanishSuit;
            SpecialFamily = specialFamily;
            DisplayLabel = displayLabel ?? string.Empty;
            AccentColor = accentColor;
            EmblemSprite = emblemSprite;
            Cards = cards ?? new List<CardData>();
        }
    }

    /// <summary>
    /// Resuelve palos, familias, pools filtrados y generación de ofertas de cartas y sobres
    /// para la escena <c>Recompensa</c>.
    /// </summary>
    public static class RewardCardPool
    {
        private static readonly Suit[] AllSpanishSuits =
        {
            Suit.Oros,
            Suit.Copas,
            Suit.Espadas,
            Suit.Bastos
        };

        // Palos especiales principales (cuentan con logo propio y colección completa de cartas)
        private static readonly CardFamily[] PrimarySpecialFamilies =
        {
            CardFamily.Anime,
            CardFamily.Deportes,
            CardFamily.Criaturas,
            CardFamily.JuegosMesa
        };

        // Colores semánticos del Design System de Balatruc (§3.5)
        private static readonly Color OrosColor = new Color32(0xF9, 0xAC, 0x13, 0xFF);
        private static readonly Color CopasColor = new Color32(0xC8, 0x36, 0x2B, 0xFF);
        private static readonly Color EspadasColor = new Color32(0x3E, 0x6F, 0xA8, 0xFF);
        private static readonly Color BastosColor = new Color32(0x4E, 0x8A, 0x3A, 0xFF);

        // Colores temáticos para palos especiales / familias
        private static readonly Color AnimeColor = new Color32(0x8A, 0x5B, 0xC4, 0xFF);
        private static readonly Color DeportesColor = new Color32(0xEF, 0x7D, 0x1A, 0xFF);
        private static readonly Color CriaturasColor = new Color32(0x2E, 0x8B, 0x7D, 0xFF);
        private static readonly Color JuegosMesaColor = new Color32(0xC8, 0x36, 0x2B, 0xFF);
        private static readonly Color VideojuegosColor = new Color32(0x0C, 0x7F, 0xC7, 0xFF);
        private static readonly Color JuegosAzarColor = new Color32(0xD4, 0x9B, 0x27, 0xFF);
        private static readonly Color MysteryPackColor = new Color32(0x51, 0x67, 0x96, 0xFF);

        /// <summary>
        /// Determina si una carta pertenece a la baraja española clásica (22 cartas + 4 reyes clásicos).
        /// </summary>
        public static bool IsClassicSpanishCard(CardData data)
        {
            if (data == null) return false;

            if (PartidaCartasManager.TryConvertirCardDataAModelo(data, out CardModel model) && model != null)
            {
                return !model.IsSpecial && model.Family == CardFamily.Clasica;
            }

            if (data.HasTag("Espanyola")) return true;
            if (!string.IsNullOrEmpty(data.name) && data.name.StartsWith("Rey_", StringComparison.OrdinalIgnoreCase))
                return true;

            return false;
        }

        /// <summary>
        /// Obtiene el palo español (<see cref="Suit"/>) de una carta si dispone de uno (clásica o especial).
        /// </summary>
        public static bool TryGetSpanishSuit(CardData data, out Suit suit)
        {
            suit = Suit.Oros;
            if (data == null) return false;

            if (PartidaCartasManager.TryConvertirCardDataAModelo(data, out CardModel model) && model != null && model.HasSuit)
            {
                suit = model.Suit;
                return true;
            }

            if (data.HasTag("Oros")) { suit = Suit.Oros; return true; }
            if (data.HasTag("Copas")) { suit = Suit.Copas; return true; }
            if (data.HasTag("Espadas")) { suit = Suit.Espadas; return true; }
            if (data.HasTag("Bastos")) { suit = Suit.Bastos; return true; }
            if (data.HasTag("Anime")) { suit = Suit.Anime; return true; }
            if (data.HasTag("Deportes")) { suit = Suit.Deportes; return true; }
            if (data.HasTag("Criaturas")) { suit = Suit.Criaturas; return true; }
            if (data.HasTag("JuegosMesa")) { suit = Suit.JuegosMesa; return true; }

            string combined = $"{data.cardName} {data.name}";
            if (combined.IndexOf("Oros", StringComparison.OrdinalIgnoreCase) >= 0) { suit = Suit.Oros; return true; }
            if (combined.IndexOf("Copas", StringComparison.OrdinalIgnoreCase) >= 0) { suit = Suit.Copas; return true; }
            if (combined.IndexOf("Espadas", StringComparison.OrdinalIgnoreCase) >= 0 ||
                combined.IndexOf("Esapadas", StringComparison.OrdinalIgnoreCase) >= 0) { suit = Suit.Espadas; return true; }
            if (combined.IndexOf("Bastos", StringComparison.OrdinalIgnoreCase) >= 0) { suit = Suit.Bastos; return true; }

            return false;
        }

        /// <summary>
        /// Obtiene la familia temática (<see cref="CardFamily"/>) de una carta.
        /// </summary>
        public static CardFamily GetFamily(CardData data)
        {
            if (data == null) return CardFamily.Clasica;

            if (PartidaCartasManager.TryConvertirCardDataAModelo(data, out CardModel model) && model != null)
            {
                return model.Family;
            }

            if (data.HasTag("Anime")) return CardFamily.Anime;
            if (data.HasTag("Deportes")) return CardFamily.Deportes;
            if (data.HasTag("Criaturas")) return CardFamily.Criaturas;
            if (data.HasTag("JuegosMesa")) return CardFamily.JuegosMesa;
            if (data.HasTag("Videojuegos")) return CardFamily.Videojuegos;
            if (data.HasTag("JuegosAzar")) return CardFamily.JuegosAzar;
            return CardFamily.Clasica;
        }

        /// <summary>
        /// Filtra un catálogo según la configuración de la ronda (palos, familias, reyes y baraja clásica).
        /// Si el filtro estricto sin baraja clásica queda vacío, intenta un fallback incluyendo baraja clásica.
        /// </summary>
        public static List<CardData> FilterPool(
            IReadOnlyList<CardData> catalog,
            RewardRoundConfig round,
            Suit? forcedSuit = null,
            CardFamily? forcedFamily = null)
        {
            var result = new List<CardData>();
            if (catalog == null || catalog.Count == 0 || round == null) return result;

            bool wantsClassic = round.includeClassicSpanishCards ||
                                forcedFamily == CardFamily.Clasica ||
                                (round.allowedFamilies != null && round.allowedFamilies.Contains(CardFamily.Clasica));

            CollectMatching(catalog, round, forcedSuit, forcedFamily, allowClassic: wantsClassic, result);

            // Fallback seguro: si el filtro no encontró cartas especiales, admitir cartas clásicas del mismo filtro
            if (result.Count == 0 && !wantsClassic)
            {
                CollectMatching(catalog, round, forcedSuit, forcedFamily, allowClassic: true, result);
            }

            return result;
        }

        /// <summary>
        /// Genera las cartas aleatorias ofrecidas para una ronda en modo <see cref="RewardMode.ChooseCard"/>.
        /// </summary>
        public static List<CardData> BuildCardChoices(
            RewardRoundConfig round,
            IReadOnlyList<CardData> catalog,
            System.Random rng)
        {
            if (round == null) return new List<CardData>();
            int count = Mathf.Max(1, round.cardsToOffer);

            List<CardData> pool = FilterPool(catalog, round);
            if (pool.Count == 0 && catalog != null && catalog.Count > 0)
            {
                // Último recurso si el filtro no coincide con nada en el catálogo
                for (int i = 0; i < catalog.Count; i++)
                {
                    if (catalog[i] != null && (round.includeKings || !CardDataCatalog.IsKing(catalog[i])))
                        pool.Add(catalog[i]);
                }
            }

            return PickRandomCards(pool, count, rng);
        }

        /// <summary>
        /// Genera los sobres ofrecidos para una ronda en modo <see cref="RewardMode.ChooseBoosterPack"/>.
        /// Cada sobre se asocia a uno de los palos especiales o españoles permitidos y precarga sus <c>cardsPerPack</c> cartas.
        /// Por defecto (en modo <see cref="RewardPackGrouping.Auto"/> sin filtro de palos españoles), prioriza los palos
        /// especiales (Anime, Deportes, Criaturas, Juegos de Mesa) con sus logos correspondientes.
        /// </summary>
        public static List<RewardPackOffer> BuildPackOffers(
            RewardRoundConfig round,
            IReadOnlyList<CardData> catalog,
            System.Random rng,
            CardTooltipAssets tooltipAssets = null)
        {
            var packs = new List<RewardPackOffer>();
            if (round == null) return packs;

            int packCount = Mathf.Max(1, round.packsToOffer);
            int cardsPerPack = Mathf.Max(1, round.cardsPerPack);

            bool hasSuitFilter = round.allowedSuits != null && round.allowedSuits.Count > 0;
            bool hasFamilyFilter = round.allowedFamilies != null && round.allowedFamilies.Count > 0;

            bool useMixedSpecialAndSpanish =
                round.packGrouping == RewardPackGrouping.Auto &&
                !hasSuitFilter &&
                !hasFamilyFilter &&
                round.includeClassicSpanishCards;

            bool groupByFamily =
                round.packGrouping == RewardPackGrouping.BySpecialFamily ||
                (round.packGrouping == RewardPackGrouping.Auto && (hasFamilyFilter || !hasSuitFilter));

            if (useMixedSpecialAndSpanish)
            {
                // Mezcla de palos especiales + palos clásicos cuando se piden todas las cartas sin filtro
                var mixedKeys = new List<(bool isFamily, CardFamily family, Suit suit)>();
                for (int i = 0; i < PrimarySpecialFamilies.Length; i++)
                {
                    CardFamily f = PrimarySpecialFamilies[i];
                    if (FilterPool(catalog, round, forcedSuit: null, forcedFamily: f).Count > 0)
                        mixedKeys.Add((true, f, Suit.Oros));
                }
                for (int i = 0; i < AllSpanishSuits.Length; i++)
                {
                    Suit s = AllSpanishSuits[i];
                    if (FilterPool(catalog, round, forcedSuit: s, forcedFamily: CardFamily.Clasica).Count > 0)
                        mixedKeys.Add((false, CardFamily.Clasica, s));
                }

                if (mixedKeys.Count > 0)
                {
                    ShuffleInPlace(mixedKeys, rng);
                    for (int i = 0; i < packCount; i++)
                    {
                        var key = mixedKeys[i % mixedKeys.Count];
                        packs.Add(key.isFamily
                            ? CreateFamilyPack(round, catalog, rng, tooltipAssets, key.family, cardsPerPack)
                            : CreateSpanishSuitPack(round, catalog, rng, tooltipAssets, key.suit, cardsPerPack, forcedFamily: CardFamily.Clasica));
                    }
                    return packs;
                }
            }

            if (groupByFamily)
            {
                List<CardFamily> candidateFamilies = hasFamilyFilter
                    ? Deduplicate(round.allowedFamilies)
                    : new List<CardFamily>(PrimarySpecialFamilies);

                var validFamilies = new List<CardFamily>();
                for (int i = 0; i < candidateFamilies.Count; i++)
                {
                    if (FilterPool(catalog, round, forcedSuit: null, forcedFamily: candidateFamilies[i]).Count > 0)
                    {
                        validFamilies.Add(candidateFamilies[i]);
                    }
                }

                // Si ninguna de las familias primarias tenía cartas (p. ej. catálogo reducido), buscar cualquier familia presente
                if (validFamilies.Count == 0 && catalog != null)
                {
                    for (int i = 0; i < catalog.Count; i++)
                    {
                        if (catalog[i] == null) continue;
                        CardFamily f = GetFamily(catalog[i]);
                        if (!validFamilies.Contains(f)) validFamilies.Add(f);
                    }
                }

                if (validFamilies.Count == 0)
                {
                    validFamilies.AddRange(candidateFamilies);
                }

                ShuffleInPlace(validFamilies, rng);

                for (int i = 0; i < packCount; i++)
                {
                    CardFamily family = validFamilies[i % validFamilies.Count];
                    packs.Add(CreateFamilyPack(round, catalog, rng, tooltipAssets, family, cardsPerPack));
                }
            }
            else
            {
                List<Suit> candidateSuits = hasSuitFilter
                    ? Deduplicate(round.allowedSuits)
                    : new List<Suit>(AllSpanishSuits);

                var validSuits = new List<Suit>();
                for (int i = 0; i < candidateSuits.Count; i++)
                {
                    if (FilterPool(catalog, round, forcedSuit: candidateSuits[i]).Count > 0)
                    {
                        validSuits.Add(candidateSuits[i]);
                    }
                }

                if (validSuits.Count == 0)
                {
                    validSuits.AddRange(candidateSuits);
                }

                ShuffleInPlace(validSuits, rng);

                for (int i = 0; i < packCount; i++)
                {
                    Suit suit = validSuits[i % validSuits.Count];
                    packs.Add(CreateSpanishSuitPack(round, catalog, rng, tooltipAssets, suit, cardsPerPack, forcedFamily: null));
                }
            }

            return packs;
        }

        private static RewardPackOffer CreateFamilyPack(
            RewardRoundConfig round,
            IReadOnlyList<CardData> catalog,
            System.Random rng,
            CardTooltipAssets tooltipAssets,
            CardFamily family,
            int cardsPerPack)
        {
            List<CardData> packPool = FilterPool(catalog, round, forcedSuit: null, forcedFamily: family);
            if (packPool.Count == 0) packPool = FilterPool(catalog, round);

            List<CardData> cards = PickRandomCards(packPool, cardsPerPack, rng);
            string label = round.showPackSuit ? FormatFamilyName(family) : "Misterioso";
            Color color = round.showPackSuit ? GetFamilyColor(family) : MysteryPackColor;
            Sprite emblem = round.showPackSuit && tooltipAssets != null
                ? tooltipAssets.GetSpecialFamilySprite(family)
                : null;

            return new RewardPackOffer(
                round.showPackSuit,
                spanishSuit: null,
                specialFamily: family,
                displayLabel: label,
                accentColor: color,
                emblemSprite: emblem,
                cards: cards);
        }

        private static RewardPackOffer CreateSpanishSuitPack(
            RewardRoundConfig round,
            IReadOnlyList<CardData> catalog,
            System.Random rng,
            CardTooltipAssets tooltipAssets,
            Suit suit,
            int cardsPerPack,
            CardFamily? forcedFamily)
        {
            List<CardData> packPool = FilterPool(catalog, round, forcedSuit: suit, forcedFamily: forcedFamily);
            if (packPool.Count == 0) packPool = FilterPool(catalog, round, forcedSuit: suit);
            if (packPool.Count == 0) packPool = FilterPool(catalog, round);

            List<CardData> cards = PickRandomCards(packPool, cardsPerPack, rng);
            string label = round.showPackSuit ? FormatSuitName(suit) : "Misterioso";
            Color color = round.showPackSuit ? GetSuitColor(suit) : MysteryPackColor;
            Sprite emblem = round.showPackSuit && tooltipAssets != null
                ? tooltipAssets.GetSuitSprite(suit)
                : null;

            return new RewardPackOffer(
                round.showPackSuit,
                spanishSuit: suit,
                specialFamily: forcedFamily,
                displayLabel: label,
                accentColor: color,
                emblemSprite: emblem,
                cards: cards);
        }

        public static string FormatSuitName(Suit suit) => suit.DisplayName();

        public static string FormatFamilyName(CardFamily family)
        {
            return family switch
            {
                CardFamily.Clasica => "Clásica",
                CardFamily.Criaturas => "Criaturas",
                CardFamily.Deportes => "Deportes",
                CardFamily.JuegosMesa => "Juegos de Mesa",
                CardFamily.Anime => "Anime",
                CardFamily.Videojuegos => "Videojuegos",
                CardFamily.JuegosAzar => "Juegos de Azar",
                _ => family.ToString()
            };
        }

        public static Color GetSuitColor(Suit suit)
        {
            return suit switch
            {
                Suit.Oros => OrosColor,
                Suit.Copas => CopasColor,
                Suit.Espadas => EspadasColor,
                Suit.Bastos => BastosColor,
                Suit.Anime => AnimeColor,
                Suit.Deportes => DeportesColor,
                Suit.Criaturas => CriaturasColor,
                Suit.JuegosMesa => JuegosMesaColor,
                _ => OrosColor
            };
        }

        public static Color GetFamilyColor(CardFamily family)
        {
            return family switch
            {
                CardFamily.Anime => AnimeColor,
                CardFamily.Deportes => DeportesColor,
                CardFamily.Criaturas => CriaturasColor,
                CardFamily.JuegosMesa => JuegosMesaColor,
                CardFamily.Videojuegos => VideojuegosColor,
                CardFamily.JuegosAzar => JuegosAzarColor,
                _ => OrosColor
            };
        }

        public static Color GetMysteryColor() => MysteryPackColor;

        private static void CollectMatching(
            IReadOnlyList<CardData> catalog,
            RewardRoundConfig round,
            Suit? forcedSuit,
            CardFamily? forcedFamily,
            bool allowClassic,
            List<CardData> destination)
        {
            destination.Clear();
            bool filterByAllowedSuits = round.allowedSuits != null && round.allowedSuits.Count > 0;
            bool filterByAllowedFamilies = round.allowedFamilies != null && round.allowedFamilies.Count > 0;

            for (int i = 0; i < catalog.Count; i++)
            {
                CardData card = catalog[i];
                if (card == null) continue;

                if (!round.includeKings && CardDataCatalog.IsKing(card)) continue;

                bool isClassic = IsClassicSpanishCard(card);
                if (isClassic && !allowClassic) continue;

                CardFamily family = GetFamily(card);
                if (forcedFamily.HasValue && family != forcedFamily.Value) continue;
                if (filterByAllowedFamilies && !round.allowedFamilies.Contains(family)) continue;

                bool hasSuit = TryGetSpanishSuit(card, out Suit cardSuit);
                if (forcedSuit.HasValue)
                {
                    if (!hasSuit || cardSuit != forcedSuit.Value) continue;
                }
                else if (filterByAllowedSuits)
                {
                    if (!hasSuit || !round.allowedSuits.Contains(cardSuit)) continue;
                }

                destination.Add(card);
            }
        }

        private static List<CardData> PickRandomCards(List<CardData> pool, int count, System.Random rng)
        {
            var result = new List<CardData>(count);
            if (pool == null || pool.Count == 0 || count <= 0) return result;

            var remaining = new List<CardData>(pool);
            for (int i = 0; i < count; i++)
            {
                if (remaining.Count == 0)
                {
                    // Si piden más cartas que el tamaño del pool, rellenar permitiendo repetición para no devolver menos
                    remaining.AddRange(pool);
                }

                int index = rng != null ? rng.Next(0, remaining.Count) : UnityEngine.Random.Range(0, remaining.Count);
                result.Add(remaining[index]);
                remaining.RemoveAt(index);
            }

            return result;
        }

        private static List<T> Deduplicate<T>(List<T> source)
        {
            var list = new List<T>();
            if (source == null) return list;
            for (int i = 0; i < source.Count; i++)
            {
                if (!list.Contains(source[i])) list.Add(source[i]);
            }
            return list;
        }

        private static void ShuffleInPlace<T>(List<T> list, System.Random rng)
        {
            if (list == null || list.Count <= 1) return;
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng != null ? rng.Next(0, i + 1) : UnityEngine.Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
