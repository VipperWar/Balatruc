using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Balatruc.Core.Common;
using Balatruc.Core.Map;
using Balatruc.Data;
using Balatruc.Run;
using Balatruc.Tutorial;
using UnityEngine;

namespace Balatruc.Map
{
    /// <summary>
    /// Lee el layout de salas guardado en RunState e instancia los prefabs de sala en la escena Map.
    /// No genera nada: la generación la hace MapGenerator antes, como datos.
    /// Sala a sala: cada sala va en su celda y RoomNavigator salta de una a otra.
    /// Salas y pasillos (RunState.mapLayout): además monta un pasillo por conexión en una zona aparte
    /// (todos a lo largo de X) y navega CorridorNavigator. Las salas se colocan igual en los dos modos.
    /// Cuando RunManager genera otro piso (salida, o nueva run), lo reconstruye con un fundido.
    /// </summary>
    public sealed class MapBuilder : MonoBehaviour, IExplorationMap
    {
        [SerializeField] private RoomCatalog catalog;

        [Tooltip("Marcos de oros, copas, espadas y bastos para las puertas con MarcoAnchor.")]
        [SerializeField] private GameObject[] doorFrames = Array.Empty<GameObject>();

        [Tooltip("Variantes de carta para el suelo de los pasillos del sueño.")]
        [SerializeField] private GameObject[] corridorCards = Array.Empty<GameObject>();

        [Tooltip("Padre de las salas instanciadas. Si está vacío, este objeto.")]
        [SerializeField] private Transform roomsParent;

        [Tooltip("Si está asignado, al construir coloca al jugador en la sala actual de la run.")]
        [SerializeField] private RoomNavigator navigator;

        [Tooltip("Construir al empezar si hay una run en marcha (RunManager en Boot).")]
        [SerializeField] private bool buildOnStart = true;

        [Header("Modo salas y pasillos (vacío = solo sala a sala)")]
        [SerializeField] private CorridorCatalog corridorCatalog;
        [SerializeField] private CorridorNavigator corridorNavigator;

        [Tooltip("Padre de los pasillos instanciados. Si está vacío, el mismo que las salas.")]
        [SerializeField] private Transform corridorsParent;

        [Tooltip("Dónde empieza la zona de pasillos, lejos de la rejilla de salas.")]
        [SerializeField] private Vector3 corridorsOrigin = new Vector3(0f, 0f, -200f);

        [Tooltip("Separación en Z entre pasillos (solo hay uno activo cada vez).")]
        [SerializeField, Min(10f)] private float corridorSpacing = 20f;

        private readonly Dictionary<int, RoomController> rooms = new Dictionary<int, RoomController>();
        private readonly Dictionary<int, CorridorController> corridors = new Dictionary<int, CorridorController>();
        private RunManager run;

        public RoomCatalog Catalog => catalog;
        public FloorMap Map { get; private set; }
        public IEnumerable<RoomController> Rooms => rooms.Values;
        public IEnumerable<CorridorController> Corridors => corridors.Values;

        /// <summary>El piso actual se juega con pasillos. Solo si la run lo pide y hay catálogo y navegador de pasillos.</summary>
        public bool CorridorMode { get; private set; }

        /// <summary>Navegador del modo actual: CorridorNavigator con pasillos, RoomNavigator sala a sala.</summary>
        public IMapNavigator Navigator
        {
            get
            {
                if (CorridorMode && corridorNavigator != null) return corridorNavigator;
                return navigator != null ? navigator : null;
            }
        }

        public RoomNavigator RoomNavigator => navigator;
        public CorridorNavigator CorridorNavigator => corridorNavigator;

        /// <summary>Se dispara cuando el jugador (u otro collider) entra en el trigger de una puerta abierta.</summary>
        public event Action<RoomController, RoomTransitionTrigger, Collider> DoorCrossed;

        /// <summary>Se dispara cuando el jugador (u otro collider) llega a una salida de un pasillo.</summary>
        public event Action<CorridorController, CorridorEnd, Collider> CorridorExitReached;

        /// <summary>Pasillo que une dos salas, o null.</summary>
        public CorridorController Corridor(int roomA, int roomB)
        {
            foreach (var corridor in corridors.Values)
                if (corridor != null && corridor.Node.Connects(roomA, roomB)) return corridor;
            return null;
        }

