using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Balatruc.Combat;
using Balatruc.Core.Cards;
using Balatruc.Core.Cards.Special;
using Balatruc.Core.Truc;
using Balatruc.Deck;
using CraftCards;
using UnityEngine;

namespace Balatruc.Presentation.Cards
{
    public readonly struct CardTooltipData
    {
        public readonly bool IsKing;

        /// <summary>
        /// Índice 0..8 en la escalera de fuerza del Truc (4, 5, 6, 7 C/B, 3, 7 O, 7 E, 1 B, 1 E), o -1 si no tiene número base.
        /// </summary>
        public readonly int HighlightedRankSlot;

        public readonly string Title;
        public readonly string Description;

        /// <summary>True solo cuando existe una partida activa; fuera de partida la sección de efecto queda vacía.</summary>
        public readonly bool HasMatchContext;

        /// <summary>Delta total de niveles aplicado actualmente sobre esta carta (10 puntos de poder = 1 nivel).</summary>
        public readonly float ActiveLevelDelta;

        /// <summary>Texto grande principal del apartado de efectos activos (ej. "+2", "-1", "+1,5", "0"). Vacío fuera de partida.</summary>
        public readonly string ActiveLevelTotalText;

        /// <summary>Desglose conciso debajo del número grande (ej. "Michael Jordan +2; Muhammad Ali +1"). Sin textos de condiciones.</summary>
        public readonly string ActiveEffectBreakdown;

        /// <summary>True si el efecto principal es un estado negativo especial (ej. Rey desactivado).</summary>
        public readonly bool IsNegativeState;

        /// <summary>True si el efecto principal es un estado positivo no numérico (ej. Rey de Envit o rescate activo).</summary>
        public readonly bool IsPositiveState;

        public readonly Sprite SuitSprite;
        public readonly string SuitLabel;

        /// <summary>Resumen combinado (útil para depuración y pruebas).</summary>
        public string ActiveEffectNow
        {
            get
            {
                if (!HasMatchContext) return string.Empty;
                if (string.IsNullOrWhiteSpace(ActiveEffectBreakdown)) return ActiveLevelTotalText ?? string.Empty;
                if (string.IsNullOrWhiteSpace(ActiveLevelTotalText)) return ActiveEffectBreakdown;
                return $"{ActiveLevelTotalText}\n{ActiveEffectBreakdown}";
            }
        }

        public CardTooltipData(
            bool isKing,
            int highlightedRankSlot,
            string title,
            string description,
            bool hasMatchContext,
            float activeLevelDelta,
            string activeLevelTotalText,
            string activeEffectBreakdown,
            Sprite suitSprite,
            string suitLabel,
            bool isPositiveState = false,
            bool isNegativeState = false)
        {
            IsKing = isKing;
            HighlightedRankSlot = highlightedRankSlot;
            Title = title;
            Description = description;
            HasMatchContext = hasMatchContext;
            ActiveLevelDelta = activeLevelDelta;
            ActiveLevelTotalText = activeLevelTotalText;
            ActiveEffectBreakdown = activeEffectBreakdown;
            SuitSprite = suitSprite;
            SuitLabel = suitLabel;
            IsPositiveState = isPositiveState;
            IsNegativeState = isNegativeState;
        }
    }

    /// <summary>
    /// Construye la información mostrada en la ventana de ayuda de una carta (jerarquía base, nombre,
    /// descripción, palo y efecto activo en el instante actual de la partida).
    /// </summary>
    public static class CardTooltipInfoBuilder
    {
        private const float PowerPerLevel = 10f;
        private static readonly CultureInfo SpanishCulture = CultureInfo.GetCultureInfo("es-ES");

        public static CardTooltipData Build(CardData data, Transform cardTransform)
        {
            if (data == null)
            {
                return new CardTooltipData(false, -1, string.Empty, string.Empty, false, 0f, string.Empty, string.Empty, null, string.Empty);
            }

            PartidaCartasManager match = UnityEngine.Object.FindFirstObjectByType<PartidaCartasManager>();
            if (match == null || !match.isActiveAndEnabled || match.CurrentHand == null)
            {
                return BuildWithoutMatch(data);
            }

            int side = DetermineCardSide(cardTransform);
            bool isOnTable = IsCardInDropZone(match, cardTransform);
            IReadOnlyList<CardModel> activeKings = ResolveActiveKingsFromMatch(match, match.CurrentHand.Context, side);

            return BuildForMatch(data, match.CurrentHand, side, isOnTable, activeKings);
        }

        public static CardTooltipData BuildWithoutMatch(CardData data)
        {
            if (data == null)
            {
                return new CardTooltipData(false, -1, string.Empty, string.Empty, false, 0f, string.Empty, string.Empty, null, string.Empty);
            }

            CardTooltipAssets assets = CardTooltipAssets.Instance;
            bool isKing = CardDataCatalog.IsKing(data);
            bool hasModel = PartidaCartasManager.TryConvertirCardDataAModelo(data, out CardModel model);
            bool isSpecial = hasModel && model.IsSpecial;

            int highlightedSlot = isKing ? -1 : ResolveBaseRankSlot(model, hasModel);
            string title = ResolveTitle(data, model, hasModel, isKing, isSpecial);
            string description = ResolveDescription(data, model, hasModel, isKing, isSpecial);
            ResolveSuitVisual(data, model, hasModel, isSpecial, assets, out Sprite suitSprite, out string suitLabel);

            return new CardTooltipData(
                isKing,
                highlightedSlot,
                title,
                description,
                hasMatchContext: false,
                activeLevelDelta: 0f,
                activeLevelTotalText: string.Empty,
                activeEffectBreakdown: string.Empty,
                suitSprite: suitSprite,
                suitLabel: suitLabel);
        }

        /// <summary>
        /// Construye los datos del tooltip para una carta dentro de una partida concreta (testeable sin escena activa).
        /// </summary>
        public static CardTooltipData BuildForMatch(
            CardData data,
            TrucHand hand,
            int side,
            bool isOnTable = false,
            IReadOnlyList<CardModel> activeKings = null)
        {
            if (data == null)
            {
                return new CardTooltipData(false, -1, string.Empty, string.Empty, false, 0f, string.Empty, string.Empty, null, string.Empty);
            }

            if (hand == null)
            {
                return BuildWithoutMatch(data);
            }

            CardTooltipAssets assets = CardTooltipAssets.Instance;
            bool isKing = CardDataCatalog.IsKing(data);
            bool hasModel = PartidaCartasManager.TryConvertirCardDataAModelo(data, out CardModel model);
            bool isSpecial = hasModel && model.IsSpecial;

            IReadOnlyList<CardModel> kings = activeKings ?? hand.Context?.GetActiveKings(side) ?? Array.Empty<CardModel>();

            // Reutilizar la instancia viva de la mano o de los reyes activos si existe para reflejar estado real del duelo
            if (hasModel)
            {
                model = FindLiveModel(model, isKing, hand, side, kings) ?? model;
            }

            int highlightedSlot = isKing ? -1 : ResolveBaseRankSlot(model, hasModel);
            string title = ResolveTitle(data, model, hasModel, isKing, isSpecial);
            if (hasModel && isSpecial && ExodiaPieceModifier.IsExodiaId(model.Id))
            {
                int exodiaProgress = hand.Context != null ? hand.Context.GetExodiaPieceCount(side) : 0;
                title = ExodiaPieceModifier.GetDisplayNameForStage(exodiaProgress);
            }
            string description = ResolveDescription(data, model, hasModel, isKing, isSpecial);
            ResolveSuitVisual(data, model, hasModel, isSpecial, assets, out Sprite suitSprite, out string suitLabel);

            return BuildMatchEffectData(
                model,
                hasModel,
                isKing,
                isSpecial,
                highlightedSlot,
                title,
                description,
                suitSprite,
                suitLabel,
                hand,
                side,
                isOnTable,
                kings);
        }

