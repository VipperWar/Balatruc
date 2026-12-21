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
                [QuesitoTrivialModifier.CardId] = CreateQuesito,

                // Lote 4 (Completar catálogo completo de brainstorming: 35 cartas restantes)
                [JormungandrCycleModifier.CardId] = CreateJormungandr,
                [GlaucusStealModifier.CardId] = CreateGlaucus,
                [MimicAdaptModifier.CardId] = CreateMimic,
                [DementorDrainModifier.CardId] = CreateDementor,
                [FenixRebirthModifier.CardId] = CreateFenix,
                [HidraGrowthModifier.CardId] = CreateHidra,
                [BasiliscoGazeModifier.CardId] = CreateBasilisco,
                [CamaleonSuitModifier.CardId] = CreateCamaleon,
                [CarolinaMarinModifier.CardId] = CreateCarolinaMarin,
                [TonyHawkComboModifier.CardId] = CreateTonyHawk,
                [FakerReadModifier.CardId] = CreateFaker,
                [UsainBoltStartModifier.CardId] = CreateUsainBolt,
                [NicolBolasModifier.CardId] = CreateNicolBolas,
                [DoraemonPocketModifier.CardId] = CreateDoraemon,
                [MusashiDuelModifier.CardId] = CreateMusashi,
                [DioTheWorldModifier.CardId] = CreateDio,
                [MagikarpEvolutionModifier.CardId] = CreateMagikarp,
                [EdwardElricModifier.CardId] = CreateEdwardElric,
                [RudeusPremonitionModifier.CardId] = CreateRudeus,
                [ExodiaPieceModifier.CardId] = CreateExodia,
                [ReinaAjedrezModifier.CardId] = CreateReinaAjedrez,
                [SevenWondersEra1Modifier.CardId] = CreateSevenWondersEra1,
                [SevenWondersEra2Modifier.CardId] = CreateSevenWondersEra2,
                [SevenWondersEra3Modifier.CardId] = CreateSevenWondersEra3,
                [GatoExplosivoModifier.CardId] = CreateGatoExplosivo,
                [TragaperrasModifier.CardId] = CreateTragaperras,
                [JengaTowerModifier.CardId] = CreateJenga,
                [PeonAjedrezModifier.CardId] = CreatePeonAjedrez,
                [DobleDominoModifier.CardId] = CreateDobleDomino,
                [DadoD20Modifier.CardId] = CreateDadoD20,
                [RelojArenaModifier.CardId] = CreateRelojArena,

                // Lote 5 (Nuevas cartas temáticas y Reyes)
                [SeleccionEspanolaModifier.CardId] = CreateSeleccionEspanola,
                [XaviIniestaModifier.CardId] = CreateXaviIniesta,
                [PikachuShockModifier.CardId] = CreatePikachu,
                [RojoMonstruosModifier.CardId] = CreateRojo,
                [BalatroComboModifier.CardId] = CreateBalatro,
                [IkeAetherModifier.CardId] = CreateIke,
                [GokuInstinctModifier.CardId] = CreateGoku,
                [NarutoCloneModifier.CardId] = CreateNaruto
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
                suit: Suit.Deportes,
                number: 4,
                basePower: 50,
                countsForEnvit: true,
                envitValue: 4,
                modifier: new MessiComebackModifier());

        public static CardModel CreateCreeper() =>
            new CardModel(
                CreeperExplosionModifier.CardId,
                "Creeper · Sssss... ¡BOOM!",
                CardFamily.Criaturas,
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
                CardFamily.Criaturas,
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
                CardFamily.Anime,
                CardRarity.Especial,
                suit: Suit.Anime,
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
                suit: Suit.Deportes,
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
                suit: Suit.Deportes,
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
                suit: Suit.Criaturas,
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
                suit: Suit.JuegosMesa,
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
                suit: Suit.JuegosMesa,
                number: 4,
                basePower: 0,
                countsForEnvit: true,
                envitValue: 4,
                modifier: new UnoPlusFourModifier());

        public static CardModel CreateBlackLotus() =>
            new CardModel(
                BlackLotusModifier.CardId,
                "Loto Negro · Poder prestado",
                CardFamily.Anime,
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
                CardFamily.Anime,
                CardRarity.Comun,
                suit: Suit.Anime,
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
                suit: Suit.Deportes,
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
                suit: Suit.Deportes,
                number: 1,
                basePower: TrucPowerTable.AceEspadasPower + TrucPowerTable.PowerPerLevel,
                countsForEnvit: true,
                envitValue: 1,
                modifier: new NadalComebackModifier());

        public static CardModel CreateBiles() =>
            new CardModel(
                BilesRoutineModifier.CardId,
                "Simone Biles · Rutina perfecta",
                CardFamily.Deportes,
                CardRarity.Rara,
                suit: Suit.Deportes,
                number: 7,
                basePower: 80,
                countsForEnvit: true,
                envitValue: 7,
                modifier: new BilesRoutineModifier());

        public static CardModel CreateCarlsen() =>
            new CardModel(
                MagnusCarlsenModifier.CardId,
                "Magnus Carlsen · Gran Maestro",
                CardFamily.Deportes,
                CardRarity.Especial,
                suit: Suit.Deportes,
                number: 12,
                basePower: 70,
                countsForEnvit: true,
                envitValue: 0,
                modifier: new MagnusCarlsenModifier());

        public static CardModel CreateViolet() =>
            new CardModel(
                VioletLetterModifier.CardId,
                "Violet Evergarden · La carta de los recuerdos",
                CardFamily.Anime,
                CardRarity.Especial,
                suit: Suit.Anime,
                number: 6,
                basePower: 70,
                countsForEnvit: true,
                envitValue: 6,
                modifier: new VioletLetterModifier());

        public static CardModel CreateSubaru() =>
            new CardModel(
                SubaruNatsukiModifier.CardId,
                "Subaru Natsuki · Retorno por la Muerte",
                CardFamily.Anime,
                CardRarity.Especial,
                suit: Suit.Anime,
                number: 12,
                basePower: 70,
                countsForEnvit: true,
                envitValue: 0,
                modifier: new SubaruNatsukiModifier());

        public static CardModel CreateArceus() =>
            new CardModel(
                ArceusMultitypeModifier.CardId,
                "Arceus · Multitipo Alfa",
                CardFamily.Criaturas,
                CardRarity.Especial,
                suit: Suit.Criaturas,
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
                suit: Suit.Criaturas,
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
                suit: Suit.Criaturas,
                number: 1,
                basePower: TrucPowerTable.AceEspadasPower,
                countsForEnvit: true,
                envitValue: 1,
                modifier: new QuetzalcoatlRenewalModifier());

        public static CardModel CreateSirenHead() =>
            new CardModel(
                SirenHeadModifier.CardId,
                "Siren Head · Frecuencia Terrorífica",
                CardFamily.Criaturas,
                CardRarity.Especial,
                suit: Suit.Criaturas,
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
                suit: Suit.JuegosMesa,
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
                suit: Suit.JuegosMesa,
                number: 12,
                basePower: 70,
                countsForEnvit: true,
                envitValue: 0,
                modifier: new QuesitoTrivialModifier());

        // --- Lote 4: Resto del catálogo completo del brainstorming ---

        public static CardModel CreateJormungandr() =>
            new CardModel(
                JormungandrCycleModifier.CardId,
                "Jörmungandr · El ciclo",
                CardFamily.Criaturas,
                CardRarity.Rara,
                suit: Suit.Criaturas,
                number: 12,
                basePower: 0,
                countsForEnvit: false,
                envitValue: 0,
                modifier: new JormungandrCycleModifier());

        public static CardModel CreateGlaucus() =>
            new CardModel(
                GlaucusStealModifier.CardId,
                "Dragón azul · Glaucus atlanticus",
                CardFamily.Criaturas,
                CardRarity.Rara,
                suit: Suit.Criaturas,
                number: 4,
                basePower: 50,
                countsForEnvit: true,
                envitValue: 4,
                modifier: new GlaucusStealModifier());

        public static CardModel CreateMimic() =>
            new CardModel(
                MimicAdaptModifier.CardId,
                "Mimic · Aprender de la derrota",
                CardFamily.Criaturas,
                CardRarity.Especial,
                suit: Suit.Criaturas,
                number: 5,
                basePower: 60,
                countsForEnvit: true,
                envitValue: 5,
                modifier: new MimicAdaptModifier());

        public static CardModel CreateDementor() =>
            new CardModel(
                DementorDrainModifier.CardId,
                "Dementor · Drenar la esperanza",
                CardFamily.Criaturas,
                CardRarity.Rara,
                suit: Suit.Criaturas,
                number: 6,
                basePower: 70,
                countsForEnvit: true,
                envitValue: 6,
                modifier: new DementorDrainModifier());

        public static CardModel CreateFenix() =>
            new CardModel(
                FenixRebirthModifier.CardId,
                "Fénix · Una oportunidad más",
                CardFamily.Criaturas,
                CardRarity.Especial,
                suit: Suit.Criaturas,
                number: 7,
                basePower: 80,
                countsForEnvit: true,
                envitValue: 7,
                modifier: new FenixRebirthModifier());

        public static CardModel CreateHidra() =>
            new CardModel(
                HidraGrowthModifier.CardId,
                "Hidra · Dos cabezas más",
                CardFamily.Criaturas,
                CardRarity.Rara,
                suit: Suit.Criaturas,
                number: 4,
                basePower: 50,
                countsForEnvit: true,
                envitValue: 4,
                modifier: new HidraGrowthModifier());

        public static CardModel CreateBasilisco() =>
            new CardModel(
                BasiliscoGazeModifier.CardId,
                "Basilisco · Mirada petrificante",
                CardFamily.Criaturas,
                CardRarity.Rara,
                suit: Suit.Criaturas,
                number: 6,
                basePower: 70,
                countsForEnvit: true,
                envitValue: 6,
                modifier: new BasiliscoGazeModifier());

        public static CardModel CreateCamaleon() =>
            new CardModel(
                CamaleonSuitModifier.CardId,
                "Camaleón · El color adecuado",
                CardFamily.Criaturas,
                CardRarity.Comun,
                suit: Suit.Criaturas,
                number: 5,
                basePower: 60,
                countsForEnvit: true,
                envitValue: 5,
                modifier: new CamaleonSuitModifier());

        public static CardModel CreateCarolinaMarin() =>
            new CardModel(
                CarolinaMarinModifier.CardId,
                "Carolina Marín · Mantener la iniciativa",
                CardFamily.Deportes,
                CardRarity.Comun,
                suit: Suit.Deportes,
                number: 5,
                basePower: 60,
                countsForEnvit: true,
                envitValue: 5,
                modifier: new CarolinaMarinModifier());

        public static CardModel CreateTonyHawk() =>
            new CardModel(
                TonyHawkComboModifier.CardId,
                "Tony Hawk · Cadena de trucos",
                CardFamily.Deportes,
                CardRarity.Especial,
                suit: Suit.Deportes,
                number: 12,
                basePower: 0,
                countsForEnvit: false,
                envitValue: 0,
                modifier: new TonyHawkComboModifier());

        public static CardModel CreateFaker() =>
            new CardModel(
                FakerReadModifier.CardId,
                "Faker · Lectura perfecta",
                CardFamily.Deportes,
                CardRarity.Rara,
                suit: Suit.Deportes,
                number: 7,
                basePower: 80,
                countsForEnvit: true,
                envitValue: 7,
                modifier: new FakerReadModifier());

        public static CardModel CreateUsainBolt() =>
            new CardModel(
                UsainBoltStartModifier.CardId,
                "Usain Bolt · Salida explosiva",
                CardFamily.Deportes,
                CardRarity.Comun,
                suit: Suit.Deportes,
                number: 4,
                basePower: 50,
                countsForEnvit: true,
                envitValue: 4,
                modifier: new UsainBoltStartModifier());

        public static CardModel CreateNicolBolas() =>
            new CardModel(
                NicolBolasModifier.CardId,
                "Nicol Bolas · Someter al Rey",
                CardFamily.Anime,
                CardRarity.Especial,
                suit: Suit.Anime,
                number: 3,
                basePower: 90,
                countsForEnvit: true,
                envitValue: 3,
                modifier: new NicolBolasModifier());

        public static CardModel CreateDoraemon() =>
            new CardModel(
                DoraemonPocketModifier.CardId,
                "Doraemon · Bolsillo de herramientas",
                CardFamily.Anime,
                CardRarity.Especial,
                suit: Suit.Anime,
                number: 12,
                basePower: 0,
                countsForEnvit: false,
                envitValue: 0,
                modifier: new DoraemonPocketModifier());

        public static CardModel CreateMusashi() =>
            new CardModel(
                MusashiDuelModifier.CardId,
                "Musashi Miyamoto · Duelo puro",
                CardFamily.Anime,
                CardRarity.Rara,
                suit: Suit.Anime,
                number: 7,
                basePower: 80,
                countsForEnvit: true,
                envitValue: 7,
                modifier: new MusashiDuelModifier());

        public static CardModel CreateDio() =>
            new CardModel(
                DioTheWorldModifier.CardId,
                "Dio Brando · El mundo detenido",
                CardFamily.Anime,
                CardRarity.Especial,
                suit: Suit.Anime,
                number: 6,
                basePower: 70,
                countsForEnvit: true,
                envitValue: 6,
                modifier: new DioTheWorldModifier());

        public static CardModel CreateMagikarp() =>
            new CardModel(
                MagikarpEvolutionModifier.CardId,
                "Magikarp · Potencial escondido",
                CardFamily.Criaturas,
                CardRarity.Especial,
                suit: Suit.Criaturas,
                number: 4,
                basePower: 50,
                countsForEnvit: true,
                envitValue: 4,
                modifier: new MagikarpEvolutionModifier());

        public static CardModel CreateEdwardElric() =>
            new CardModel(
                EdwardElricModifier.CardId,
                "Edward Elric · Intercambio equivalente",
                CardFamily.Anime,
                CardRarity.Rara,
                suit: Suit.Anime,
                number: 5,
                basePower: 60,
                countsForEnvit: true,
                envitValue: 5,
                modifier: new EdwardElricModifier());

        public static CardModel CreateRudeus() =>
            new CardModel(
                RudeusPremonitionModifier.CardId,
                "Rudeus Greyrat · Ojo de Premonición",
                CardFamily.Anime,
                CardRarity.Especial,
                suit: Suit.Anime,
                number: 4,
                basePower: 50,
                countsForEnvit: true,
                envitValue: 4,
                modifier: new RudeusPremonitionModifier());

        public static CardModel CreateExodia() =>
            new CardModel(
                ExodiaPieceModifier.CardId,
                "Exodia El Prohibido",
                CardFamily.Anime,
                CardRarity.Especial,
                suit: null,
                number: 0,
                basePower: 0,
                countsForEnvit: false,
                envitValue: 0,
                modifier: new ExodiaPieceModifier());

        public static CardModel CreateExodiaHead() => CreateExodia();

        public static CardModel CreateReinaAjedrez() =>
            new CardModel(
                ReinaAjedrezModifier.CardId,
                "Reina de ajedrez · Libertad de movimiento",
                CardFamily.JuegosMesa,
                CardRarity.Rara,
                suit: Suit.JuegosMesa,
                number: 7,
                basePower: 80,
                countsForEnvit: true,
                envitValue: 7,
                modifier: new ReinaAjedrezModifier());

        public static CardModel CreateSevenWondersEra1() =>
            new CardModel(
                SevenWondersEra1Modifier.CardId,
                "7 Wonders · Época I",
                CardFamily.JuegosMesa,
                CardRarity.Comun,
                suit: Suit.JuegosMesa,
                number: 4,
                basePower: 50,
                countsForEnvit: true,
                envitValue: 4,
                modifier: new SevenWondersEra1Modifier());

        public static CardModel CreateSevenWondersEra2() =>
            new CardModel(
                SevenWondersEra2Modifier.CardId,
                "7 Wonders · Época II",
                CardFamily.JuegosMesa,
                CardRarity.Rara,
                suit: Suit.JuegosMesa,
                number: 5,
                basePower: 60,
                countsForEnvit: true,
                envitValue: 5,
                modifier: new SevenWondersEra2Modifier());

        public static CardModel CreateSevenWondersEra3() =>
            new CardModel(
                SevenWondersEra3Modifier.CardId,
                "7 Wonders · Época III",
                CardFamily.JuegosMesa,
                CardRarity.Especial,
                suit: Suit.JuegosMesa,
                number: 6,
                basePower: 70,
                countsForEnvit: true,
                envitValue: 6,
                modifier: new SevenWondersEra3Modifier());

        public static CardModel CreateGatoExplosivo() =>
            new CardModel(
                GatoExplosivoModifier.CardId,
                "Gato explosivo · Pásalo",
                CardFamily.JuegosMesa,
                CardRarity.Especial,
                suit: Suit.JuegosMesa,
                number: 3,
                basePower: 90,
                countsForEnvit: true,
                envitValue: 3,
                modifier: new GatoExplosivoModifier());

        public static CardModel CreateTragaperras() =>
            new CardModel(
                TragaperrasModifier.CardId,
                "Máquina tragaperras · Línea premiada",
                CardFamily.JuegosMesa,
                CardRarity.Especial,
                suit: Suit.JuegosMesa,
                number: 12,
                basePower: 0,
                countsForEnvit: false,
                envitValue: 0,
                modifier: new TragaperrasModifier());

        public static CardModel CreateJenga() =>
            new CardModel(
                JengaTowerModifier.CardId,
                "Jenga · Una planta más",
                CardFamily.JuegosMesa,
                CardRarity.Especial,
                suit: Suit.JuegosMesa,
                number: 12,
                basePower: 0,
                countsForEnvit: false,
                envitValue: 0,
                modifier: new JengaTowerModifier());

        public static CardModel CreatePeonAjedrez() =>
            new CardModel(
                PeonAjedrezModifier.CardId,
                "Peón de ajedrez · Coronación",
                CardFamily.JuegosMesa,
                CardRarity.Rara,
                suit: Suit.JuegosMesa,
                number: 4,
                basePower: 50,
                countsForEnvit: true,
                envitValue: 4,
                modifier: new PeonAjedrezModifier());

        public static CardModel CreateDobleDomino() =>
            new CardModel(
                DobleDominoModifier.CardId,
                "Doble de dominó · Encajar",
                CardFamily.JuegosMesa,
                CardRarity.Comun,
                suit: Suit.JuegosMesa,
                number: 6,
                basePower: 70,
                countsForEnvit: true,
                envitValue: 6,
                modifier: new DobleDominoModifier());

        public static CardModel CreateDadoD20() =>
            new CardModel(
                DadoD20Modifier.CardId,
                "Dado de veinte caras · Tirada decisiva",
                CardFamily.JuegosMesa,
                CardRarity.Rara,
                suit: Suit.JuegosMesa,
                number: 5,
                basePower: 60,
                countsForEnvit: true,
                envitValue: 5,
                modifier: new DadoD20Modifier());

        public static CardModel CreateRelojArena() =>
            new CardModel(
                RelojArenaModifier.CardId,
                "Reloj de arena · A su tiempo",
                CardFamily.JuegosMesa,
                CardRarity.Rara,
                suit: Suit.JuegosMesa,
                number: 5,
                basePower: 60,
                countsForEnvit: true,
                envitValue: 5,
                modifier: new RelojArenaModifier());

        // --- Lote 5: Nuevas cartas temáticas y Reyes ---

        public static CardModel CreateSeleccionEspanola() =>
            new CardModel(
                SeleccionEspanolaModifier.CardId,
                "Selección Española · La Roja",
                CardFamily.Deportes,
                CardRarity.Especial,
                suit: Suit.Deportes,
                number: 12,
                basePower: 0,
                countsForEnvit: false,
                envitValue: 0,
                modifier: new SeleccionEspanolaModifier());

        public static CardModel CreateXaviIniesta() =>
            new CardModel(
                XaviIniestaModifier.CardId,
                "Xavi e Iniesta · Tiki-Taka",
                CardFamily.Deportes,
                CardRarity.Rara,
                suit: Suit.Deportes,
                number: 3,
                basePower: TrucPowerTable.ThreePower,
                countsForEnvit: true,
                envitValue: 3,
                modifier: new XaviIniestaModifier());

        public static CardModel CreatePikachu() =>
            new CardModel(
                PikachuShockModifier.CardId,
                "Pikachu · Onda Trueno",
                CardFamily.Criaturas,
                CardRarity.Rara,
                suit: Suit.Criaturas,
                number: 7,
                basePower: TrucPowerTable.SevenOrosPower,
                countsForEnvit: true,
                envitValue: 7,
                modifier: new PikachuShockModifier());

        public static CardModel CreateRojo() =>
            new CardModel(
                RojoMonstruosModifier.CardId,
                "Rojo · Entrenador Maestro",
                CardFamily.Criaturas,
                CardRarity.Especial,
                suit: Suit.Criaturas,
                number: 12,
                basePower: 0,
                countsForEnvit: false,
                envitValue: 0,
                modifier: new RojoMonstruosModifier());

        public static CardModel CreateBalatro() =>
            new CardModel(
                BalatroComboModifier.CardId,
                "Balatro · Multiplicador de Combos",
                CardFamily.JuegosMesa,
                CardRarity.Especial,
                suit: Suit.JuegosMesa,
                number: 12,
                basePower: 0,
                countsForEnvit: false,
                envitValue: 0,
                modifier: new BalatroComboModifier());

        public static CardModel CreateIke() =>
            new CardModel(
                IkeAetherModifier.CardId,
                "Ike · Éter",
                CardFamily.Anime,
                CardRarity.Especial,
                suit: Suit.Anime,
                number: 1,
                basePower: TrucPowerTable.AceBastosPower,
                countsForEnvit: true,
                envitValue: 1,
                modifier: new IkeAetherModifier());

        public static CardModel CreateGoku() =>
            new CardModel(
                GokuInstinctModifier.CardId,
                "Goku · Super Saiyan",
                CardFamily.Anime,
                CardRarity.Especial,
                suit: Suit.Anime,
                number: 12,
                basePower: 0,
                countsForEnvit: false,
                envitValue: 0,
                modifier: new GokuInstinctModifier());

        public static CardModel CreateNaruto() =>
            new CardModel(
                NarutoCloneModifier.CardId,
                "Naruto · Clones de Sombra",
                CardFamily.Anime,
                CardRarity.Especial,
                suit: Suit.Anime,
                number: 12,
                basePower: 0,
                countsForEnvit: false,
                envitValue: 0,
                modifier: new NarutoCloneModifier());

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