        private Transform Parent => roomsParent ? roomsParent : transform;

        public RoomController Room(int id) => rooms.TryGetValue(id, out var room) ? room : null;

        public Vector3 PositionOf(GridPos pos) =>
            Parent.position + new Vector3(pos.x * catalog.CellSize.x, 0f, pos.y * catalog.CellSize.y);

        private void Start()
        {
            run = RunManager.Instance;
            if (run == null) return; // sin run no hay nada que construir

            PauseMenu.Ensure(this);   // Esc: pausa (si la escena no lo trae ya montado)
            ExplorationHud.Ensure(this); // HUD: semilla y piso, ESC, TAB, M, mapa y brújula

            run.FloorGenerated += OnFloorGenerated;
            var state = run.State;
            if (buildOnStart && state != null && state.currentFloor != null)
            {
                Build(state.currentFloor);
                Navigator?.Begin(state.currentRoomId);
            }
        }

        private void OnDestroy()
        {
            if (run != null) run.FloorGenerated -= OnFloorGenerated;
        }

        private void OnEnable() => MapExploration.Begin(this);
        private void OnDisable() => MapExploration.End(this);

        // ------------------------------------------------------------------ Salas secretas (Lentes de la verdad)

        /// <summary>Sala en la que está el jugador, o -1 en un pasillo, cambiando de sala o sin piso.</summary>
        private int PlayerRoomId
        {
            get
            {
                if (Map == null || Navigator == null || Navigator.IsTransitioning) return -1;
                var room = navigator != null ? navigator.Current : null;
                if (CorridorMode && corridorNavigator != null && corridorNavigator.Current != null) return -1;
                return room != null && room.Node != null ? room.Node.id : -1;
            }
        }

        public int ConcealedSecretsNextToPlayer
        {
            get
            {
                int roomId = PlayerRoomId;
                return roomId < 0 ? 0 : Map.ConcealedSecretsNextTo(roomId).Count;
            }
        }

        public int RevealSecretsNextToPlayer()
        {
            int roomId = PlayerRoomId;
            if (roomId < 0) return 0;

            var revealed = Map.DiscoverSecretsNextTo(roomId);
            var room = Room(roomId);
            foreach (int secretId in revealed)
            {
                // La pared falsa de la sala actual se abre.
                foreach (var direction in DirectionExtensions.All)
                    if (room != null && Map.TryGetNeighbor(roomId, direction, out int neighbor) && neighbor == secretId)
                        room.Door(direction)?.Reveal();

                // Su pasillo deja de estar oculto (se ve en el mapa y se guarda con la run).
                foreach (var corridor in corridors.Values)
                    if (corridor != null && corridor.Node.Connects(roomId, secretId))
                        corridor.Node.hidden = false;

                Debug.Log($"[Objetos] Sala secreta {secretId} descubierta desde la sala {roomId}.");
            }

            if (revealed.Count > 0)
            {
                PlaySecretDiscoveredSound();
                if (run != null) run.Save();
            }
            return revealed.Count;
        }

        private AudioSource sfxSource;

        /// <summary>
        /// Sonido de sala secreta descubierta (AudioLibrary.secretRoomDiscovered), sin posición en el espacio, con el
        /// volumen general y el de efectos de Opciones. Sin clip en la biblioteca no suena nada.
        /// </summary>
        private void PlaySecretDiscoveredSound()
        {
            var library = Balatruc.Presentation.Audio.AudioLibrary.Instance;
            if (library == null || library.secretRoomDiscovered == null) return;
            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
                sfxSource.spatialBlend = 0f;
            }
            float volume = library.secretRoomDiscoveredVolume * GameplaySettings.MasterVolume * GameplaySettings.SfxVolume;
            sfxSource.PlayOneShot(library.secretRoomDiscovered, Mathf.Clamp01(volume));
        }

        private void OnFloorGenerated(FloorMap floor) => StartCoroutine(SwitchFloor(floor));

