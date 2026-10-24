using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Balatruc.Core.Common;
using Balatruc.Core.Map;
using Balatruc.Data;
using Balatruc.Run;
using UnityEngine;

namespace Balatruc.Map
{
    /// <summary>
    /// Lee el layout de salas guardado en RunState e instancia los prefabs de sala en la escena Map.
    /// No genera nada: la generación la hace MapGenerator antes, como datos.
    /// No hay pasillos: cada sala va en su celda y RoomNavigator salta de una a otra.
    /// Cuando RunManager genera otro piso (salida, o nueva run), lo reconstruye con un fundido.
    /// </summary>
    public sealed class MapBuilder : MonoBehaviour
    {
        [SerializeField] private RoomCatalog catalog;

        [Tooltip("Padre de las salas instanciadas. Si está vacío, este objeto.")]
        [SerializeField] private Transform roomsParent;

        [Tooltip("Si está asignado, al construir coloca al jugador en la sala actual de la run.")]
        [SerializeField] private RoomNavigator navigator;

        [Tooltip("Construir al empezar si hay una run en marcha (RunManager en Boot).")]
        [SerializeField] private bool buildOnStart = true;

        private readonly Dictionary<int, RoomController> rooms = new Dictionary<int, RoomController>();
        private RunManager run;

        public RoomCatalog Catalog => catalog;
        public FloorMap Map { get; private set; }
        public IEnumerable<RoomController> Rooms => rooms.Values;

        /// <summary>Se dispara cuando el jugador (u otro collider) entra en el trigger de una puerta abierta.</summary>
        public event Action<RoomController, RoomTransitionTrigger, Collider> DoorCrossed;

        private Transform Parent => roomsParent ? roomsParent : transform;

        public RoomController Room(int id) => rooms.TryGetValue(id, out var room) ? room : null;

        public Vector3 PositionOf(GridPos pos) =>
            Parent.position + new Vector3(pos.x * catalog.CellSize.x, 0f, pos.y * catalog.CellSize.y);

        private void Start()
        {
            run = RunManager.Instance;
            if (run == null) return; // sin run no hay nada que construir

            run.FloorGenerated += OnFloorGenerated;
            var state = run.State;
            if (buildOnStart && state != null && state.currentFloor != null)
            {
                Build(state.currentFloor);
                if (navigator) navigator.Begin(state.currentRoomId);
            }
        }

        private void OnDestroy()
        {
            if (run != null) run.FloorGenerated -= OnFloorGenerated;
        }

        private void OnFloorGenerated(FloorMap floor) => StartCoroutine(SwitchFloor(floor));

        /// <summary>
        /// Cambio de piso: jugador congelado durante todo el cambio, fundido a negro, piso nuevo,
        /// jugador en la entrada y un fotograma de margen (para que desaparezcan las salas viejas) antes de soltarlo.
        /// </summary>
        private IEnumerator SwitchFloor(FloorMap floor)
        {
            var interactor = navigator && navigator.Player ? navigator.Player.GetComponent<PlayerInteractor>() : null;
            if (interactor) interactor.LockControls(true);

            if (navigator) yield return navigator.FadeTo(1f);

            // Si construir falla, el jugador se coloca igualmente: si no, se quedaría sobre el vacío.
            try { Build(floor); }
            catch (Exception e) { Debug.LogException(e, this); }

            if (navigator) navigator.Begin(floor.entranceId);
            else Debug.LogError("[MapBuilder] Falta el RoomNavigator: nadie coloca al jugador en el piso nuevo.", this);

            yield return null;
            if (interactor) interactor.LockControls(false);
            if (navigator) yield return navigator.FadeTo(0f);

            Debug.Log($"[MapBuilder] Piso {floor.floorIndex + 1}: {floor.rooms.Count} salas.", this);
        }

        public void Build(FloorMap map)
        {
            if (catalog == null) { Debug.LogError("[MapBuilder] Falta el catálogo de salas.", this); return; }

            Clear();
            Map = map;
            var rng = new SeededRng(map.visualSeed);

            foreach (var node in map.rooms.OrderBy(r => r.id))
            {
                var directions = DirectionExtensions.All.Where(d => map.TryGetNeighbor(node.id, d, out _)).ToList();
                var prefab = PickShape(node.type, directions, rng);
                if (prefab == null)
                {
                    Debug.LogError($"[MapBuilder] Ninguna forma de sala admite las puertas {string.Join(", ", directions)} " +
                                   $"(sala {node.id}, {node.type}). Añade una al catálogo.", this);
                    continue;
                }

                var room = Instantiate(prefab, PositionOf(node.pos), Quaternion.identity, Parent);
                room.name = $"Room {node.id} · {node.type} {node.pos}";
                room.Bind(node);

                foreach (var direction in DirectionExtensions.All)
                {
                    var door = room.Door(direction);
                    if (door == null) continue;

                    var state = DoorState.Wall;
                    if (map.TryGetNeighbor(node.id, direction, out int neighbor))
                        state = map.IsHiddenDoor(node.id, neighbor) ? DoorState.Hidden : DoorState.Open;
                    door.Configure(state);
                }

                var content = catalog.ContentFor(node.type);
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

        /// <summary>Lo usan las herramientas de editor al preparar la escena.</summary>
        public void SetUp(RoomCatalog roomCatalog, Transform parent, RoomNavigator roomNavigator)
        {
            catalog = roomCatalog;
            roomsParent = parent;
            navigator = roomNavigator;
        }
    }
}
