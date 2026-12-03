using System;
using System.Collections.Generic;
using Balatruc.Core.Map;
using Balatruc.Data;
using UnityEngine;

namespace Balatruc.Run
{
    /// <summary>
    /// Mantiene la run viva entre escenas. Vive en la escena Boot.
    /// De momento solo gestiona el mapa: genera cada piso (MapGenerator) y lo guarda en RunState,
    /// que es lo que lee MapBuilder al cargar la escena Map.
    /// </summary>
    public sealed class RunManager : MonoBehaviour
    {
        public static RunManager Instance { get; private set; }

        [SerializeField] private MapGenerationConfig mapConfig;
        [Tooltip("Pisos de la expedición. El último termina en jefe.")]
        [SerializeField, Min(1)] private int floorsPerRun = 2;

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
            State = new RunState { seed = runSeed, floorCount = floorsPerRun, mapLayout = GameplaySettings.MapLayout };
            if (State.mapLayout == MapLayoutMode.RoomCorridorRoom)
                Debug.Log("[RunManager] Run en modo salas y pasillos.", this);
            GenerateFloor(0);
        }

        /// <summary>
        /// Empieza la run del tutorial con un piso hecho a mano (TutorialLayout.Build). Un solo piso, sin semilla
        /// ni guardado, y con el modo de mapa de las opciones, así que se juega sala a sala o con pasillos.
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
                mapLayout = GameplaySettings.MapLayout,
                currentFloor = floor,
                currentRoomId = floor.entranceId
            };
            State.currentCorridors = State.mapLayout == MapLayoutMode.RoomCorridorRoom
                ? CorridorPlanner.Plan(floor, roomDuels: true)
                : new List<CorridorNode>();
            Debug.Log($"[RunManager] Tutorial ({State.mapLayout}).", this);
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
            GenerateFloor(State.floorIndex + 1);
            return true;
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
            // Modo pasillos: lectura del piso sin rng (no cambia las salas). Sala a sala: lista vacía.
            // Duelo de sala: todo pasillo que entra en una sala de combate puede lanzar su duelo; se juega una vez.
            State.currentCorridors = State.mapLayout == MapLayoutMode.RoomCorridorRoom
                ? CorridorPlanner.Plan(floor, roomDuels: true)
                : new List<CorridorNode>();
            FloorGenerated?.Invoke(floor);
            Save(); // autoguardado: piso nuevo (incluye el primero, que sustituye a la partida anterior)
        }
    }
}