        /// <summary>
        /// Cambio de piso: jugador congelado durante todo el cambio, fundido a negro, piso nuevo,
        /// jugador en la entrada y un fotograma de margen (para que desaparezcan las salas viejas) antes de soltarlo.
        /// </summary>
        private IEnumerator SwitchFloor(FloorMap floor)
        {
            // El navegador del piso anterior hace el fundido de salida; el del nuevo, el de entrada (el modo no cambia en una run).
            var nav = Navigator;
            var interactor = nav != null && nav.Player ? nav.Player.GetComponent<PlayerInteractor>() : null;
            if (interactor) interactor.LockControls(true);

            if (nav != null) yield return nav.FadeTo(1f);

            // Si construir falla, el jugador se coloca igualmente: si no, se quedaría sobre el vacío.
            try { Build(floor); }
            catch (Exception e) { Debug.LogException(e, this); }

            nav = Navigator;
            if (nav != null) nav.Begin(floor.entranceId);
            else Debug.LogError("[MapBuilder] Falta el RoomNavigator: nadie coloca al jugador en el piso nuevo.", this);

            yield return null;
            if (interactor) interactor.LockControls(false);
            if (nav != null) yield return nav.FadeTo(0f);

            Debug.Log($"[MapBuilder] Piso {floor.floorIndex + 1}: {floor.rooms.Count} salas.", this);
        }

        public void Build(FloorMap map)
        {
            if (catalog == null) { Debug.LogError("[MapBuilder] Falta el catálogo de salas.", this); return; }

            Clear();
            Map = map;
            ApplyMode();
            var rng = new SeededRng(map.visualSeed);

            int classroomNumber = 0;
            foreach (var node in map.rooms.OrderBy(r => r.id))
            {
                var directions = DirectionExtensions.All.Where(d => map.TryGetNeighbor(node.id, d, out _)).ToList();
                // Piso hecho a mano (tutorial): la sala tiene su propia forma y su contenido.
                bool isFixed = catalog.TryGetFixed(node.id, out var fixedRoom);
                var prefab = isFixed ? fixedRoom.shape.GetComponent<RoomController>() : PickShape(node.type, directions, rng);
                if (isFixed && prefab != null && !prefab.Supports(directions))
                    Debug.LogWarning($"[MapBuilder] La forma fija de la sala {node.id} no tiene todas las puertas " +
                                     $"({string.Join(", ", directions)}).", this);
                if (prefab == null)
                {
                    Debug.LogError($"[MapBuilder] Ninguna forma de sala admite las puertas {string.Join(", ", directions)} " +
                                   $"(sala {node.id}, {node.type}). Añade una al catálogo.", this);
                    continue;
                }

                var room = Instantiate(prefab, PositionOf(node.pos), Quaternion.identity, Parent);
                room.name = $"Room {node.id} · {node.type} {node.pos}";
                room.Bind(node);
                // Todos los pasillos conectados a una misma aula deben enseñar el mismo número.
                if (room.Destination == SignDestination.Classroom && !room.CorridorPlate)
                    room.ClassroomNumber = ++classroomNumber;
                PlaceDoorFrames(room, directions, map.visualSeed, node.id);
                
                if (room.TryGetComponent<DreamDecorationGenerator>(out var decoration))
                {
                    decoration.Generate(map.visualSeed, node.id);
                }

                foreach (var direction in DirectionExtensions.All)
                {
                    var door = room.Door(direction);
                    if (door == null) continue;

                    var state = DoorState.Wall;
                    if (map.TryGetNeighbor(node.id, direction, out int neighbor))
                        state = map.IsDoorConcealed(node.id, neighbor) ? DoorState.Hidden : DoorState.Open;
                    door.Configure(state);
                }
                if (room.TryGetComponent<PlaygroundLayout>(out var patio))
                    patio.Arrange(room, map, null);

                // Con pasillos, el duelo de una sala de combate está en el pasillo: la sala queda vacía (sala de paso).
                bool transit = CorridorMode && CorridorPlanner.IsTransitRoom(node);
                var content = isFixed
                    ? (transit ? fixedRoom.transitContent : fixedRoom.content)
                    : (transit ? null : catalog.ContentFor(node));
                if (content != null)
                {
                    room.Content = Instantiate(content, room.ContentAnchor.position, room.ContentAnchor.rotation, room.ContentAnchor);
                    foreach (var interactable in room.Content.GetComponentsInChildren<Interactable>(true))
                    {
                        interactable.Room = room;
                        interactable.Builder = this;
                    }
                }

                room.DoorCrossed += ForwardDoorCrossed;
                room.gameObject.SetActive(false); // RoomNavigator activa la sala actual
                rooms[node.id] = room;
            }

            if (CorridorMode) BuildCorridors(map);
        }

