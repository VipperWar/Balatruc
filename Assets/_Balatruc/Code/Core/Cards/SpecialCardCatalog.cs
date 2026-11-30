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
                [LuffyGearFifthModifier.CardId] = CreateLuffy,

                // Nuevas incorporaciones temáticas
                [JordanClutchModifier.CardId] = CreateJordan,
                [AlcarazReturnModifier.CardId] = CreateAlcaraz,
                [KitsuneDisguiseModifier.CardId] = CreateKitsune,
                [LadronCatanModifier.CardId] = CreateLadronCatan,
                [UnoPlusFourModifier.CardId] = CreateUnoPlusFour,
                [BlackLotusModifier.CardId] = CreateBlackLotus,
                [LeeroyJenkinsModifier.CardId] = CreateLeeroy,
                [MuhammadAliModifier.CardId] = CreateMuhammadAli,

                // Lote 3
                [AlonsoPitstopModifier.CardId] = CreateAlonso,
                [NadalComebackModifier.CardId] = CreateNadal,
                [BilesRoutineModifier.CardId] = CreateBiles,
                [MagnusCarlsenModifier.CardId] = CreateCarlsen,
                [VioletLetterModifier.CardId] = CreateViolet,
                [SubaruNatsukiModifier.CardId] = CreateSubaru,
                [ArceusMultitypeModifier.CardId] = CreateArceus,
                [DullahanMarkModifier.CardId] = CreateDullahan,
                [QuetzalcoatlRenewalModifier.CardId] = CreateQuetzalcoatl,
                [SirenHeadModifier.CardId] = CreateSirenHead,
                [UnoPlusTwoModifier.CardId] = CreateUnoPlusTwo,
                [QuesitoTrivialModifier.CardId] = CreateQuesito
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

        // --- Nuevas cartas ---

        public static CardModel CreateJordan() =>
            new CardModel(
                JordanClutchModifier.CardId,
                "Michael Jordan · El último tiro",
                CardFamily.Deportes,
                CardRarity.Rara,
                suit: Suit.Bastos,
                number: 7,
                basePower: 80,
                countsForEnvit: true,
                envitValue: 7,
                modifier: new JordanClutchModifier());

        public static CardModel CreateAlcaraz() =>
            new CardModel(
                AlcarazReturnModifier.CardId,
                "Carlos Alcaraz · El resto",
                CardFamily.Deportes,
                CardRarity.Comun,
                suit: Suit.Bastos,
                number: 6,
                basePower: 70,
                countsForEnvit: true,
                envitValue: 6,
                modifier: new AlcarazReturnModifier());

        public static CardModel CreateKitsune() =>
            new CardModel(
                KitsuneDisguiseModifier.CardId,
                "Kitsune · Nueve disfraces",
                CardFamily.Criaturas,
                CardRarity.Comun,
                suit: Suit.Espadas,
                number: 6,
                basePower: 70,
                countsForEnvit: true,
                envitValue: 6,
                modifier: new KitsuneDisguiseModifier());

        public static CardModel CreateLadronCatan() =>
            new CardModel(
                LadronCatanModifier.CardId,
                "Ladrón de Catán · Interferencia",
                CardFamily.JuegosMesa,
                CardRarity.Rara,
                suit: Suit.Copas,
                number: 3,
                basePower: 90,
                countsForEnvit: true,
                envitValue: 3,
                modifier: new LadronCatanModifier());

        public static CardModel CreateUnoPlusFour() =>
            new CardModel(
                UnoPlusFourModifier.CardId,
                "UNO +4 · Comer 4",
                CardFamily.JuegosMesa,
                CardRarity.Especial,
                suit: Suit.Copas,
                number: 4,
                basePower: 0,
                countsForEnvit: true,
                envitValue: 4,
                modifier: new UnoPlusFourModifier());

        public static CardModel CreateBlackLotus() =>
            new CardModel(
                BlackLotusModifier.CardId,
                "Loto Negro · Poder prestado",
                CardFamily.TGCAnime,
                CardRarity.Especial,
                suit: null,
                number: 0,
                basePower: 0,
                countsForEnvit: false,
                envitValue: 0,
                modifier: new BlackLotusModifier());

        public static CardModel CreateLeeroy() =>
            new CardModel(
                LeeroyJenkinsModifier.CardId,
                "Leeroy Jenkins · Entrada sin plan",
                CardFamily.TGCAnime,
                CardRarity.Comun,
                suit: Suit.Oros,
                number: 7,
                basePower: 80,
                countsForEnvit: true,
                envitValue: 7,
                modifier: new LeeroyJenkinsModifier());

        public static CardModel CreateMuhammadAli() =>
            new CardModel(
                MuhammadAliModifier.CardId,
                "Muhammad Ali · Encajar y responder",
                CardFamily.Deportes,
                CardRarity.Especial,
                suit: null,
                number: 0,
                basePower: 0,
                countsForEnvit: false,
                envitValue: 0,
                modifier: new MuhammadAliModifier());

        public static CardModel CreateAlonso() =>
            new CardModel(
                AlonsoPitstopModifier.CardId,
                "Fernando Alonso · Parada en boxes",
                CardFamily.Deportes,
                CardRarity.Rara,
                suit: Suit.Oros,
                number: 5,
                basePower: 60,
                countsForEnvit: true,
                envitValue: 5,
                modifier: new AlonsoPitstopModifier());

        public static CardModel CreateNadal() =>
            new CardModel(
                NadalComebackModifier.CardId,
                "Rafa Nadal · Fuerza en tierra batida",
                CardFamily.Deportes,
                CardRarity.Especial,
                suit: Suit.Bastos,
                number: 1,
                basePower: 110,
                countsForEnvit: true,
                envitValue: 1,
                modifier: new NadalComebackModifier());

        public static CardModel CreateBiles() =>
            new CardModel(
                BilesRoutineModifier.CardId,
                "Simone Biles · Rutina perfecta",
                CardFamily.Deportes,
                CardRarity.Rara,
                suit: Suit.Copas,
                number: 7,
                basePower: 80,
                countsForEnvit: true,
                envitValue: 7,
                modifier: new BilesRoutineModifier());

        public static CardModel CreateCarlsen() =>
            new CardModel(
                MagnusCarlsenModifier.CardId,
                "Magnus Carlsen · Gran Maestro",
                CardFamily.JuegosMesa,
                CardRarity.Especial,
                suit: Suit.Espadas,
                number: 12,
                basePower: 70,
                countsForEnvit: true,
                envitValue: 0,
                modifier: new MagnusCarlsenModifier());

        public static CardModel CreateViolet() =>
            new CardModel(
                VioletLetterModifier.CardId,
                "Violet Evergarden · La carta de los recuerdos",
                CardFamily.TGCAnime,
                CardRarity.Especial,
                suit: Suit.Copas,
                number: 6,
                basePower: 70,
                countsForEnvit: true,
                envitValue: 6,
                modifier: new VioletLetterModifier());

        public static CardModel CreateSubaru() =>
            new CardModel(
                SubaruNatsukiModifier.CardId,
                "Subaru Natsuki · Retorno por la Muerte",
                CardFamily.TGCAnime,
                CardRarity.Especial,
                suit: Suit.Copas,
                number: 12,
                basePower: 70,
                countsForEnvit: true,
                envitValue: 0,
                modifier: new SubaruNatsukiModifier());

        public static CardModel CreateArceus() =>
            new CardModel(
                ArceusMultitypeModifier.CardId,
                "Arceus · Multitipo Alfa",
                CardFamily.TGCAnime,
                CardRarity.Especial,
                suit: Suit.Oros,
                number: 12,
                basePower: 70,
                countsForEnvit: true,
                envitValue: 0,
                modifier: new ArceusMultitypeModifier());

        public static CardModel CreateDullahan() =>
            new CardModel(
                DullahanMarkModifier.CardId,
                "Dullahan · Jinete Sin Cabeza",
                CardFamily.Criaturas,
                CardRarity.Rara,
                suit: Suit.Espadas,
                number: 3,
                basePower: 90,
                countsForEnvit: true,
                envitValue: 3,
                modifier: new DullahanMarkModifier());

        public static CardModel CreateQuetzalcoatl() =>
            new CardModel(
                QuetzalcoatlRenewalModifier.CardId,
                "Quetzalcóatl · Serpiente Emplumada",
                CardFamily.Criaturas,
                CardRarity.Especial,
                suit: Suit.Espadas,
                number: 1,
                basePower: 100,
                countsForEnvit: true,
                envitValue: 1,
                modifier: new QuetzalcoatlRenewalModifier());

        public static CardModel CreateSirenHead() =>
            new CardModel(
                SirenHeadModifier.CardId,
                "Siren Head · Frecuencia Terrorífica",
                CardFamily.Criaturas,
                CardRarity.Especial,
                suit: Suit.Bastos,
                number: 12,
                basePower: 70,
                countsForEnvit: true,
                envitValue: 0,
                modifier: new SirenHeadModifier());

        public static CardModel CreateUnoPlusTwo() =>
            new CardModel(
                UnoPlusTwoModifier.CardId,
                "¡Uno! +2 · Robo Forzado",
                CardFamily.JuegosMesa,
                CardRarity.Comun,
                suit: Suit.Copas,
                number: 5,
                basePower: 60,
                countsForEnvit: true,
                envitValue: 5,
                modifier: new UnoPlusTwoModifier());

        public static CardModel CreateQuesito() =>
            new CardModel(
                QuesitoTrivialModifier.CardId,
                "Quesito Trivial · Sabiduría Enciclopédica",
                CardFamily.JuegosMesa,
                CardRarity.Especial,
                suit: Suit.Oros,
                number: 12,
                basePower: 70,
                countsForEnvit: true,
                envitValue: 0,
                modifier: new QuesitoTrivialModifier());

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