        /// <summary>
        /// Construye los datos del tooltip directamente desde un <see cref="CardModel"/> en partida (útil para pruebas exhaustivas).
        /// </summary>
        public static CardTooltipData BuildForModelInMatch(
            CardModel model,
            bool isKing,
            TrucHand hand,
            int side,
            bool isOnTable = false,
            IReadOnlyList<CardModel> activeKings = null)
        {
            if (model == null)
            {
                return new CardTooltipData(isKing, -1, string.Empty, string.Empty, false, 0f, string.Empty, string.Empty, null, string.Empty);
            }

            bool isSpecial = model.IsSpecial;
            int highlightedSlot = isKing ? -1 : ResolveBaseRankSlot(model, true);
            string title = isSpecial ? model.Name : $"{(model.Number == 1 ? "As" : model.Number.ToString())} de {FormatSuitName(model.Suit)}";
            string description = isSpecial
                ? (model.Modifier?.Description ?? string.Empty)
                : (isKing
                    ? "Rey clásico de la baraja española.\nSin efecto pasivo adicional."
                    : $"Carta clásica de la baraja española.\nValor para el Envit: {model.EnvitValue}.");

            if (hand == null)
            {
                return new CardTooltipData(
                    isKing,
                    highlightedSlot,
                    title,
                    description,
                    hasMatchContext: false,
                    activeLevelDelta: 0f,
                    activeLevelTotalText: string.Empty,
                    activeEffectBreakdown: string.Empty,
                    suitSprite: null,
                    suitLabel: isSpecial ? FormatFamilyName(model.Family) : FormatSuitName(model.Suit));
            }

            IReadOnlyList<CardModel> kings = activeKings ?? hand.Context?.GetActiveKings(side) ?? Array.Empty<CardModel>();

            return BuildMatchEffectData(
                model,
                hasModel: true,
                isKing: isKing,
                isSpecial: isSpecial,
                highlightedSlot: highlightedSlot,
                title: title,
                description: description,
                suitSprite: null,
                suitLabel: isSpecial ? FormatFamilyName(model.Family) : FormatSuitName(model.Suit),
                hand: hand,
                side: side,
                isOnTable: isOnTable,
                activeKings: kings);
        }

        public static string FormatSignedLevels(float levels)
        {
            float rounded = (float)Math.Round(levels, 2, MidpointRounding.AwayFromZero);
            if (Math.Abs(rounded) < 0.005f)
            {
                return "0";
            }

            string sign = rounded > 0f ? "+" : "-";
            float abs = Math.Abs(rounded);
            string magnitude = Math.Abs(abs - Math.Round(abs)) < 0.005f
                ? ((int)Math.Round(abs)).ToString(SpanishCulture)
                : abs.ToString("0.##", SpanishCulture);

            return sign + magnitude;
        }

        private static CardTooltipData BuildMatchEffectData(
            CardModel model,
            bool hasModel,
            bool isKing,
            bool isSpecial,
            int highlightedSlot,
            string title,
            string description,
            Sprite suitSprite,
            string suitLabel,
            TrucHand hand,
            int side,
            bool isOnTable,
            IReadOnlyList<CardModel> activeKings)
        {
            TrucContext context = hand.Context;

            if (isKing)
            {
                EvaluateActiveKingSummary(
                    model,
                    isSpecial,
                    side,
                    hand,
                    context,
                    out float kingLevelDelta,
                    out string kingBigText,
                    out string kingBreakdown,
                    out bool kingPositive,
                    out bool kingNegative);

                return new CardTooltipData(
                    isKing: true,
                    highlightedRankSlot: -1,
                    title: title,
                    description: description,
                    hasMatchContext: true,
                    activeLevelDelta: kingLevelDelta,
                    activeLevelTotalText: kingBigText,
                    activeEffectBreakdown: kingBreakdown,
                    suitSprite: suitSprite,
                    suitLabel: suitLabel,
                    isPositiveState: kingPositive,
                    isNegativeState: kingNegative);
            }

            EvaluatePlayableCardSummary(
                model,
                hasModel,
                isSpecial,
                side,
                hand,
                context,
                isOnTable,
                activeKings,
                out float totalLevelDelta,
                out string breakdown,
                out bool hasPositiveSpecial,
                out bool hasNegativeSpecial);

            string bigText = FormatSignedLevels(totalLevelDelta);

            return new CardTooltipData(
                isKing: false,
                highlightedRankSlot: highlightedSlot,
                title: title,
                description: description,
                hasMatchContext: true,
                activeLevelDelta: totalLevelDelta,
                activeLevelTotalText: bigText,
                activeEffectBreakdown: breakdown,
                suitSprite: suitSprite,
                suitLabel: suitLabel,
                isPositiveState: totalLevelDelta > 0.005f || (Math.Abs(totalLevelDelta) < 0.005f && hasPositiveSpecial),
                isNegativeState: totalLevelDelta < -0.005f || (Math.Abs(totalLevelDelta) < 0.005f && hasNegativeSpecial));
        }

