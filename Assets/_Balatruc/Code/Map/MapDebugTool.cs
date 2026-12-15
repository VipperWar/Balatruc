using Balatruc.Core.Map;
using Balatruc.Data;
using Balatruc.Run;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Balatruc.Map
{
    /// <summary>
    /// Herramienta de pruebas para Sandbox_Map. Si no hay run (Boot no está cargado), crea su propio RunManager
    /// y empieza una con su semilla: así el sandbox sigue el mismo flujo que el juego (salida → siguiente piso).
    /// Teclas: flechas → cruzar puertas (solo sin jugador) · N → siguiente piso · R → run nueva con otra semilla ·
    /// P → cambiar entre sala a sala y salas y pasillos (GameplaySettings) y empezar la run otra vez.
    /// Dibuja un minimapa con OnGUI; la sala secreta no sale hasta entrar en ella.
    /// Se ejecuta antes que MapBuilder para que la run exista cuando este la busque.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class MapDebugTool : MonoBehaviour
    {
        [SerializeField] private MapGenerationConfig config;
        [SerializeField] private MapBuilder builder;
        [SerializeField] private RoomNavigator navigator;

        [SerializeField] private int seed = 1234;
        [SerializeField, Min(1)] private int floorsPerRun = 2;

        [Tooltip("Minimapa y cabecera de depuración (arriba a la izquierda, encima del HUD). Apagado por defecto.")]
        [SerializeField] private bool showDebugMinimap;
        [SerializeField, Min(8)] private int minimapCell = 22;

        // Caché para que OnGUI no genere basura en cada fotograma.
        private GUIStyle minimapStyle;
        private int styleCell = -1;
        private string header;
        private int headerKey;

        private void Start()
        {
            if (RunManager.Instance != null && RunManager.Instance.State != null) return; // run real (Boot): no tocar

            if (config == null) { Debug.LogError("[MapDebugTool] Falta MapGenerationConfig.", this); return; }

            var run = RunManager.Instance;
            if (run == null)
            {
                run = gameObject.AddComponent<RunManager>();
                run.SavingEnabled = false; // run de pruebas: no pisa la partida guardada
            }
            run.SetUp(config, floorsPerRun);
            run.StartNewRun(seed);
            Log(run);
        }

        [ContextMenu("Nueva run con esta semilla")]
        public void Restart()
        {
            var run = RunManager.Instance;
            if (run == null) return;
            run.SetUp(config, floorsPerRun);
            run.StartNewRun(seed);
            Log(run);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            var run = RunManager.Instance;
            if (keyboard == null || navigator == null || run == null) return;
            if (Time.timeScale == 0f || Balatruc.Combat.PartidaCartasLauncher.IsActive || Balatruc.Deck.DeckManagementLauncher.IsActive || Balatruc.Rewards.RewardSceneLauncher.IsActive) return; // en pausa, duelo, gestión de mazo o recompensa no se aceptan atajos de depuración

            if (navigator.Player == null)
            {
                // El navegador del modo de la run: con pasillos, cada flecha entra o sale de un pasillo.
                IMapNavigator nav = builder != null && builder.Navigator != null ? builder.Navigator : navigator;
                if (keyboard.upArrowKey.wasPressedThisFrame)    nav.Move(Direction.North);
                if (keyboard.downArrowKey.wasPressedThisFrame)  nav.Move(Direction.South);
                if (keyboard.rightArrowKey.wasPressedThisFrame) nav.Move(Direction.East);
                if (keyboard.leftArrowKey.wasPressedThisFrame)  nav.Move(Direction.West);
            }

            if (keyboard.nKey.wasPressedThisFrame)
            {
                if (run.GoToNextFloor()) Log(run);
                else Restart(); // tras el último piso, vuelve a empezar la misma run
            }
            if (keyboard.rKey.wasPressedThisFrame)
            {
                seed = SeedService.NewRunSeed();
                Restart();
            }
            if (keyboard.pKey.wasPressedThisFrame)
            {
                GameplaySettings.MapLayout = GameplaySettings.MapLayout == MapLayoutMode.RoomToRoom
                    ? MapLayoutMode.RoomCorridorRoom
                    : MapLayoutMode.RoomToRoom;
                Restart(); // el modo se copia al empezar la run
            }
        }

        private void Log(RunManager run)
        {
            var floor = run.State != null ? run.State.currentFloor : null;
            if (floor == null) return;
            Debug.Log($"[MapDebugTool] Semilla {run.State.seed} · piso {floor.floorIndex + 1}/{run.State.floorCount} · " +
                      $"{floor.rooms.Count} salas" + (floor.usedFallback ? " · MAPA SEGURO" : ""), this);
        }

        private void OnGUI()
        {
            // Solo se dibuja: no hay nada interactivo, así que basta con el evento Repaint.
            if (Event.current.type != EventType.Repaint) return;

            var map = builder != null ? builder.Map : null;
            if (!showDebugMinimap || map == null || navigator == null || navigator.Current == null) return;

            int minX = int.MaxValue, maxY = int.MinValue;
            foreach (var room in map.rooms)
            {
                minX = Mathf.Min(minX, room.pos.x);
                maxY = Mathf.Max(maxY, room.pos.y);
            }

            if (minimapStyle == null || styleCell != minimapCell)
            {
                minimapStyle = new GUIStyle(GUI.skin.box) { fontSize = Mathf.Max(8, minimapCell / 2 - 1), alignment = TextAnchor.MiddleCenter };
                styleCell = minimapCell;
            }

            foreach (var room in map.rooms)
            {
                if (room.Concealed) continue; // la secreta no sale hasta descubrirla

                bool current = room.id == navigator.Current.Node.id;
                var rect = new Rect(10 + (room.pos.x - minX) * (minimapCell + 4),
                                    30 + (maxY - room.pos.y) * (minimapCell + 4),
                                    minimapCell, minimapCell);
                GUI.color = current ? Color.white : room.visited ? new Color(0.75f, 0.75f, 0.75f) : new Color(0.4f, 0.4f, 0.4f);
                GUI.Box(rect, room.guardian ? "G" : Label(room.type), minimapStyle);
            }

            GUI.color = Color.white;
            GUI.Label(new Rect(10, 8, 700, 20), Header(map));
        }

        // El texto solo se recompone cuando cambia algo de lo que muestra.
        private string Header(FloorMap map)
        {
            var run = RunManager.Instance;
            int runSeed = run != null && run.State != null ? run.State.seed : seed;
            int floors = run != null && run.State != null ? run.State.floorCount : floorsPerRun;
            var node = navigator.Current.Node;
            int layout = run != null ? (int)run.MapLayout : 0;
            int key = unchecked(((((runSeed * 31 + map.floorIndex) * 31 + node.id) * 31 + floors) * 31 + (navigator.Player == null ? 1 : 0)) * 31 + layout);
            if (header == null || key != headerKey)
            {
                headerKey = key;
                header = $"Semilla {runSeed} · piso {map.floorIndex + 1}/{floors} · sala {node.id} ({node.type})" +
                         (navigator.Player == null ? " · flechas: mover" : "") + " · N: piso · R: semilla" +
                         $" · P: modo ({(run != null ? run.MapLayout : GameplaySettings.MapLayout)})";
            }
            return header;
        }

        private static string Label(RoomType type)
        {
            switch (type)
            {
                case RoomType.Start:  return "E";
                case RoomType.Combat: return "C";
                case RoomType.Event:  return "EV";
                case RoomType.Chest:  return "TS";
                case RoomType.Shop:   return "T";
                case RoomType.Exit:   return "S";
                case RoomType.Boss:   return "J";
                case RoomType.Empty:  return "·";
                default:              return "?";
            }
        }

        /// <summary>Lo usan las herramientas de editor al preparar la escena.</summary>
        public void SetUp(MapGenerationConfig generationConfig, MapBuilder mapBuilder, RoomNavigator roomNavigator)
        {
            config = generationConfig;
            builder = mapBuilder;
            navigator = roomNavigator;
        }
    }
}
