using System;
using System.Collections.Generic;
using Balatruc.Core.Cards.Special;

namespace Balatruc.Core.Cards
{
    /// <summary>
    /// Catálogo central de cartas especiales y arquetipos propuestos por Enrique (GDD §9.3).
    /// </summary>
    public static class SpecialCardCatalog
    {
        private static readonly Dictionary<string, Func<CardModel>> registry =
            new Dictionary<string, Func<CardModel>>(StringComparer.OrdinalIgnoreCase)
            {
                [CoinFlipModifier.CardId] = CreateCoinFlip,
                [MessiComebackModifier.CardId] = CreateMessi,
                [CreeperExplosionModifier.CardId] = CreateCreeper,
                [UnoReverseModifier.CardId] = CreateUnoReverse,
                [DittoTransformModifier.CardId] = CreateDitto,
                [BlueShellModifier.CardId] = CreateBlueShell,
                [SonicRingModifier.CardId] = CreateSonicRing,
                [LuffyGearFifthModifier.CardId] = CreateLuffy
            };

        public static CardModel CreateCoinFlip() =>
            new CardModel(
                CoinFlipModifier.CardId,
                "El 50/50 · Todo o nada",
                CardFamily.JuegosAzar,
                CardRarity.Especial,
                suit: null,
                number: 0,
                basePower: 0,
                countsForEnvit: false,
                envitValue: 0,
                modifier: new CoinFlipModifier());

        public static CardModel CreateMessi() =>
            new CardModel(
                MessiComebackModifier.CardId,
                "Messi · El minuto 90",
                CardFamily.Deportes,
                CardRarity.Rara,
                suit: Suit.Copas,
                number: 4,
                basePower: 50,
                countsForEnvit: true,
                envitValue: 4,
                modifier: new MessiComebackModifier());

        public static CardModel CreateCreeper() =>
            new CardModel(
                CreeperExplosionModifier.CardId,
                "Creeper · Sssss... ¡BOOM!",
                CardFamily.Videojuegos,
                CardRarity.Rara,
                suit: null,
                number: 0,
                basePower: 0,
                countsForEnvit: false,
                envitValue: 0,
                modifier: new CreeperExplosionModifier());

        public static CardModel CreateUnoReverse() =>
            new CardModel(
                UnoReverseModifier.CardId,
                "UNO Reverse · Cambio de papeles",
                CardFamily.JuegosMesa,
                CardRarity.Rara,
                suit: null,
                number: 0,
                basePower: 0,
                countsForEnvit: false,
                envitValue: 0,
                modifier: new UnoReverseModifier());

        public static CardModel CreateDitto() =>
            new CardModel(
                DittoTransformModifier.CardId,
                "Ditto · Transformación",
                CardFamily.TGCAnime,
                CardRarity.Rara,
                suit: null,
                number: 0,
                basePower: 0,
                countsForEnvit: false,
                envitValue: 0,
                modifier: new DittoTransformModifier());

        public static CardModel CreateBlueShell() =>
            new CardModel(
                BlueShellModifier.CardId,
                "Mario Kart · Caparazón azul",
                CardFamily.Videojuegos,
                CardRarity.Especial,
                suit: null,
                number: 0,
                basePower: 0,
                countsForEnvit: false,
                envitValue: 0,
                modifier: new BlueShellModifier());

        public static CardModel CreateSonicRing() =>
            new CardModel(
                SonicRingModifier.CardId,
                "Sonic · Último anillo",
                CardFamily.Videojuegos,
                CardRarity.Especial,
                suit: null,
                number: 0,
                basePower: 0,
                countsForEnvit: false,
                envitValue: 0,
                modifier: new SonicRingModifier());

        public static CardModel CreateLuffy() =>
            new CardModel(
                LuffyGearFifthModifier.CardId,
                "Luffy · Gear Fifth",
                CardFamily.TGCAnime,
                CardRarity.Especial,
                suit: Suit.Bastos,
                number: 4,
                basePower: 50,
                countsForEnvit: true,
                envitValue: 4,
                modifier: new LuffyGearFifthModifier());

        public static bool TryGet(string id, out CardModel card)
        {
            card = null;
            if (string.IsNullOrWhiteSpace(id)) return false;

            if (registry.TryGetValue(id.Trim(), out var factory))
            {
                card = factory();
                return true;
            }

            return false;
        }

        public static IReadOnlyCollection<string> AllIds => registry.Keys;
    }
}
