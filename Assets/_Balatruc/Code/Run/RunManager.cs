using System;
using System.Collections.Generic;
using Balatruc.Core.Economy;
using Balatruc.Core.Map;
using Balatruc.Data;
using UnityEngine;

namespace Balatruc.Run
{
    /// <summary>
    /// Mantiene la run viva entre escenas. Vive en la escena Boot.
    /// Genera cada piso (MapGenerator) y lo guarda en RunState, que es lo que lee MapBuilder al cargar la escena Map.
    /// También cierra los duelos de la expedición (ReportDuel): recompensa en garbanzos, carga del activo y sucesos
    /// para los objetos; y guarda las ventajas pendientes de cada duelo (duelBoons).
    /// </summary>
    public sealed class RunManager : MonoBehaviour
    {
        public static RunManager Instance { get; private set; }

        [SerializeField] private MapGenerationConfig mapConfig;
        [Tooltip("Pisos de la expedición. El último termina en jefe.")]
        [SerializeField, Min(1)] private int floorsPerRun = 2;

        [Tooltip("Garbanzos que gana la bolsa de expedición con cada duelo, según el rival (GDD 9.5: 15 o más).")]
        [SerializeField] private DuelRewardTable duelRewards = DuelRewardTable.Default;

        public RunState State { get; private set; }

        /// <summary>
        /// Guardar la run en disco (autoguardado y «Guardar y salir»). MapDebugTool lo apaga en el sandbox
        /// para que una run de pruebas no pise la partida guardada.
        /// </summary>
        public bool SavingEnabled { get; set; } = true;

        public static bool HasSavedRun => SaveSystem.HasSave;

        /// <summary>La run en curso es la del tutorial (no se guarda).</summary>
        public bool IsTutorial => State != null && State.tutorial;

        /// <summary>Modo de recorrido de la run en curso (sala a sala si no hay run).</summary>
        public MapLayoutMode MapLayout => State?.mapLayout ?? MapLayoutMode.RoomToRoom;
        public SeedService Seeds { get; private set; }

        /// <summary>Objetos de la run en curso (objeto activo, conseguidos y bolsa).</summary>
        public RunInventory Items => items ??= new RunInventory(this);
        private RunInventory items;

        /// <summary>Se dispara cada vez que se genera un piso nuevo.</summary>
        public event Action<FloorMap> FloorGenerated;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[RunManager] Ya hay uno en la escena; se destruye este.", this);
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Empieza una run. Sin semilla, se crea una nueva.</summary>
        public void StartNewRun(int? seed = null)
        {
            int runSeed = seed ?? SeedService.NewRunSeed();
            Seeds = new SeedService(runSeed);
            // Siempre con pasillos: los duelos van en ellos. El modo sala a sala (GameplaySettings.MapLayout) ya no se
            // usa y está pendiente de borrar.
            State = new RunState { seed = runSeed, floorCount = floorsPerRun, mapLayout = MapLayoutMode.RoomCorridorRoom };
            GenerateFloor(0);
        }

        /// <summary>
        /// Empieza la run del tutorial con un piso hecho a mano (TutorialLayout.Build). Un solo piso, sin semilla
        /// ni guardado, con pasillos y su duelo fijo (TutorialLayout.Corridors).
        /// Si Map o Tutorial ya están cargadas (repetir con P en pruebas), MapBuilder lo reconstruye con un fundido.
        /// </summary>
        public void StartTutorial(FloorMap floor)
        {
            if (floor == null) { Debug.LogError("[RunManager] El tutorial necesita un piso.", this); return; }
            Seeds = new SeedService(0);
            State = new RunState
            {
                seed = 0,
                tutorial = true,
                floorCount = 1,
                floorIndex = 0,
                mapLayout = MapLayoutMode.RoomCorridorRoom,
                currentFloor = floor,
                currentRoomId = floor.entranceId
            };
            State.currentCorridors = TutorialLayout.Corridors(floor);
            Debug.Log("[RunManager] Tutorial.", this);
            FloorGenerated?.Invoke(floor);
        }

