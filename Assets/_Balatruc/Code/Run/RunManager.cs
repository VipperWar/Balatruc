using System;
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
        public SeedService Seeds { get; private set; }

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
            State = new RunState { seed = runSeed, floorCount = floorsPerRun };
            GenerateFloor(0);
        }

        /// <summary>Continuar una partida guardada: el mapa ya está en el estado, no se regenera.</summary>
        public void Restore(RunState saved)
        {
            State = saved;
            Seeds = new SeedService(saved.seed);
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
            FloorGenerated?.Invoke(floor);
        }
    }
}