        /// <summary>
        /// Baraja los cuatro marcos con la semilla visual del piso y el id de la sala, de modo que
        /// el reparto se repite al reconstruirla. Cada puerta con MarcoAnchor recibe un palo distinto.
        /// </summary>
        private void PlaceDoorFrames(RoomController room, List<Direction> directions, int visualSeed, int roomId)
        {
            if (doorFrames.Length == 0) return;

            if (doorFrames.Length != 4 || doorFrames.Any(frame => frame == null)
                || doorFrames.Distinct().Count() != 4)
            {
                Debug.LogWarning("Asigna cuatro prefabs de marco distintos en Door Frames.", this);
                return;
            }

            var frames = new List<GameObject>(doorFrames);
            var rng = new SeededRng(SeededRng.Derive(visualSeed, 2, roomId));
            rng.Shuffle(frames);

            for (int i = 0; i < directions.Count; i++)
            {
                var door = room.Door(directions[i]);
                if (door == null) continue;

                var anchor = door.transform.Find("Open/MarcoAnchor");
                if (anchor != null)
                    Instantiate(frames[i], anchor, false);
            }
        }

        /// <summary>
        /// Decide el modo del piso: siempre con pasillos (los duelos van en ellos). Solo si falta algo para montarlos se
        /// juega sala a sala, sin duelos, con un aviso (así una escena sin preparar no se rompe).
        /// </summary>
        private void ApplyMode()
        {
            CorridorMode = true;
            if (corridorCatalog == null || corridorNavigator == null || corridorCatalog.Shapes.Count == 0)
            {
                Debug.LogWarning("[MapBuilder] Faltan el catálogo de pasillos o el CorridorNavigator: se juega sala a sala " +
                                 "y SIN DUELOS. Usa Balatruc > Mapa > Preparar escena abierta.", this);
                CorridorMode = false;
            }

            if (navigator) navigator.HandlesDoors = !CorridorMode;
            if (corridorNavigator) corridorNavigator.enabled = CorridorMode;
        }

        /// <summary>Un pasillo por conexión, en fila en la zona de pasillos. Cada uno con su propio rng visual.</summary>
        private void BuildCorridors(FloorMap map)
        {
            var state = RunManager.Instance != null ? RunManager.Instance.State : null;
            var nodes = state != null && state.currentFloor == map && state.currentCorridors != null && state.currentCorridors.Count > 0
                ? state.currentCorridors
                : CorridorPlanner.Plan(map, new MapGenerationSettings()); // sin run (pruebas): no se guardan

            foreach (var node in nodes)
            {
                // Rng propio por pasillo: no consume el de las salas, así que sus formas no cambian.
                var rng = new SeededRng(SeededRng.Derive(map.visualSeed, 1, node.id));
                var fixedShape = corridorCatalog.FixedShapeFor(node.id);
                var prefab = fixedShape != null ? fixedShape.GetComponent<CorridorController>()
                    : ExteriorFor(node) ?? PickCorridorShape(rng);
                if (prefab == null)
                {
                    Debug.LogError("[MapBuilder] El catálogo de pasillos no tiene formas válidas (con CorridorController).", this);
                    return;
                }

                var corridor = CreateCorridor(node, prefab);
                if (corridor.TryGetComponent<CorridorSignage>(out var signs))
                    signs.Place(Room(corridor.RoomAt(CorridorEnd.Start)), Room(corridor.RoomAt(CorridorEnd.End)));
                PlaceCorridorCards(corridor, map.visualSeed, node.id);

                // Genera la decoración flotante una vez al construir este pasillo.
                if (corridor.TryGetComponent<DreamDecorationGenerator>(out var decoration))
                {
                    int corridorVisualSeed = SeededRng.Derive(map.visualSeed, 5);
                    decoration.Generate(corridorVisualSeed, node.id);
                }

                // Duelo del pasillo (CorridorPlanner): corta el paso hasta ganarlo. El del guardián lleva su propio contenido.
                var duelPrefab = node.guardian && corridorCatalog.GuardianContent != null
                    ? corridorCatalog.GuardianContent
                    : corridorCatalog.CombatContent;
                if (node.encounter == CorridorEncounter.Combat && duelPrefab != null)
                {
                    var anchor = corridor.EncounterAnchor;
                    corridor.Content = Instantiate(duelPrefab, anchor.position, anchor.rotation, anchor);
                    foreach (var duel in corridor.Content.GetComponentsInChildren<CorridorDuel>(true)) duel.Bind(corridor, map);
                }
                corridor.gameObject.SetActive(false);
            }
        }