        /// <summary>Continuar una partida guardada: el mapa ya está en el estado, no se regenera.</summary>
        public void Restore(RunState saved)
        {
            State = saved;
            Seeds = new SeedService(saved.seed);
        }

        /// <summary>Carga la partida guardada. false si no hay o está dañada.</summary>
        public bool TryContinue()
        {
            if (!SaveSystem.TryLoad(out var saved)) return false;
            Restore(saved);
            Debug.Log($"[RunManager] Partida reanudada: semilla {saved.seed}, piso {saved.floorIndex + 1}/{saved.floorCount}, sala {saved.currentRoomId}.", this);
            return true;
        }

        /// <summary>Guarda la run en disco (si hay una y el guardado está activo). false si falla la escritura.</summary>
        public bool Save()
        {
            if (!SavingEnabled || State == null || State.tutorial) return true; // el tutorial no se guarda
            return SaveSystem.Save(State);
        }

        /// <summary>
        /// «Crear otro mapa» (menú de pausa): semilla nueva y se regenera el piso actual (no vuelve al piso 1).
        /// Los pisos siguientes también saldrán de la semilla nueva. Se pierde el progreso del piso.
        /// </summary>
        public void Reroll()
        {
            if (State == null || State.tutorial) return; // el piso del tutorial es fijo
            int seed = SeedService.NewRunSeed();
            Seeds = new SeedService(seed);
            State.seed = seed;
            Debug.Log($"[RunManager] Otro mapa: semilla {seed}, piso {State.floorIndex + 1}.", this);
            GenerateFloor(State.floorIndex); // MapBuilder lo reconstruye con fundido; se autoguarda
        }

        /// <summary>Termina la run sin conservarla (abandonar). Borra la partida guardada.</summary>
        public void Abandon()
        {
            bool tutorial = IsTutorial;
            State = null;
            if (SavingEnabled && !tutorial) SaveSystem.Delete(); // salir del tutorial no borra la expedición guardada
        }

        /// <summary>Pasa al siguiente piso. false si ya era el último.</summary>
        public bool GoToNextFloor()
        {
            if (State == null || State.floorIndex + 1 >= State.floorCount) return false;
            Items.Raise(new RunEvent(RunEventKind.FloorLeft, floorIndex: State.floorIndex)); // antes del piso nuevo
            State.duelBoons.Clear(); // las ventajas son de duelos de este piso
            GenerateFloor(State.floorIndex + 1);
            return true;
        }

        // ------------------------------------------------------------------ Duelos

        /// <summary>Garbanzos que da ganar un duelo de ese tipo.</summary>
        public int DuelReward(DuelKind kind) => duelRewards.For(kind);

        /// <summary>
        /// Cierra un duelo de la expedición (RunDuel lo llama al acabar; las teclas de prueba, al simularlo).
        /// Victoria: garbanzos a la bolsa (GDD 9.5), carga del activo (1 parte o 2 contra guardián o jefe) y
        /// RunEventKind.DuelWon. Derrota: RunEventKind.DuelLost. Después se guarda.
        /// </summary>
        public void ReportDuel(DuelKind kind, bool won)
        {
            if (State == null) return;
            if (won)
            {
                int reward = DuelReward(kind);
                Debug.Log($"[RunManager] Duelo ganado ({kind}): +{reward} garbanzos.", this);
                if (reward > 0) Items.AddChickpeas(reward);
                Items.AddVictoryCharge(kind.IsGuardianOrBoss());
                Items.Raise(new RunEvent(RunEventKind.DuelWon, kind, State.floorIndex));
            }
            else
            {
                Items.Raise(new RunEvent(RunEventKind.DuelLost, kind, State.floorIndex));
            }
            Save();
        }

