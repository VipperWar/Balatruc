using System;
using System.Collections.Generic;
using Balatruc.Core.Cards;
using CraftCards;
using UnityEngine;

namespace Balatruc.Rewards
{
    /// <summary>
    /// Modalidad de una ronda en la escena <c>Recompensa</c>.
    /// </summary>
    public enum RewardMode
    {
        /// <summary>Muestra X cartas aleatorias para que el jugador elija directamente.</summary>
        ChooseCard,

        /// <summary>Muestra X sobres (con Y cartas cada uno) para que el jugador elija y abra uno.</summary>
        ChooseBoosterPack
    }

    /// <summary>
    /// Cómo se agrupan e identifican los sobres en modo <see cref="RewardMode.ChooseBoosterPack"/>.
    /// </summary>
    public enum RewardPackGrouping
    {
        /// <summary>
        /// Automático: si se filtran palos españoles sin familias usa palos españoles; si se filtran familias
        /// o no hay filtro (cartas especiales por defecto) usa los palos especiales (Anime, Deportes, Criaturas, Juegos de Mesa).
        /// </summary>
        Auto,

        /// <summary>Agrupa y muestra los sobres por palo especial / familia temática.</summary>
        BySpecialFamily,

        /// <summary>Agrupa y muestra los sobres por palo de la baraja española (Oros, Copas, Espadas, Bastos).</summary>
        BySpanishSuit
    }

    /// <summary>
    /// Configuración de una sola ronda de recompensa (cartas sueltas o sobres).
    /// </summary>
    [Serializable]
    public sealed class RewardRoundConfig
    {
        [Tooltip("Elegir entre cartas aleatorias sueltas o elegir y abrir un sobre con varias cartas.")]
        public RewardMode mode = RewardMode.ChooseCard;

        [Header("Filtro de Palos")]
        [Tooltip("Palos clásicos (Oros, Copas, Espadas, Bastos) permitidos. Vacío = sin restricción por palo español.")]
        public List<Suit> allowedSuits = new List<Suit>();

        [Tooltip("Palos especiales / familias temáticas permitidas (Anime, Deportes, Criaturas, JuegosMesa, etc.). Vacío = todas.")]
        public List<CardFamily> allowedFamilies = new List<CardFamily>();

        [Tooltip("Si está activo, también pueden salir cartas clásicas de la baraja española (siempre se incluyen si el filtro incluye CardFamily.Clasica o no hay cartas especiales suficientes).")]
        public bool includeClassicSpanishCards = false;

        [Tooltip("Si está activo, también pueden aparecer Reyes en las recompensas aleatorias.")]
        public bool includeKings = true;

        [Header("Modo Cartas Aleatorias")]
        [Tooltip("Cuántas cartas aleatorias se ofrecen a elegir.")]
        [Min(1)] public int cardsToOffer = 3;

        [Tooltip("Cuántas cartas puede elegir el jugador de entre las ofrecidas.")]
        [Min(1)] public int cardsToPick = 1;

        [Header("Modo Sobres")]
        [Tooltip("Cuántos sobres se muestran a elegir.")]
        [Min(1)] public int packsToOffer = 3;

        [Tooltip("Cuántas cartas contiene cada sobre.")]
        [Min(1)] public int cardsPerPack = 3;

        [Tooltip("Cuántas cartas se queda el jugador al abrir el sobre. 0 (o >= cardsPerPack) = se queda TODAS las cartas del sobre.")]
        [Min(0)] public int cardsToPickFromPack = 0;

        [Tooltip("Si está activo, cada sobre muestra el icono, color y nombre de su palo. Si no, se muestra como sobre misterioso.")]
        public bool showPackSuit = true;

        [Tooltip("Cómo se agrupan e identifican los sobres (Auto prioriza los palos especiales cuando no se filtran palos españoles).")]
        public RewardPackGrouping packGrouping = RewardPackGrouping.Auto;

        [Header("Opciones de Ronda")]
        [Tooltip("Título personalizado opcional para la cabecera de esta ronda.")]
        public string titleOverride = string.Empty;

        public RewardRoundConfig Clone()
        {
            return new RewardRoundConfig
            {
                mode = mode,
                allowedSuits = allowedSuits != null ? new List<Suit>(allowedSuits) : new List<Suit>(),
                allowedFamilies = allowedFamilies != null ? new List<CardFamily>(allowedFamilies) : new List<CardFamily>(),
                includeClassicSpanishCards = includeClassicSpanishCards,
                includeKings = includeKings,
                cardsToOffer = Mathf.Max(1, cardsToOffer),
                cardsToPick = Mathf.Max(1, cardsToPick),
                packsToOffer = Mathf.Max(1, packsToOffer),
                cardsPerPack = Mathf.Max(1, cardsPerPack),
                cardsToPickFromPack = Mathf.Max(0, cardsToPickFromPack),
                showPackSuit = showPackSuit,
                packGrouping = packGrouping,
                titleOverride = titleOverride ?? string.Empty
            };
        }
    }