        private bool IsGate(int roomId, int neighbor)
        {
            var room = Room(roomId);
            return room && room.TryGetComponent<PlaygroundLayout>(out _)
                && room.Node.playgroundEntryNeighbor >= 0 && room.Node.playgroundEntryNeighbor != neighbor;
        }

        private CorridorController ExteriorFor(CorridorNode node)
        {
            var path = corridorCatalog.PlaygroundPath;
            if (!path || !(IsGate(node.fromId, node.toId) || IsGate(node.toId, node.fromId))) return null;
            return path.GetComponent<CorridorController>();
        }

        private void OrientPath(CorridorController corridor, ExteriorCorridorLayout layout)
        {
            int left = corridor.RoomAt(CorridorEnd.Start);
            int right = corridor.RoomAt(CorridorEnd.End);
            layout.Arrange(IsGate(left, right), IsGate(right, left));
        }

        private CorridorController CreateCorridor(CorridorNode node, CorridorController prefab)
        {
            var parent = corridorsParent ? corridorsParent : Parent;
            var position = parent.position + corridorsOrigin + Vector3.back * corridorSpacing * node.id;
            var corridor = Instantiate(prefab, position, Quaternion.identity, parent);
            corridor.name = $"Corridor {node.id} · {node.fromId}→{node.toId}" +
                            (node.encounter == CorridorEncounter.Combat ? (node.guardian ? " · guardián" : " · duelo") : "");
            corridor.Bind(node);
            corridor.ExitReached += ForwardCorridorExit;
            corridors[node.id] = corridor;
            if (corridor.TryGetComponent<ExteriorCorridorLayout>(out var layout))
                OrientPath(corridor, layout);
            return corridor;
        }

        // Al generar el piso aún no se sabe por dónde se entrará al patio. Al fijar
        // su fachada solo cambian los caminos de sus portillos, durante el fundido.
        internal void RefreshPlaygroundPaths(RoomController patio)
        {
            if (!CorridorMode || !corridorCatalog.PlaygroundPath) return;
            foreach (int neighbor in patio.Node.connections)
            {
                var old = Corridor(patio.Node.id, neighbor);
                if (!old || corridorCatalog.FixedShapeFor(old.Node.id)) continue;
                var prefab = ExteriorFor(old.Node);
                if (!prefab) continue;
                if (old.TryGetComponent<ExteriorCorridorLayout>(out var existing))
                {
                    OrientPath(old, existing);
                    continue;
                }

                var path = CreateCorridor(old.Node, prefab);
                path.gameObject.SetActive(false);
                if (old.Content)
                {
                    path.Content = old.Content;
                    path.Content.transform.SetParent(path.EncounterAnchor, false);
                    foreach (var duel in path.Content.GetComponentsInChildren<CorridorDuel>(true))
                        duel.Bind(path, Map);
                }
                old.ExitReached -= ForwardCorridorExit;
                if (Application.isPlaying) Destroy(old.gameObject);
                else DestroyImmediate(old.gameObject);
            }
        }