        /// <summary>Un duelo pasado sin jugar (el rival ha huido): sin recompensa ni carga. Se guarda.</summary>
        public void ReportDuelSkipped(DuelKind kind, string encounterKey)
        {
            if (State == null) return;
            ClearDuelBoon(encounterKey);
            Items.Raise(new RunEvent(RunEventKind.DuelSkipped, kind, State.floorIndex));
            Save();
        }

        /// <summary>Suma tantos de salida a la ventaja guardada de un duelo del piso. Se guarda.</summary>
        public void AddDuelBoon(string encounterKey, int playerStartScore, int rivalStartScore)
        {
            if (State == null || string.IsNullOrEmpty(encounterKey)) return;
            var boon = FindDuelBoon(encounterKey);
            if (boon == null)
            {
                boon = new DuelBoon { encounterKey = encounterKey };
                State.duelBoons.Add(boon);
            }
            boon.playerStartScore = Mathf.Max(0, boon.playerStartScore + playerStartScore);
            boon.rivalStartScore = Mathf.Max(0, boon.rivalStartScore + rivalStartScore);
            Debug.Log($"[RunManager] Ventaja para {encounterKey}: empieza {boon.playerStartScore}–{boon.rivalStartScore}.", this);
            Save();
        }

        /// <summary>La ventaja guardada de un duelo, o null. No la gasta (ver ClearDuelBoon).</summary>
        public DuelBoon FindDuelBoon(string encounterKey)
        {
            if (State == null || string.IsNullOrEmpty(encounterKey)) return null;
            return State.duelBoons.Find(b => b.encounterKey == encounterKey);
        }

        /// <summary>Gasta la ventaja de un duelo (al jugarlo o pasarlo).</summary>
        public void ClearDuelBoon(string encounterKey)
        {
            if (State == null || string.IsNullOrEmpty(encounterKey)) return;
            State.duelBoons.RemoveAll(b => b.encounterKey == encounterKey);
        }

        /// <summary>
        /// Pinta una carta de la baraja con otro palo para el envit hasta el final de la expedición (Rotulador
        /// permanente). Volver a pintarla le cambia el palo; pintarla de su palo real la deja como estaba. Se guarda.
        /// </summary>
        public void PaintCard(string cardKey, Balatruc.Core.Cards.Suit suit, Balatruc.Core.Cards.Suit realSuit)
        {
            if (State == null || string.IsNullOrEmpty(cardKey)) return;
            Balatruc.Core.Cards.CardPaints.Paint(State.cardPaints, cardKey, suit, realSuit);
            Debug.Log($"[Objetos] Carta {cardKey} pintada de {suit} para el envit.", this);
            Save();
        }

        /// <summary>Lo usan MapDebugTool (sandbox sin Boot) y las herramientas de editor.</summary>
        public void SetUp(MapGenerationConfig config, int floors)
        {
            mapConfig = config;
            floorsPerRun = Mathf.Max(1, floors);
        }

        private void GenerateFloor(int index)
        {
            if (mapConfig == null) { Debug.LogError("[RunManager] Falta MapGenerationConfig.", this); return; }

            var generator = new MapGenerator(mapConfig.Settings);
            var floor = generator.Generate(Seeds.Create(RngSystem.Map, index), index, isFinalFloor: index == State.floorCount - 1);
            if (floor.usedFallback) Debug.LogWarning($"[RunManager] Semilla {State.seed}, piso {index}: se usó el mapa seguro.", this);

            State.floorIndex = index;
            State.currentFloor = floor;
            State.currentRoomId = floor.entranceId;
            // Pasillos con sus duelos: salen del propio piso (CorridorPlanner), así que no cambian las salas.
            // Se guardan con la run para conservar su estado (duelos ganados).
            State.currentCorridors = CorridorPlanner.Plan(floor, mapConfig.Settings);
            FloorGenerated?.Invoke(floor);
            Save(); // autoguardado: piso nuevo (incluye el primero, que sustituye a la partida anterior)
        }
    }
}