    /// <summary>
    /// Parámetros completos para lanzar la escena <c>Recompensa</c>.
    /// Permite controlar los palos de los que buscar cartas, si se eligen X cartas aleatorias o X sobres con Y cartas,
    /// si los sobres muestran de qué palo son y cuántas rondas existen (homogéneas o personalizadas por ronda).
    /// </summary>
    [Serializable]
    public sealed class RewardSetup
    {
        [Header("Configuración General")]
        [Tooltip("Elegir entre X cartas aleatorias o entre X sobres con Y cartas.")]
        public RewardMode mode = RewardMode.ChooseCard;

        [Tooltip("Número de rondas de elegir cartas o sobres (ignorado si se rellena customRounds).")]
        [Min(1)] public int rounds = 1;

        [Header("Filtro de Palos")]
        [Tooltip("Palos clásicos (Oros, Copas, Espadas, Bastos) de los que se buscarán cartas. Vacío = todos.")]
        public List<Suit> allowedSuits = new List<Suit>();

        [Tooltip("Palos especiales / familias temáticas de las que se buscarán cartas. Vacío = todas.")]
        public List<CardFamily> allowedFamilies = new List<CardFamily>();

        [Tooltip("Incluir cartas clásicas de la baraja española en el pool aleatorio.")]
        public bool includeClassicSpanishCards = false;

        [Tooltip("Incluir Reyes en el pool aleatorio.")]
        public bool includeKings = true;

        [Header("Cartas Aleatorias (Mode = ChooseCard)")]
        [Min(1)] public int cardsToOffer = 3;
        [Min(1)] public int cardsToPick = 1;

        [Header("Sobres (Mode = ChooseBoosterPack)")]
        [Min(1)] public int packsToOffer = 3;
        [Min(1)] public int cardsPerPack = 3;
        [Tooltip("0 = te llevas todas las cartas del sobre. >0 = eliges esa cantidad de entre las cartas del sobre.")]
        [Min(0)] public int cardsToPickFromPack = 0;
        [Tooltip("Si es true, los sobres muestran de qué palo son. Si es false, el palo queda oculto hasta abrirlos.")]
        public bool showPackSuit = true;
        [Tooltip("Cómo se agrupan e identifican los sobres (Auto prioriza los palos especiales salvo que se filtren palos españoles).")]
        public RewardPackGrouping packGrouping = RewardPackGrouping.Auto;

        [Header("Rondas Personalizadas (Opcional)")]
        [Tooltip("Si contiene al menos una entrada, se ejecuta cada ronda en orden con su propia configuración.")]
        public List<RewardRoundConfig> customRounds = new List<RewardRoundConfig>();

        [Header("Opciones")]
        [Tooltip("Si es true, las cartas conseguidas se añaden automáticamente a PlayerCardCollection.")]
        public bool grantToCollection = true;

        [Tooltip("Título opcional para la cabecera (vacío = título automático según la modalidad).")]
        public string titleOverride = string.Empty;

        /// <summary>Semilla opcional para resultados deterministas.</summary>
        public int? Seed { get; set; }

        /// <summary>Catálogo alternativo opcional (útil en pruebas unitarias o pools a medida).</summary>
        public IReadOnlyList<CardData> CustomCatalogOverride { get; set; }

        /// <summary>
        /// Callback invocado al regresar a la escena previa con todas las cartas obtenidas a lo largo de las rondas.
        /// </summary>
        public Action<IReadOnlyList<CardData>> OnCompleted { get; set; }

        /// <summary>Construye la lista efectiva de rondas a ejecutar en la escena.</summary>
        public List<RewardRoundConfig> BuildRounds()
        {
            var result = new List<RewardRoundConfig>();

            if (customRounds != null && customRounds.Count > 0)
            {
                for (int i = 0; i < customRounds.Count; i++)
                {
                    if (customRounds[i] != null) result.Add(customRounds[i].Clone());
                }
            }

            if (result.Count == 0)
            {
                int count = Mathf.Max(1, rounds);
                var template = new RewardRoundConfig
                {
                    mode = mode,
                    allowedSuits = allowedSuits != null ? new List<Suit>(allowedSuits) : new List<Suit>(),
                    allowedFamilies = allowedFamilies != null ? new List<CardFamily>(allowedFamilies) : new List<CardFamily>(),
                    includeClassicSpanishCards = includeClassicSpanishCards,
                    includeKings = includeKings,
                    cardsToOffer = Mathf.Max(1, cardsToOffer),
                    cardsToPick = Mathf.Max(1, cardsToPick),
                    packsToOffer = Mathf.Max(1, packsToOffer),
                    cardsPerPack = Mathf.Max(1, cardsPerPack),
                    cardsToPickFromPack = Mathf.Max(0, cardsToPickFromPack),
                    showPackSuit = showPackSuit,
                    packGrouping = packGrouping,
                    titleOverride = titleOverride
                };

                for (int i = 0; i < count; i++)
                {
                    result.Add(template.Clone());
                }
            }

            return result;
        }

