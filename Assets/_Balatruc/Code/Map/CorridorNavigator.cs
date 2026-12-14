using System;
using System.Collections;
using Balatruc.Core.Map;
using UnityEngine;

namespace Balatruc.Map
{
    /// <summary>
    /// Navegación del modo salas y pasillos: sala → pasillo → sala.
    /// Al cruzar una puerta abierta, fundido y el jugador aparece en el extremo del pasillo que da a esa sala;
    /// al llegar al otro extremo, entra en la sala vecina por la puerta opuesta. Volver atrás por el mismo
    /// pasillo también vale. Las salas las sigue moviendo RoomNavigator (EnterRoom / LeaveRoom), con su cámara
    /// de 20°; en el pasillo manda CorridorCamera (5°). Solo está activo en ese modo: lo decide MapBuilder.
    /// </summary>
    public sealed class CorridorNavigator : MonoBehaviour, IMapNavigator
    {
        [SerializeField] private MapBuilder builder;
        [SerializeField] private RoomNavigator rooms;
        [SerializeField] private CorridorCamera corridorCamera;

        [Tooltip("Tiempo tras entrar en un pasillo en el que se ignoran sus salidas (evita rebotes).")]
        [SerializeField, Min(0f)] private float exitCooldown = 0.3f;

        [Tooltip("Red de seguridad: si el jugador cae más de esto por debajo del pasillo, vuelve a la entrada.")]
        [SerializeField, Min(1f)] private float fallLimit = 5f;

        public CorridorController Current { get; private set; }
        public Transform Player => rooms != null ? rooms.Player : null;
        public bool IsTransitioning { get; private set; }

        /// <summary>Se dispara al entrar en un pasillo, después de mover al jugador y la cámara.</summary>
        public event Action<CorridorNode> CorridorEntered;

        private CorridorEnd enteredAt;
        private float blockedUntil;

        private void OnEnable()
        {
            if (builder == null) return;
            builder.DoorCrossed += OnDoorCrossed;
            builder.CorridorExitReached += OnExitReached;
        }

        // MapBuilder lo apaga al pasar a un piso sala a sala: suelta la cámara de pasillo para que no siga mandando.
        private void OnDisable()
        {
            StopAllCoroutines();
            IsTransitioning = false;
            LeaveCorridor();
            if (builder == null) return;
            builder.DoorCrossed -= OnDoorCrossed;
            builder.CorridorExitReached -= OnExitReached;
        }

        public void Begin(int roomId)
        {
            blockedUntil = 0f;
            StopAllCoroutines();
            IsTransitioning = false;
            LeaveCorridor();
            if (rooms != null) rooms.Begin(roomId);
        }

        public IEnumerator FadeTo(float target) => rooms != null ? rooms.FadeTo(target) : null;

        /// <summary>
        /// En una sala: entra al pasillo de esa puerta. En un pasillo (pruebas sin jugador): la dirección
        /// del pasillo sale por End y la contraria por Start.
        /// </summary>
        public bool Move(Direction direction)
        {
            if (IsTransitioning || builder == null || rooms == null || rooms.IsTransitioning) return false;

            if (Current != null)
            {
                var node = Current.Node;
                if (direction == node.direction) return Exit(Current.EndFor(node.toId));
                if (direction == node.direction.Opposite()) return Exit(Current.EndFor(node.fromId));
                return false;
            }

            var room = rooms.Current;
            if (room == null || Time.time < blockedUntil) return false;
            if (!builder.Map.TryGetNeighbor(room.Node.id, direction, out int neighbor)) return false;

            var door = room.Door(direction);
            if (door != null && door.State != DoorState.Open) return false;

            var corridor = builder.Corridor(room.Node.id, neighbor);
            if (corridor == null)
            {
                // Sin pasillo construido (catálogo incompleto): se salta a la sala como en el modo clásico.
                Debug.LogWarning($"[CorridorNavigator] No hay pasillo entre {room.Node.id} y {neighbor}; se cambia de sala sin pasillo.", this);
                return rooms.Move(direction);
            }

            StartCoroutine(EnterCorridor(corridor, corridor.EndFor(room.Node.id)));
            return true;
        }