        /// <summary>
        /// Evalúa el total de niveles (+/- X) y el desglose conciso (ej. "Michael Jordan +2; Muhammad Ali +1")
        /// para una carta jugable en el estado actual de la partida. Nunca incluye condiciones ni mensajes "Inactivo".
        /// </summary>
        private static void EvaluatePlayableCardSummary(
            CardModel model,
            bool hasModel,
            bool isSpecial,
            int side,
            TrucHand hand,
            TrucContext context,
            bool isOnTable,
            IReadOnlyList<CardModel> activeKings,
            out float totalLevels,
            out string breakdown,
            out bool hasPositiveSpecial,
            out bool hasNegativeSpecial)
        {
            totalLevels = 0f;
            hasPositiveSpecial = false;
            hasNegativeSpecial = false;

            var entries = new List<string>();
            if (!hasModel || model == null || isOnTable)
            {
                breakdown = string.Empty;
                return;
            }

            int otherSide = 1 - side;
            int currentTrickIndex = hand.TrucWinners.Count;
            CardModel oppCardOnTable = (hand.CurrentTrucFirstSide == otherSide) ? hand.CurrentTrucFirstCard : null;
            string cardShortName = GetShortName(model, "Carta");
            string id = model.Id ?? string.Empty;

            bool ownSilenced = (context != null && context.IsNextCardSilenced(side)) ||
                               (oppCardOnTable != null && oppCardOnTable.Modifier is PikachuShockModifier);

            // Musashi anula todos los modificadores temporales (propios, reyes y pendientes)
            if (!ownSilenced && isSpecial && id.Equals(MusashiDuelModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                breakdown = $"{cardShortName} (solo nivel base)";
                return;
            }

            bool clearsPendingPenalties = false;
            bool grantsOwnShield = false;
            int activePowerEffectCount = 0;

            // 1. Efecto propio de la carta (solo si está activo ahora y no ha sido anulado por Pikachu)
            if (isSpecial)
            {
                if (ownSilenced)
                {
                    entries.Add("Efecto anulado (Pikachu)");
                    hasNegativeSpecial = true;
                }
                else
                {
                    float beforeOwn = totalLevels;
                    EvaluateOwnCardActiveContribution(
                        model,
                        cardShortName,
                        id,
                        side,
                        otherSide,
                        currentTrickIndex,
                        oppCardOnTable,
                        hand,
                        context,
                        entries,
                        ref totalLevels,
                        ref clearsPendingPenalties,
                        ref grantsOwnShield,
                        ref hasPositiveSpecial,
                        ref hasNegativeSpecial);
                    if (Math.Abs(totalLevels - beforeOwn) > 0.005f) activePowerEffectCount++;
                }
            }

            // 2. Efectos de los Reyes pasivos activos sobre esta carta (excluyendo Balatro, que se calcula al final)
            int tragaperrasAttributedBonus = 0;
            bool kingGrantsShield = false;
            CardModel activeBalatroKing = null;
            if (activeKings != null && (context == null || !context.IsKingDisabled(side)))
            {
                for (int i = 0; i < activeKings.Count; i++)
                {
                    CardModel king = activeKings[i];
                    if (king == null || !king.IsSpecial) continue;

                    if (king.Modifier is BalatroComboModifier)
                    {
                        activeBalatroKing = king;
                        continue;
                    }

                    float beforeKing = totalLevels;
                    EvaluateKingContributionOnCard(
                        king,
                        model,
                        side,
                        otherSide,
                        currentTrickIndex,
                        oppCardOnTable,
                        hand,
                        context,
                        entries,
                        ref totalLevels,
                        ref tragaperrasAttributedBonus,
                        ref kingGrantsShield);
                    if (Math.Abs(totalLevels - beforeKing) > 0.005f) activePowerEffectCount++;
                }
            }

            // 3. Modificadores pendientes en el contexto (bonos, penalizaciones, palo debilitado, escudo)
            if (context != null)
            {
                bool hasShield = context.HasPenaltyShield(side) || grantsOwnShield || kingGrantsShield;

                int pendingBonus = context.GetPendingPowerBonus(side);
                int remainingPendingBonus = Math.Max(0, pendingBonus - tragaperrasAttributedBonus);
                if (remainingPendingBonus > 0)
                {
                    float delta = remainingPendingBonus / PowerPerLevel;
                    totalLevels += delta;
                    activePowerEffectCount++;
                    string bonusSource = context.HasHourglassBonusReady(side) ? "Reloj de arena" : "Bono pendiente";
                    entries.Add($"{bonusSource} {FormatSignedLevels(delta)}");
                }

                int hourglassRemaining = context.GetHourglassRemaining(side);
                if (hourglassRemaining > 0)
                {
                    entries.Add(hourglassRemaining == 1 ? "Reloj de arena (1 baza)" : $"Reloj de arena ({hourglassRemaining} bazas)");
                    hasPositiveSpecial = true;
                }

                if (context.TryGetPendingFamilyPowerBonus(side, out CardFamily requiredFamily, out int familyBonus) &&
                    model.Family == requiredFamily && familyBonus > 0)
                {
                    float delta = familyBonus / PowerPerLevel;
                    totalLevels += delta;
                    activePowerEffectCount++;
                    entries.Add($"Xavi e Iniesta {FormatSignedLevels(delta)}");
                }

                int pendingPenalty = context.GetPendingPowerPenalty(side);
                if (pendingPenalty > 0 && !clearsPendingPenalties)
                {
                    if (hasShield)
                    {
                        entries.Add("Escudo (bloquea bajada)");
                        hasPositiveSpecial = true;
                    }
                    else
                    {
                        float delta = -pendingPenalty / PowerPerLevel;
                        totalLevels += delta;
                        activePowerEffectCount++;
                        entries.Add($"Penalización {FormatSignedLevels(delta)}");
                    }
                }
                else if (hasShield && !grantsOwnShield && !kingGrantsShield)
                {
                    entries.Add("Escudo");
                    hasPositiveSpecial = true;
                }

                Suit? weakSuit = context.GetMarkedWeakSuit(side);
                if (weakSuit.HasValue && model.HasSuit && model.Suit == weakSuit.Value)
                {
                    if (!hasShield && !clearsPendingPenalties)
                    {
                        totalLevels -= 1f;
                        activePowerEffectCount++;
                        entries.Add($"Palo debilitado -1");
                    }
                }
            }

            // 4. Rey Balatro: +1 nivel por cada efecto a partir del 2.º (sin contarse a sí mismo)
            if (activeBalatroKing != null)
            {
                int balatroBonus = BalatroComboModifier.CalculateBonus(activePowerEffectCount);
                if (balatroBonus > 0)
                {
                    AddLevelEntry(entries, GetShortName(activeBalatroKing, "Balatro"), balatroBonus / PowerPerLevel, ref totalLevels);
                }
            }

            // 5. Ike: duplica los efectos sobre sí mismo y divide a la mitad los del rival
            bool selfIsIke = !ownSilenced && isSpecial && id.Equals(IkeAetherModifier.CardId, StringComparison.OrdinalIgnoreCase);
            bool oppIsIke = oppCardOnTable != null && oppCardOnTable.Modifier is IkeAetherModifier;
            if ((selfIsIke || oppIsIke) && Math.Abs(totalLevels) > 0.005f)
            {
                float mult = (selfIsIke ? IkeAetherModifier.SelfEffectMultiplier : 1f) *
                             (oppIsIke ? IkeAetherModifier.OpponentEffectMultiplier : 1f);
                if (Math.Abs(mult - 1f) > 0.005f)
                {
                    totalLevels *= mult;
                    entries.Add(mult > 1f ? "Ike ×2" : "Ike ÷2");
                }
            }

            breakdown = entries.Count > 0 ? string.Join("; ", entries) : string.Empty;
        }

        private static void EvaluateOwnCardActiveContribution(
            CardModel model,
            string shortName,
            string id,
            int side,
            int otherSide,
            int currentTrickIndex,
            CardModel oppCardOnTable,
            TrucHand hand,
            TrucContext context,
            List<string> entries,
            ref float totalLevels,
            ref bool clearsPendingPenalties,
            ref bool grantsOwnShield,
            ref bool hasPositiveSpecial,
            ref bool hasNegativeSpecial)
        {
            if (id.Equals(AlcarazReturnModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (oppCardOnTable != null)
                {
                    AddLevelEntry(entries, shortName, AlcarazReturnModifier.ReturnBonus / PowerPerLevel, ref totalLevels);
                }
                return;
            }

            if (id.Equals(AlonsoPitstopModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (currentTrickIndex == 0 && model.BasePower > 0)
                {
                    AddLevelEntry(entries, shortName, -model.BasePower / PowerPerLevel, ref totalLevels);
                }
                return;
            }

            if (id.Equals(BilesRoutineModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                float delta = (BilesRoutineModifier.PerfectPower - model.BasePower) / PowerPerLevel;
                AddLevelEntry(entries, shortName, delta, ref totalLevels);
                return;
            }

            if (id.Equals(JordanClutchModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (currentTrickIndex >= 2)
                {
                    AddLevelEntry(entries, shortName, JordanClutchModifier.BonusPower / PowerPerLevel, ref totalLevels);
                }
                return;
            }

            if (id.Equals(LeeroyJenkinsModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (currentTrickIndex == 0)
                {
                    AddLevelEntry(entries, shortName, LeeroyJenkinsModifier.BonusPower / PowerPerLevel, ref totalLevels);
                }
                return;
            }

            if (id.Equals(NadalComebackModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (context != null && context.LastTrucWinner >= 0 && context.LastTrucWinner != side)
                {
                    clearsPendingPenalties = true;
                    AddLevelEntry(entries, shortName, NadalComebackModifier.BonusPower / PowerPerLevel, ref totalLevels);
                }
                return;
            }

            if (id.Equals(QuetzalcoatlRenewalModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (currentTrickIndex >= 2 || (context != null && context.IsSideLosing(side)))
                {
                    AddLevelEntry(entries, shortName, QuetzalcoatlRenewalModifier.BonusPower / PowerPerLevel, ref totalLevels);
                    if (hand.CanCallEnvit)
                    {
                        entries.Add($"+{QuetzalcoatlRenewalModifier.BonusEnvit} Envit");
                    }
                }
                return;
            }

            if (id.Equals(UsainBoltStartModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (currentTrickIndex == 0 && oppCardOnTable == null)
                {
                    AddLevelEntry(entries, shortName, UsainBoltStartModifier.StartBonus / PowerPerLevel, ref totalLevels);
                }
                return;
            }

            if (id.Equals(DobleDominoModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                IReadOnlyList<CardModel> played = context?.GetPlayedCards(side);
                CardModel previous = (played != null && played.Count > 0) ? played[played.Count - 1] : null;
                if (previous != null && previous.BasePower > 0 && previous.BasePower == model.BasePower)
                {
                    AddLevelEntry(entries, shortName, DobleDominoModifier.MatchBonus / PowerPerLevel, ref totalLevels);
                }
                return;
            }

            if (id.Equals(DementorDrainModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (currentTrickIndex == 0)
                {
                    AddLevelEntry(entries, shortName, -DementorDrainModifier.SelfPowerCost / PowerPerLevel, ref totalLevels);
                    entries.Add($"-{DementorDrainModifier.EnvitDrain} Envit rival");
                }
                return;
            }

            if (id.Equals(EdwardElricModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                EquivalentExchangeMode mode = model.Modifier is EdwardElricModifier ed
                    ? ed.Mode
                    : EquivalentExchangeMode.BoostPowerReduceEnvit;

                if (mode == EquivalentExchangeMode.BoostPowerReduceEnvit)
                {
                    AddLevelEntry(entries, shortName, EdwardElricModifier.PowerDelta / PowerPerLevel, ref totalLevels);
                    if (hand.CanCallEnvit) entries.Add($"-{EdwardElricModifier.EnvitDelta} Envit");
                }
                else if (mode == EquivalentExchangeMode.BoostEnvitReducePower)
                {
                    AddLevelEntry(entries, shortName, -EdwardElricModifier.PowerDelta / PowerPerLevel, ref totalLevels);
                    if (hand.CanCallEnvit) entries.Add($"+{EdwardElricModifier.EnvitDelta} Envit");
                }
                return;
            }

            if (id.Equals(HidraGrowthModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (model.Modifier is HidraGrowthModifier hidra && hidra.DefeatStacks > 0)
                {
                    int stacks = Math.Min(HidraGrowthModifier.MaxStacks, hidra.DefeatStacks);
                    float delta = (stacks * HidraGrowthModifier.BonusPerDefeat) / PowerPerLevel;
                    AddLevelEntry(entries, shortName, delta, ref totalLevels);
                }
                return;
            }

            if (id.Equals(MagikarpEvolutionModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (model.Modifier is MagikarpEvolutionModifier magikarp && magikarp.IsGyarados)
                {
                    float delta = (MagikarpEvolutionModifier.GyaradosPower - model.BasePower) / PowerPerLevel;
                    AddLevelEntry(entries, "Gyarados", delta, ref totalLevels);
                }
                return;
            }

            if (id.Equals(PeonAjedrezModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (model.Modifier is PeonAjedrezModifier peon && peon.IsPromoted)
                {
                    if (peon.PromotionChoice == PawnPromotionChoice.BonusPower)
                    {
                        AddLevelEntry(entries, shortName, PeonAjedrezModifier.PromotedBonus / PowerPerLevel, ref totalLevels);
                    }
                    else
                    {
                        grantsOwnShield = true;
                        entries.Add($"{shortName} (escudo)");
                        hasPositiveSpecial = true;
                    }
                }
                return;
            }

            if (id.Equals(ReinaAjedrezModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                ChessQueenMode mode = model.Modifier is ReinaAjedrezModifier reina
                    ? reina.Mode
                    : ChessQueenMode.BoostSelf;

                if (mode == ChessQueenMode.BoostSelf)
                {
                    AddLevelEntry(entries, shortName, ReinaAjedrezModifier.BonusPower / PowerPerLevel, ref totalLevels);
                }
                else if (mode == ChessQueenMode.ShieldPenalty)
                {
                    grantsOwnShield = true;
                    entries.Add($"{shortName} (escudo)");
                    hasPositiveSpecial = true;
                }
                else if (mode == ChessQueenMode.AssistNextCard)
                {
                    entries.Add($"{shortName} (sig. +1)");
                    hasPositiveSpecial = true;
                }
                return;
            }

            if (id.Equals(SevenWondersEra2Modifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                bool hasEra1 = context != null && context.HasCompletedEra1(side);
                int bonus = hasEra1 ? SevenWondersEra2Modifier.ChainedBonus : SevenWondersEra2Modifier.BaseBonus;
                AddLevelEntry(entries, shortName, bonus / PowerPerLevel, ref totalLevels);
                return;
            }

            if (id.Equals(SevenWondersEra3Modifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                bool hasEra2 = context != null && context.HasCompletedEra2(side);
                int bonus = hasEra2 ? SevenWondersEra3Modifier.FullChainBonus : SevenWondersEra3Modifier.BaseBonus;
                AddLevelEntry(entries, shortName, bonus / PowerPerLevel, ref totalLevels);
                if (hasEra2)
                {
                    grantsOwnShield = true;
                    entries.Add("Escudo");
                }
                return;
            }

            if (id.Equals(DadoD20Modifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (model.Modifier is DadoD20Modifier dado)
                {
                    if (dado.UseSafeBonus)
                    {
                        AddLevelEntry(entries, shortName, 1f, ref totalLevels);
                    }
                    else if (dado.LastRoll > 0)
                    {
                        float delta = dado.LastRoll <= 5 ? -1f : (dado.LastRoll <= 15 ? 1f : 3f);
                        AddLevelEntry(entries, $"{shortName} (d20: {dado.LastRoll})", delta, ref totalLevels);
                    }
                }
                return;
            }

            if (id.Equals(GlaucusStealModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (oppCardOnTable != null && context != null)
                {
                    int stolen = context.GetPendingPowerBonus(otherSide);
                    if (stolen > 0)
                    {
                        AddLevelEntry(entries, shortName, stolen / PowerPerLevel, ref totalLevels);
                    }
                }
                return;
            }

            if (id.Equals(DittoTransformModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (oppCardOnTable != null)
                {
                    int targetPower = TrucPowerTable.GetPower(oppCardOnTable);
                    float delta = (targetPower - model.BasePower) / PowerPerLevel;
                    AddLevelEntry(entries, shortName, delta, ref totalLevels);
                }
                return;
            }

            if (id.Equals(LuffyGearFifthModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                IReadOnlyList<CardModel> played = context?.GetPlayedCards(side);
                int bestPower = model.BasePower;
                if (played != null)
                {
                    for (int i = 0; i < played.Count; i++)
                    {
                        CardModel c = played[i];
                        if (c != null && !c.IsSpecial)
                        {
                            int p = TrucPowerTable.GetPower(c);
                            if (p > bestPower) bestPower = p;
                        }
                    }
                }

                if (bestPower > model.BasePower)
                {
                    AddLevelEntry(entries, shortName, (bestPower - model.BasePower) / PowerPerLevel, ref totalLevels);
                }
                return;
            }

            if (id.Equals(MessiComebackModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (context != null && context.IsSideLosing(side))
                {
                    entries.Add($"{shortName} (gana baza)");
                    hasPositiveSpecial = true;
                }
                return;
            }

            if (id.Equals(CarolinaMarinModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (context != null && context.LastTrucWinner == side)
                {
                    grantsOwnShield = true;
                    entries.Add($"{shortName} (escudo)");
                    hasPositiveSpecial = true;
                }
                return;
            }

            if (id.Equals(BlueShellModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (context != null && context.GetScoreDifference(side) >= 3)
                {
                    entries.Add($"{shortName} (-2 tantos rival)");
                    hasPositiveSpecial = true;
                }
                return;
            }

            if (id.Equals(LadronCatanModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (context != null && context.GetPendingPowerBonus(otherSide) > 0)
                {
                    entries.Add($"{shortName} (anula bono rival)");
                    hasPositiveSpecial = true;
                }
                return;
            }

            if (id.Equals(UnoReverseModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                entries.Add($"{shortName} (invierte baza)");
                hasPositiveSpecial = true;
                return;
            }

            if (id.Equals(CamaleonSuitModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (hand.CanCallEnvit && model.Modifier is CamaleonSuitModifier camaleon && camaleon.CopiedSuit.HasValue)
                {
                    entries.Add($"{shortName} ({FormatSuitName(camaleon.CopiedSuit.Value)}, +{CamaleonSuitModifier.SuitMatchEnvitBonus} Envit)");
                    hasPositiveSpecial = true;
                }
                return;
            }

            if (id.Equals(KitsuneDisguiseModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (oppCardOnTable != null && oppCardOnTable.HasSuit)
                {
                    entries.Add($"{shortName} ({FormatSuitName(oppCardOnTable.Suit)})");
                    hasPositiveSpecial = true;
                }
                return;
            }

            if (ExodiaPieceModifier.IsExodiaId(id))
            {
                int count = context != null ? context.GetExodiaPieceCount(side) : 0;
                int stageIndex = ExodiaPieceModifier.ClampStageIndex(count);
                if (count >= ExodiaPieceModifier.TotalStages - 1)
                {
                    entries.Add($"Exodia ({count}/{ExodiaPieceModifier.TotalStages} · ¡Cabeza: victoria al instante!)");
                }
                else
                {
                    entries.Add($"Exodia ({count}/{ExodiaPieceModifier.TotalStages} · {ExodiaPieceModifier.GetStageName(stageIndex)})");
                }
                hasPositiveSpecial = true;
                return;
            }
        }

        private static void EvaluateKingContributionOnCard(
            CardModel king,
            CardModel cardModel,
            int side,
            int otherSide,
            int currentTrickIndex,
            CardModel oppCardOnTable,
            TrucHand hand,
            TrucContext context,
            List<string> entries,
            ref float totalLevels,
            ref int tragaperrasAttributedBonus,
            ref bool kingGrantsShield)
        {
            string kingId = king.Id ?? string.Empty;
            string kingShortName = GetShortName(king, "Rey");

            if (kingId.Equals(MuhammadAliModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (context != null && context.LastTrucWinner >= 0 && context.LastTrucWinner != side)
                {
                    AddLevelEntry(entries, kingShortName, MuhammadAliModifier.CounterPunchBonus / PowerPerLevel, ref totalLevels);
                }
                return;
            }

            if (kingId.Equals(MagnusCarlsenModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (oppCardOnTable != null && oppCardOnTable.BasePower >= 80)
                {
                    AddLevelEntry(entries, kingShortName, MagnusCarlsenModifier.BonusGrandmaster / PowerPerLevel, ref totalLevels);
                }
                return;
            }

            if (kingId.Equals(SirenHeadModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (cardModel != null && cardModel.Family == CardFamily.Criaturas)
                {
                    AddLevelEntry(entries, kingShortName, SirenHeadModifier.BonusPower / PowerPerLevel, ref totalLevels);
                }
                return;
            }

            if (kingId.Equals(TonyHawkComboModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (context != null && cardModel != null && WouldCompleteTonyHawkStreak(context, side, cardModel.Family))
                {
                    AddLevelEntry(entries, kingShortName, TonyHawkComboModifier.ComboBonus / PowerPerLevel, ref totalLevels);
                }
                return;
            }

            if (kingId.Equals(JormungandrCycleModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (currentTrickIndex == 0 && context != null && cardModel != null && cardModel.HasSuit)
                {
                    Suit? remembered = context.GetLastHandLastSuit(side);
                    if (remembered.HasValue && remembered.Value == cardModel.Suit)
                    {
                        AddLevelEntry(entries, kingShortName, JormungandrCycleModifier.CycleBonus / PowerPerLevel, ref totalLevels);
                    }
                }
                return;
            }

            if (kingId.Equals(TragaperrasModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (currentTrickIndex == 0 && context != null)
                {
                    int bonus = ComputeTragaperrasBonus(hand, side);
                    int pending = context.GetPendingPowerBonus(side);
                    if (bonus > 0 && pending >= bonus)
                    {
                        tragaperrasAttributedBonus += bonus;
                        AddLevelEntry(entries, kingShortName, bonus / PowerPerLevel, ref totalLevels);
                    }
                }
                return;
            }

            if (kingId.Equals(DoraemonPocketModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (currentTrickIndex == 0 &&
                    king.Modifier is DoraemonPocketModifier doraemon &&
                    doraemon.AutoTriggerProtectOnFirstTrick &&
                    doraemon.IsAvailableThisDuel &&
                    doraemon.SelectedGadget == DoraemonGadget.ProtectFirstCard)
                {
                    kingGrantsShield = true;
                    entries.Add($"{kingShortName} (escudo)");
                }
                return;
            }

            if (kingId.Equals(ArceusMultitypeModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (hand.CanCallEnvit && cardModel != null && cardModel.CountsForEnvit)
                {
                    entries.Add($"{kingShortName} (mismo palo Envit)");
                }
                return;
            }

            if (kingId.Equals(QuesitoTrivialModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (hand.CanCallEnvit)
                {
                    int envitBonus = ComputeQuesitoBonus(hand, context, side);
                    if (envitBonus > 0)
                    {
                        entries.Add($"{kingShortName} (+{envitBonus} Envit)");
                    }
                }
                return;
            }

            if (kingId.Equals(SeleccionEspanolaModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (cardModel != null && cardModel.Family == CardFamily.Deportes)
                {
                    AddLevelEntry(entries, kingShortName, SeleccionEspanolaModifier.DeportesPowerBonus / PowerPerLevel, ref totalLevels);
                    if (hand.CanCallEnvit && cardModel.CountsForEnvit)
                    {
                        entries.Add($"+{SeleccionEspanolaModifier.DeportesEnvitBonus} Envit");
                    }
                }
                return;
            }

            if (kingId.Equals(RojoMonstruosModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (cardModel != null && cardModel.Family == CardFamily.Criaturas &&
                    oppCardOnTable != null && oppCardOnTable.Family == CardFamily.Criaturas)
                {
                    AddLevelEntry(entries, kingShortName, RojoMonstruosModifier.VsCriaturasBonus / PowerPerLevel, ref totalLevels);
                }
                return;
            }

            if (kingId.Equals(GokuInstinctModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (GokuInstinctModifier.IsActiveFor(side, context))
                {
                    AddLevelEntry(entries, kingShortName, GokuInstinctModifier.BonusPower / PowerPerLevel, ref totalLevels);
                }
                return;
            }

            if (kingId.Equals(NarutoCloneModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (cardModel != null && NarutoCloneModifier.TryGetCopiedBasePower(context?.GetInitialHand(side), cardModel, out int copiedPower))
                {
                    int deltaPower = copiedPower - TrucPowerTable.GetPower(cardModel);
                    if (deltaPower > 0)
                    {
                        AddLevelEntry(entries, kingShortName, deltaPower / PowerPerLevel, ref totalLevels);
                    }
                }
            }
        }

        /// <summary>
        /// Evalúa el efecto actualmente activo de un Rey pasivo (sin textos de condiciones ni "Inactivo (...)").
        /// </summary>
        private static void EvaluateActiveKingSummary(
            CardModel model,
            bool isSpecial,
            int side,
            TrucHand hand,
            TrucContext context,
            out float levelDelta,
            out string bigText,
            out string breakdown,
            out bool isPositive,
            out bool isNegative)
        {
            levelDelta = 0f;
            bigText = "0";
            breakdown = string.Empty;
            isPositive = false;
            isNegative = false;

            if (!isSpecial || model == null)
            {
                return;
            }

            if (context != null && context.IsKingDisabled(side))
            {
                bigText = "OFF";
                breakdown = "Desactivado";
                isNegative = true;
                return;
            }

            string id = model.Id ?? string.Empty;
            string shortName = GetShortName(model, "Rey");
            int otherSide = 1 - side;
            int currentTrickIndex = hand.TrucWinners.Count;
            CardModel oppCardOnTable = (hand.CurrentTrucFirstSide == otherSide) ? hand.CurrentTrucFirstCard : null;

            if (id.Equals(MuhammadAliModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (context != null && context.LastTrucWinner >= 0 && context.LastTrucWinner != side)
                {
                    levelDelta = MuhammadAliModifier.CounterPunchBonus / PowerPerLevel;
                    bigText = FormatSignedLevels(levelDelta);
                    breakdown = $"{shortName} {bigText}";
                    isPositive = true;
                }
                return;
            }

            if (id.Equals(MagnusCarlsenModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (oppCardOnTable != null && oppCardOnTable.BasePower >= 80)
                {
                    levelDelta = MagnusCarlsenModifier.BonusGrandmaster / PowerPerLevel;
                    bigText = FormatSignedLevels(levelDelta);
                    breakdown = $"{shortName} {bigText}";
                    isPositive = true;
                }
                return;
            }

            if (id.Equals(SirenHeadModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                int criaturasCount = 0;
                IReadOnlyList<CardModel> currentHand = hand.GetHand(side);
                for (int i = 0; i < currentHand.Count; i++)
                {
                    if (currentHand[i] != null && currentHand[i].Family == CardFamily.Criaturas)
                        criaturasCount++;
                }

                if (criaturasCount > 0)
                {
                    levelDelta = SirenHeadModifier.BonusPower / PowerPerLevel;
                    bigText = FormatSignedLevels(levelDelta);
                    breakdown = $"{shortName} {bigText} ({criaturasCount} Criatura{(criaturasCount == 1 ? "" : "s")})";
                    isPositive = true;
                }
                return;
            }

            if (id.Equals(TonyHawkComboModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                int streak = context != null ? context.GetDistinctFamilyStreakCount(side) : 0;
                if (streak >= 2)
                {
                    levelDelta = TonyHawkComboModifier.ComboBonus / PowerPerLevel;
                    bigText = FormatSignedLevels(levelDelta);
                    breakdown = $"{shortName} {bigText} (cadena 2/3)";
                    isPositive = true;
                }
                else if (streak > 0)
                {
                    breakdown = $"Cadena {streak}/3";
                }
                return;
            }

            if (id.Equals(TragaperrasModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (currentTrickIndex == 0)
                {
                    int bonus = ComputeTragaperrasBonus(hand, side);
                    if (bonus > 0)
                    {
                        levelDelta = bonus / PowerPerLevel;
                        bigText = FormatSignedLevels(levelDelta);
                        breakdown = $"{shortName} {bigText}";
                        isPositive = true;
                    }
                }
                return;
            }

            if (id.Equals(JormungandrCycleModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                Suit? remembered = context?.GetLastHandLastSuit(side);
                if (remembered.HasValue)
                {
                    if (currentTrickIndex == 0)
                    {
                        levelDelta = JormungandrCycleModifier.CycleBonus / PowerPerLevel;
                        bigText = FormatSignedLevels(levelDelta);
                        breakdown = $"{shortName} {bigText} ({FormatSuitName(remembered.Value)})";
                        isPositive = true;
                    }
                    else
                    {
                        breakdown = $"Palo: {FormatSuitName(remembered.Value)}";
                    }
                }
                return;
            }

            if (id.Equals(ArceusMultitypeModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (hand.CanCallEnvit)
                {
                    bigText = "ENVIT";
                    breakdown = $"{shortName} (mismo palo)";
                    isPositive = true;
                }
                return;
            }

            if (id.Equals(QuesitoTrivialModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (hand.CanCallEnvit)
                {
                    int envitBonus = ComputeQuesitoBonus(hand, context, side);
                    if (envitBonus > 0)
                    {
                        bigText = $"+{envitBonus}";
                        breakdown = $"{shortName} (+{envitBonus} Envit)";
                        isPositive = true;
                    }
                }
                return;
            }

            if (id.Equals(JengaTowerModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                int blocks = model.Modifier is JengaTowerModifier jenga ? jenga.CurrentBlocks : 0;
                bigText = $"{blocks}/{JengaTowerModifier.MaxBlocks}";
                breakdown = blocks >= JengaTowerModifier.BlocksToCashOut
                    ? $"{shortName} (+2 listo)"
                    : "Bloques apilados";
                isPositive = blocks >= JengaTowerModifier.BlocksToCashOut;
                return;
            }

            if (id.Equals(SonicRingModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                bool available = model.Modifier is not SonicRingModifier sonic || sonic.IsAvailable;
                if (available)
                {
                    bigText = "ACTIVO";
                    breakdown = $"{shortName} (rescate 0-0)";
                    isPositive = true;
                }
                return;
            }

            if (id.Equals(SubaruNatsukiModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                bool available = model.Modifier is not SubaruNatsukiModifier subaru || subaru.IsAvailable;
                if (available)
                {
                    bigText = "ACTIVO";
                    breakdown = $"{shortName} (rescate 14-14)";
                    isPositive = true;
                }
                return;
            }

            if (id.Equals(DoraemonPocketModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                DoraemonPocketModifier doraemon = model.Modifier as DoraemonPocketModifier;
                bool available = doraemon == null || doraemon.IsAvailableThisDuel;
                if (available)
                {
                    if (doraemon != null && !doraemon.AutoTriggerProtectOnFirstTrick)
                    {
                        bigText = "LISTO";
                        breakdown = $"{shortName} (clic para elegir)";
                        isPositive = true;
                    }
                    else if (currentTrickIndex == 0)
                    {
                        bigText = "ESCUDO";
                        breakdown = $"{shortName} (1ª carta)";
                        isPositive = true;
                    }
                }
                return;
            }

            if (id.Equals(SeleccionEspanolaModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                int deportesCount = 0;
                IReadOnlyList<CardModel> currentHand = hand.GetHand(side);
                for (int i = 0; i < currentHand.Count; i++)
                {
                    if (currentHand[i] != null && currentHand[i].Family == CardFamily.Deportes)
                        deportesCount++;
                }

                if (deportesCount > 0)
                {
                    levelDelta = SeleccionEspanolaModifier.DeportesPowerBonus / PowerPerLevel;
                    bigText = FormatSignedLevels(levelDelta);
                    breakdown = $"{shortName} {bigText} ({deportesCount} Deporte{(deportesCount == 1 ? "" : "s")})";
                    isPositive = true;
                }
                return;
            }

            if (id.Equals(RojoMonstruosModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (oppCardOnTable != null && oppCardOnTable.Family == CardFamily.Criaturas)
                {
                    levelDelta = RojoMonstruosModifier.VsCriaturasBonus / PowerPerLevel;
                    bigText = FormatSignedLevels(levelDelta);
                    breakdown = $"{shortName} {bigText}";
                    isPositive = true;
                }
                return;
            }

            if (id.Equals(GokuInstinctModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (GokuInstinctModifier.IsActiveFor(side, context))
                {
                    levelDelta = GokuInstinctModifier.BonusPower / PowerPerLevel;
                    bigText = FormatSignedLevels(levelDelta);
                    breakdown = $"{shortName} {bigText}";
                    isPositive = true;
                }
                return;
            }

            if (id.Equals(NarutoCloneModifier.CardId, StringComparison.OrdinalIgnoreCase))
            {
                if (NarutoCloneModifier.TryResolveClonePair(context?.GetInitialHand(side), out CardModel minCard, out _, out int minPower, out int maxPower))
                {
                    levelDelta = (maxPower - minPower) / PowerPerLevel;
                    bigText = FormatSignedLevels(levelDelta);
                    breakdown = $"{shortName} {bigText} ({GetShortName(minCard, "Carta")})";
                    isPositive = true;
                }
                return;
            }
        }

        private static void AddLevelEntry(List<string> entries, string sourceName, float delta, ref float totalLevels)
        {
            if (Math.Abs(delta) < 0.005f) return;
            totalLevels += delta;
            entries.Add($"{sourceName} {FormatSignedLevels(delta)}");
        }

        private static CardModel FindLiveModel(
            CardModel fallbackModel,
            bool isKing,
            TrucHand hand,
            int side,
            IReadOnlyList<CardModel> activeKings)
        {
            if (fallbackModel == null) return null;

            if (isKing && activeKings != null)
            {
                for (int i = 0; i < activeKings.Count; i++)
                {
                    if (activeKings[i] != null &&
                        string.Equals(activeKings[i].Id, fallbackModel.Id, StringComparison.OrdinalIgnoreCase))
                    {
                        return activeKings[i];
                    }
                }
            }

            if (!isKing && hand != null)
            {
                IReadOnlyList<CardModel> cards = hand.GetHand(side);
                if (cards != null)
                {
                    for (int i = 0; i < cards.Count; i++)
                    {
                        if (cards[i] != null &&
                            string.Equals(cards[i].Id, fallbackModel.Id, StringComparison.OrdinalIgnoreCase))
                        {
                            return cards[i];
                        }
                    }
                }
            }

            return null;
        }

        private static IReadOnlyList<CardModel> ResolveActiveKingsFromMatch(
            PartidaCartasManager match,
            TrucContext context,
            int side)
        {
            IReadOnlyList<CardModel> fromContext = context?.GetActiveKings(side);
            if (fromContext != null && fromContext.Count > 0)
            {
                return fromContext;
            }

            var list = new List<CardModel>(2);
            if (match == null) return list;

            if (side == ScoreBoard.Player)
            {
                if (match.ReyEspadasData != null && PartidaCartasManager.TryConvertirCardDataAModelo(match.ReyEspadasData, out CardModel k1))
                    list.Add(k1);
                if (match.ReyOrosData != null && PartidaCartasManager.TryConvertirCardDataAModelo(match.ReyOrosData, out CardModel k2))
                    list.Add(k2);
            }
            else if (match.ReyesRivalData != null)
            {
                for (int i = 0; i < match.ReyesRivalData.Count; i++)
                {
                    if (match.ReyesRivalData[i] != null &&
                        PartidaCartasManager.TryConvertirCardDataAModelo(match.ReyesRivalData[i], out CardModel rk))
                    {
                        list.Add(rk);
                    }
                }
            }

            return list;
        }

        /// <summary>
        /// Mapea el número y palo base de una carta (sin efectos extra) a su posición 0..8 en la escalera del Truc:
        /// 0: 4 | 1: 5 | 2: 6 | 3: 7 (Copas/Bastos) | 4: 3 | 5: 7 (Oros) | 6: 7 (Espadas) | 7: 1 (Bastos) | 8: 1 (Espadas).
        /// </summary>
        private static int ResolveBaseRankSlot(CardModel model, bool hasModel)
        {
            if (!hasModel || model == null) return -1;

            if (model.IsSpecial)
            {
                if (model.BasePower <= 0) return -1;
                if (model.BasePower >= TrucPowerTable.AceEspadasPower) return 8;
                if (model.BasePower >= TrucPowerTable.AceBastosPower) return 7;
                if (model.BasePower >= TrucPowerTable.SevenEspadasPower) return 6;
                if (model.BasePower >= TrucPowerTable.SevenOrosPower) return 5;
                if (model.BasePower >= TrucPowerTable.ThreePower) return 4;
                if (model.BasePower >= TrucPowerTable.SevenWeakPower) return 3;
                if (model.BasePower >= TrucPowerTable.SixPower) return 2;
                if (model.BasePower >= TrucPowerTable.FivePower) return 1;
                if (model.BasePower >= TrucPowerTable.FourPower) return 0;
                return -1;
            }

            if (model.Number <= 0) return -1;

            return model.Number switch
            {
                4 => 0,
                5 => 1,
                6 => 2,
                3 => 4,
                7 => model.HasSuit
                    ? (model.Suit == Suit.Espadas ? 6 : (model.Suit == Suit.Oros ? 5 : 3))
                    : 3,
                1 => model.HasSuit
                    ? (model.Suit == Suit.Espadas ? 8 : 7)
                    : 7,
                _ => -1
            };
        }

        private static string ResolveTitle(CardData data, CardModel model, bool hasModel, bool isKing, bool isSpecial)
        {
            if (isSpecial)
            {
                if (!string.IsNullOrWhiteSpace(data.cardName)) return data.cardName.Trim();
                if (hasModel && !string.IsNullOrWhiteSpace(model.Name)) return model.Name;
            }

            if (isKing && !isSpecial)
            {
                if (TryParseClassicSuit(data, out Suit kingSuit))
                    return $"Rey de {FormatSuitName(kingSuit)}";
            }

            if (hasModel && !isSpecial)
            {
                string numberLabel = model.Number == 1 ? "As" : model.Number.ToString();
                return $"{numberLabel} de {FormatSuitName(model.Suit)}";
            }

            string raw = !string.IsNullOrWhiteSpace(data.cardName) ? data.cardName : data.name;
            return string.IsNullOrWhiteSpace(raw) ? "Carta" : raw.Replace('_', ' ').Trim();
        }

        private static string ResolveDescription(CardData data, CardModel model, bool hasModel, bool isKing, bool isSpecial)
        {
            if (isSpecial)
            {
                if (hasModel && model.Modifier != null && !string.IsNullOrWhiteSpace(model.Modifier.Description))
                    return model.Modifier.Description;

                if (!string.IsNullOrWhiteSpace(data.description))
                    return TextFormatter.Format(data.description.Trim());

                return "Carta especial sin descripción.";
            }

            if (isKing)
            {
                return "Rey clásico de la baraja española.\nSin efecto pasivo adicional.";
            }

            if (hasModel)
            {
                return $"Carta clásica de la baraja española.\nValor para el Envit: {model.EnvitValue}.";
            }

            return !string.IsNullOrWhiteSpace(data.description) ? data.description.Trim() : string.Empty;
        }

        private static void ResolveSuitVisual(
            CardData data,
            CardModel model,
            bool hasModel,
            bool isSpecial,
            CardTooltipAssets assets,
            out Sprite sprite,
            out string label)
        {
            if (isSpecial && hasModel)
            {
                sprite = assets != null ? assets.GetSpecialFamilySprite(model.Family) : null;
                label = FormatFamilyName(model.Family);
                return;
            }

            Suit suit = Suit.Espadas;
            bool foundSuit = false;
            if (hasModel && model.HasSuit)
            {
                suit = model.Suit;
                foundSuit = true;
            }
            else if (TryParseClassicSuit(data, out Suit parsed))
            {
                suit = parsed;
                foundSuit = true;
            }

            sprite = assets != null ? assets.GetSuitSprite(suit) : null;
            label = foundSuit ? FormatSuitName(suit) : string.Empty;
        }

        private static bool WouldCompleteTonyHawkStreak(TrucContext context, int side, CardFamily nextFamily)
        {
            if (context == null || context.GetDistinctFamilyStreakCount(side) < 2) return false;
            IReadOnlyList<CardModel> played = context.GetPlayedCards(side);
            if (played == null || played.Count < 2) return true;

            CardModel last1 = played[played.Count - 1];
            CardModel last2 = played[played.Count - 2];
            if (last1 != null && last1.Family == nextFamily) return false;
            if (last2 != null && last2.Family == nextFamily) return false;
            return true;
        }

        private static int ComputeTragaperrasBonus(TrucHand hand, int side)
        {
            if (hand == null) return 0;
            IReadOnlyList<CardModel> cards = hand.GetHand(side);
            if (cards == null || cards.Count < 2) return 0;

            var counts = new Dictionary<int, int>();
            int maxMatches = 0;
            for (int i = 0; i < cards.Count; i++)
            {
                CardModel c = cards[i];
                if (c == null || c.BasePower <= 0) continue;
                counts.TryGetValue(c.BasePower, out int count);
                count++;
                counts[c.BasePower] = count;
                if (count > maxMatches) maxMatches = count;
            }

            if (maxMatches >= 3) return TragaperrasModifier.JackpotBonus;
            if (maxMatches == 2) return TragaperrasModifier.PairBonus;
            return 0;
        }

        private static int ComputeQuesitoBonus(TrucHand hand, TrucContext context, int side)
        {
            var families = new HashSet<CardFamily>();
            IReadOnlyList<CardModel> played = context?.GetPlayedCards(side);
            if (played != null && played.Count > 0)
            {
                for (int i = 0; i < played.Count; i++)
                    if (played[i] != null) families.Add(played[i].Family);
            }
            else if (hand != null)
            {
                IReadOnlyList<CardModel> cards = hand.GetHand(side);
                if (cards != null)
                {
                    for (int i = 0; i < cards.Count; i++)
                        if (cards[i] != null) families.Add(cards[i].Family);
                }
            }

            return families.Count * QuesitoTrivialModifier.BonusPerFamily;
        }

        private static string GetShortName(CardModel model, string fallback)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.Name)) return fallback;
            string raw = model.Name.Trim();
            int dotIndex = raw.IndexOf('·');
            if (dotIndex > 0)
            {
                return raw.Substring(0, dotIndex).Trim();
            }
            return raw;
        }

        private static int DetermineCardSide(Transform cardTransform)
        {
            if (cardTransform != null && cardTransform.name.StartsWith("Carta_Rival_", StringComparison.OrdinalIgnoreCase))
            {
                return ScoreBoard.Opponent;
            }
            return ScoreBoard.Player;
        }

        private static bool IsCardInDropZone(PartidaCartasManager match, Transform cardTransform)
        {
            if (match == null || match.ZonaJuegoCentral == null || cardTransform == null) return false;
            return cardTransform.IsChildOf(match.ZonaJuegoCentral.transform);
        }

        private static bool TryParseClassicSuit(CardData data, out Suit suit)
        {
            suit = Suit.Espadas;
            if (data == null) return false;

            string combined = $"{data.cardName} {data.name} {data.description}";
            if (combined.IndexOf("Espadas", StringComparison.OrdinalIgnoreCase) >= 0 ||
                combined.IndexOf("Esapadas", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                suit = Suit.Espadas;
                return true;
            }
            if (combined.IndexOf("Oros", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                suit = Suit.Oros;
                return true;
            }
            if (combined.IndexOf("Copas", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                suit = Suit.Copas;
                return true;
            }
            if (combined.IndexOf("Bastos", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                suit = Suit.Bastos;
                return true;
            }

            return false;
        }

        private static string FormatSuitName(Suit suit) => suit.DisplayName();

        private static string FormatFamilyName(CardFamily family)
        {
            return family switch
            {
                CardFamily.Deportes => "Deportes",
                CardFamily.JuegosMesa => "Juegos Mesa",
                CardFamily.Anime => "Anime",
                CardFamily.Criaturas => "Criaturas",
                CardFamily.Videojuegos => "Videojuegos",
                CardFamily.JuegosAzar => "Azar",
                _ => "Clásica"
            };
        }
    }
}