        /// <summary>
        /// Crea una recompensa de elegir entre <paramref name="cardsToOffer"/> cartas aleatorias durante <paramref name="rounds"/> rondas.
        /// </summary>
        public static RewardSetup CreateCardChoice(
            int cardsToOffer = 3,
            int rounds = 1,
            IEnumerable<Suit> allowedSuits = null,
            IEnumerable<CardFamily> allowedFamilies = null,
            int cardsToPick = 1,
            bool includeKings = true,
            bool includeClassicSpanishCards = false,
            bool grantToCollection = true,
            int? seed = null,
            string titleOverride = null,
            Action<IReadOnlyList<CardData>> onCompleted = null)
        {
            return new RewardSetup
            {
                mode = RewardMode.ChooseCard,
                rounds = Mathf.Max(1, rounds),
                cardsToOffer = Mathf.Max(1, cardsToOffer),
                cardsToPick = Mathf.Max(1, cardsToPick),
                allowedSuits = allowedSuits != null ? new List<Suit>(allowedSuits) : new List<Suit>(),
                allowedFamilies = allowedFamilies != null ? new List<CardFamily>(allowedFamilies) : new List<CardFamily>(),
                includeKings = includeKings,
                includeClassicSpanishCards = includeClassicSpanishCards,
                grantToCollection = grantToCollection,
                Seed = seed,
                titleOverride = titleOverride ?? string.Empty,
                OnCompleted = onCompleted
            };
        }

        /// <summary>
        /// Crea una recompensa de elegir entre <paramref name="packsToOffer"/> sobres con <paramref name="cardsPerPack"/> cartas cada uno.
        /// </summary>
        public static RewardSetup CreateBoosterChoice(
            int packsToOffer = 3,
            int cardsPerPack = 3,
            bool showPackSuit = true,
            int rounds = 1,
            IEnumerable<Suit> allowedSuits = null,
            IEnumerable<CardFamily> allowedFamilies = null,
            int cardsToPickFromPack = 0,
            bool includeKings = true,
            bool includeClassicSpanishCards = false,
            bool grantToCollection = true,
            int? seed = null,
            string titleOverride = null,
            Action<IReadOnlyList<CardData>> onCompleted = null,
            RewardPackGrouping packGrouping = RewardPackGrouping.Auto)
        {
            return new RewardSetup
            {
                mode = RewardMode.ChooseBoosterPack,
                rounds = Mathf.Max(1, rounds),
                packsToOffer = Mathf.Max(1, packsToOffer),
                cardsPerPack = Mathf.Max(1, cardsPerPack),
                cardsToPickFromPack = Mathf.Max(0, cardsToPickFromPack),
                showPackSuit = showPackSuit,
                packGrouping = packGrouping,
                allowedSuits = allowedSuits != null ? new List<Suit>(allowedSuits) : new List<Suit>(),
                allowedFamilies = allowedFamilies != null ? new List<CardFamily>(allowedFamilies) : new List<CardFamily>(),
                includeKings = includeKings,
                includeClassicSpanishCards = includeClassicSpanishCards,
                grantToCollection = grantToCollection,
                Seed = seed,
                titleOverride = titleOverride ?? string.Empty,
                OnCompleted = onCompleted
            };
        }

        /// <summary>
        /// Crea una recompensa con varias rondas heterogéneas (p. ej. ronda 1 de sobres y ronda 2 de cartas sueltas).
        /// </summary>
        public static RewardSetup CreateCustomRounds(
            IEnumerable<RewardRoundConfig> rounds,
            bool grantToCollection = true,
            int? seed = null,
            Action<IReadOnlyList<CardData>> onCompleted = null)
        {
            var setup = new RewardSetup
            {
                grantToCollection = grantToCollection,
                Seed = seed,
                OnCompleted = onCompleted
            };

            if (rounds != null)
            {
                foreach (RewardRoundConfig r in rounds)
                {
                    if (r != null) setup.customRounds.Add(r.Clone());
                }
            }

            setup.rounds = Mathf.Max(1, setup.customRounds.Count);
            return setup;
        }
    }
}