        private void LateUpdate()
        {
            var player = Player;
            if (player == null || Current == null || IsTransitioning) return;
            if (player.position.y > Current.transform.position.y - fallLimit) return;

            Debug.LogWarning($"[CorridorNavigator] El jugador ha caído en el pasillo {Current.Node.id}; vuelve a la entrada.", this);
            PlayerTeleport.Move(player, LastSafeGround.Resolve(player, Current.SpawnAt(enteredAt).position), player.rotation);
        }

        private void OnDoorCrossed(RoomController room, RoomTransitionTrigger door, Collider other)
        {
            if (!builder.CorridorMode || room != rooms.Current) return;
            var player = Player;
            if (player != null && !other.transform.IsChildOf(player)) return;
            Move(door.Direction);
        }

        private void OnExitReached(CorridorController corridor, CorridorEnd end, Collider other)
        {
            if (!builder.CorridorMode || corridor != Current || Time.time < blockedUntil) return;
            var player = Player;
            if (player != null && !other.transform.IsChildOf(player)) return;
            Exit(end);
        }

        private bool Exit(CorridorEnd end)
        {
            if (IsTransitioning || Current == null) return false;
            StartCoroutine(ExitCorridor(end));
            return true;
        }

        private IEnumerator EnterCorridor(CorridorController corridor, CorridorEnd end)
        {
            IsTransitioning = true;
            if (Player) Player.GetComponent<ChibiController>()?.PauseForTransition(this);
            yield return FadeTo(1f);

            var node = corridor.Node;
            // Antes de activarlo: CorridorDuel lo lee en OnEnable para saber qué sala se disputa.
            corridor.EnteredFromRoomId = corridor.RoomAt(end);

            rooms.LeaveRoom();
            corridor.gameObject.SetActive(true);
            Current = corridor;
            enteredAt = end;

            node.visited = true;
            node.hidden = false; // el de la sala secreta deja de estar oculto en cuanto se cruza

            var player = Player;
            if (player != null)
            {
                // Mirando hacia dentro: desde Start hacia +X, desde End hacia −X.
                var facing = end == CorridorEnd.Start ? Vector3.right : Vector3.left;
                PlayerTeleport.Move(player, corridor.SpawnAt(end).position, Quaternion.LookRotation(facing));
                LastSafeGround.MarkOn(player, corridor.SpawnAt(end).position);

                // Vista lateral: solo se anda a lo largo del pasillo, sobre la línea de sus puntos de aparición.
                // Norte/sur: W/S también lo recorren, así la tecla que se lleva pulsada sigue valiendo.
                var chibi = player.GetComponent<ChibiController>();
                if (chibi) chibi.LockToLine(corridor.SpawnAt(end).position.z, corridor.VerticalKeysAlongX);
            }
            if (corridorCamera != null) corridorCamera.Begin(corridor, player);

            blockedUntil = Time.time + exitCooldown;
            CorridorEntered?.Invoke(node);

            yield return FadeTo(0f);
            IsTransitioning = false;
        }

        private IEnumerator ExitCorridor(CorridorEnd end)
        {
            IsTransitioning = true;
            if (Player) Player.GetComponent<ChibiController>()?.PauseForTransition(this);
            yield return FadeTo(1f);

            var node = Current.Node;
            int roomId = Current.RoomAt(end);
            // node.direction es la puerta de fromId hacia toId; en toId se entra por la opuesta.
            // Se aparece mirando hacia dentro de la sala, en el mismo sentido en que se recorría el pasillo en el mapa.
            var door = roomId == node.fromId ? node.direction : node.direction.Opposite();

            LeaveCorridor();
            rooms.EnterRoom(roomId, door); // coloca al jugador y encuadra con RoomCamera (20°)
            blockedUntil = Time.time + exitCooldown;

            yield return FadeTo(0f);
            IsTransitioning = false;
        }

        private void LeaveCorridor()
        {
            var player = Player;
            var chibi = player != null ? player.GetComponent<ChibiController>() : null;
            if (chibi) chibi.UnlockLine();

            if (corridorCamera != null) corridorCamera.End();
            if (Current != null) Current.gameObject.SetActive(false);
            Current = null;
        }

        /// <summary>Lo usan las herramientas de editor al preparar la escena.</summary>
        public void SetUp(MapBuilder mapBuilder, RoomNavigator roomNavigator, CorridorCamera camera)
        {
            builder = mapBuilder;
            rooms = roomNavigator;
            corridorCamera = camera;
        }
    }
}