        /// <summary>
        /// Reparte las cartas de suelo de izquierda a derecha usando la semilla del piso y el id del pasillo.
        /// Cada tramo puede recibir cualquier carta salvo la anterior. Al volver se conserva el mismo puente.
        /// </summary>
        private void PlaceCorridorCards(CorridorController corridor, int visualSeed, int corridorId)
        {
            if (corridorCards.Length == 0) return;

            if (corridorCards.Length < 2 || corridorCards.Any(card => card == null)
                || corridorCards.Distinct().Count() != corridorCards.Length)
            {
                Debug.LogWarning("Asigna al menos dos cartas distintas y rellena todas las casillas de Corridor Cards.", this);
                return;
            }

            var rng = new SeededRng(SeededRng.Derive(visualSeed, 3, corridorId));
            int previous = -1;

            for (int i = 0; ; i++)
            {
                var floor = corridor.transform.Find($"Floor_{i}");
                if (floor == null) break;

                // Tras la primera carta, sorteamos entre los índices que quedan al excluir la anterior.
                int index = rng.Next(previous < 0 ? corridorCards.Length : corridorCards.Length - 1);
                if (previous >= 0 && index >= previous) index++;

                var card = Instantiate(corridorCards[index], corridor.transform, false);
                var position = floor.localPosition;
                position.y += floor.localScale.y * 0.5f;
                card.transform.localPosition = position;

                // La carta mide 1,6 m en X y 2,4 m en Z. Cada losa deja 0,06 m de junta.
                card.transform.localScale = new Vector3(
                    (floor.localScale.x + 0.06f) / 1.6f,
                    0.3f,
                    floor.localScale.z / 2.4f);

                floor.GetComponent<MeshRenderer>().enabled = false;
                previous = index;
            }
        }

        private CorridorController PickCorridorShape(SeededRng rng)
        {
            var valid = corridorCatalog.Shapes
                .Where(go => go != null)
                .Select(go => go.GetComponent<CorridorController>())
                .Where(c => c != null)
                .ToList();
            return valid.Count > 0 ? rng.Pick(valid) : null;
        }

        public void Clear()
        {
            foreach (var room in rooms.Values)
                if (room != null) room.DoorCrossed -= ForwardDoorCrossed;

            foreach (var room in rooms.Values)
            {
                if (room == null) continue;
                // Destroy no actúa hasta el final del fotograma: se apaga ya para que sus colliders no estorben.
                room.gameObject.SetActive(false);
                if (Application.isPlaying) Destroy(room.gameObject);
                else DestroyImmediate(room.gameObject);
            }
            rooms.Clear();

            foreach (var corridor in corridors.Values)
            {
                if (corridor == null) continue;
                corridor.ExitReached -= ForwardCorridorExit;
                corridor.gameObject.SetActive(false);
                if (Application.isPlaying) Destroy(corridor.gameObject);
                else DestroyImmediate(corridor.gameObject);
            }
            corridors.Clear();
            Map = null;
        }

        /// <summary>Forma con hueco en todas las direcciones pedidas: primero las exclusivas del tipo, luego las genéricas.</summary>
        private RoomController PickShape(RoomType type, IReadOnlyCollection<Direction> directions, SeededRng rng)
        {
            foreach (var group in new[] { catalog.ExclusiveShapesFor(type), catalog.Shapes })
            {
                var valid = group
                    .Where(go => go != null)
                    .Select(go => go.GetComponent<RoomController>())
                    .Where(rc => rc != null && rc.Supports(directions))
                    .ToList();
                if (valid.Count > 0) return rng.Pick(valid);
            }
            return null;
        }

        private void ForwardDoorCrossed(RoomController room, RoomTransitionTrigger door, Collider other) =>
            DoorCrossed?.Invoke(room, door, other);

        private void ForwardCorridorExit(CorridorController corridor, CorridorEnd end, Collider other) =>
            CorridorExitReached?.Invoke(corridor, end, other);

        /// <summary>Lo usan las herramientas de editor al preparar la escena (modo salas y pasillos).</summary>
        public void SetUpCorridors(CorridorCatalog catalogOfCorridors, CorridorNavigator navigatorOfCorridors, Transform parent)
        {
            corridorCatalog = catalogOfCorridors;
            corridorNavigator = navigatorOfCorridors;
            corridorsParent = parent;
        }

        /// <summary>Lo usan las herramientas de editor al preparar la escena.</summary>
        public void SetUp(RoomCatalog roomCatalog, Transform parent, RoomNavigator roomNavigator)
        {
            catalog = roomCatalog;
            roomsParent = parent;
            navigator = roomNavigator;
        }
    }
}
