using System;
using System.Collections;
using Balatruc.Core.Map;
using Balatruc.Run;
using UnityEngine;
using UnityEngine.UI;

namespace Balatruc.Map
{
    /// <summary>
    /// Mueve al jugador entre salas sin pasillos: al cruzar la puerta East, fundido corto y aparece en la
    /// puerta West de la sala de la derecha. Solo la sala actual está activa.
    /// En modo salas y pasillos no escucha las puertas (HandlesDoors = false): CorridorNavigator decide
    /// y le pide entrar o salir de las salas con EnterRoom / LeaveRoom.
    /// </summary>
    public sealed class RoomNavigator : MonoBehaviour, IMapNavigator
    {
        [SerializeField] private MapBuilder builder;

        [Tooltip("Raíz del personaje (el chibi). Si está vacío, se navega sin jugador (para probar el mapa).")]
        [SerializeField] private Transform player;

        [SerializeField] private RoomCamera roomCamera;

        [Tooltip("Opcional: CanvasGroup negro a pantalla completa para el fundido. Si está vacío, se crea uno al empezar.")]
        [SerializeField] private CanvasGroup fade;
        [SerializeField] private bool createFadeIfMissing = true;

        [SerializeField, Min(0f)] private float fadeDuration = 0.12f;

        [Tooltip("Tiempo tras entrar en una sala en el que se ignoran las puertas (evita rebotes).")]
        [SerializeField, Min(0f)] private float doorCooldown = 0.25f;

        [Tooltip("Red de seguridad: si el jugador cae más de esto por debajo de la sala, vuelve a su punto de inicio.")]
        [SerializeField, Min(1f)] private float fallLimit = 5f;

        public RoomController Current { get; private set; }
        public Transform Player => player;
        public bool IsTransitioning { get; private set; }

        /// <summary>false en modo salas y pasillos: las puertas las gestiona CorridorNavigator. Lo fija MapBuilder.</summary>
        public bool HandlesDoors { get; set; } = true;

        /// <summary>Se dispara al entrar en una sala, después de mover al jugador y la cámara.</summary>
        public event Action<RoomNode> RoomEntered;

        private float blockedUntil;
        private Canvas fadeCanvas; // solo si lo creamos nosotros: se apaga cuando el fundido está a 0

        private void Awake()
        {
            if (fade == null && createFadeIfMissing) fade = CreateFadeOverlay();
        }

        private void OnEnable()  { if (builder) builder.DoorCrossed += OnDoorCrossed; }
        private void OnDisable()
        {
            if (builder) builder.DoorCrossed -= OnDoorCrossed;
            StopAllCoroutines();
            IsTransitioning = false;
        }

        /// <summary>Coloca al jugador en una sala del piso recién construido (la entrada, o la guardada al continuar).</summary>
        public void Begin(int roomId)
        {
            if (builder == null || builder.Map == null) { Debug.LogError("[RoomNavigator] Construye el piso antes.", this); return; }

            StopAllCoroutines();
            IsTransitioning = false;
            foreach (var room in builder.Rooms) room.gameObject.SetActive(false);
            Current = null;
            Enter(roomId, null);
        }

        /// <summary>Intenta pasar a la sala vecina en esa dirección. false si no hay puerta abierta.</summary>
        public bool Move(Direction direction)
        {
            if (IsTransitioning || Current == null || Time.time < blockedUntil) return false;
            if (!builder.Map.TryGetNeighbor(Current.Node.id, direction, out int target)) return false;

            var exitDoor = Current.Door(direction);
            if (exitDoor != null && exitDoor.State != DoorState.Open) return false;

            StartCoroutine(Transition(target, direction.Opposite()));
            return true;
        }

        private void LateUpdate()
        {
            if (player == null || Current == null || IsTransitioning) return;
            if (player.position.y > Current.transform.position.y - fallLimit) return;

            Debug.LogWarning($"[RoomNavigator] El jugador ha caído en la sala {Current.Node.id} ({Current.Node.type}) " +
                             $"en {player.position}; vuelve al punto de inicio. Si se repite, revisa el suelo de esa forma de sala " +
                             "y el Center del CharacterController.", this);
            PlayerTeleport.Move(player, LastSafeGround.Resolve(player, Current.StartPoint.position), player.rotation);
        }

        private void OnDoorCrossed(RoomController room, RoomTransitionTrigger door, Collider other)
        {
            if (!HandlesDoors || room != Current) return;
            if (player != null && !other.transform.IsChildOf(player)) return;
            Move(door.Direction);
        }

        private IEnumerator Transition(int target, Direction entryDoor)
        {
            IsTransitioning = true;
            if (player) player.GetComponent<ChibiController>()?.PauseForTransition(this);
            yield return Fade(1f);
            Enter(target, entryDoor);
            yield return Fade(0f);
            IsTransitioning = false;
        }

        /// <summary>Entra en una sala por una de sus puertas (sin fundido: lo hace quien llama). Lo usa CorridorNavigator.</summary>
        public void EnterRoom(int roomId, Direction throughDoor) => Enter(roomId, throughDoor);

        /// <summary>Apaga la sala actual sin entrar en otra (el jugador pasa a un pasillo). Lo usa CorridorNavigator.</summary>
        public void LeaveRoom()
        {
            if (Current != null) Current.gameObject.SetActive(false);
            Current = null;
            if (roomCamera != null) roomCamera.Release(); // en el pasillo manda CorridorCamera
        }

        private void Enter(int roomId, Direction? throughDoor)
        {
            var next = builder.Room(roomId);
            if (next == null) return;

            if (Current != null) Current.gameObject.SetActive(false);
            if (next.TryGetComponent<PlaygroundLayout>(out var patio))
            {
                int previousEntry = next.Node.playgroundEntryNeighbor;
                patio.Arrange(next, builder.Map, throughDoor);
                if (previousEntry != next.Node.playgroundEntryNeighbor)
                    builder.RefreshPlaygroundPaths(next);
            }
            next.gameObject.SetActive(true);
            Current = next;

            if (player != null)
            {
                Transform spawn = null;
                if (throughDoor.HasValue)
                {
                    var door = next.Door(throughDoor.Value);
                    if (door != null) spawn = door.SpawnPoint;
                }
                if (spawn == null) spawn = next.StartPoint;

                // Mirando hacia dentro de la sala: lo contrario de la puerta por la que entra.
                var facing = throughDoor.HasValue ? throughDoor.Value.Opposite().Offset() : new GridPos(0, 1);
                PlayerTeleport.Move(player, spawn.position, Quaternion.LookRotation(new Vector3(facing.x, 0f, facing.y)));
                LastSafeGround.MarkOn(player, spawn.position);
            }

            if (roomCamera != null) roomCamera.Frame(next, builder.Catalog.CellSize, player);

            next.Node.visited = true;
            var run = RunManager.Instance != null ? RunManager.Instance.State : null;
            if (run != null && run.currentFloor == builder.Map) run.currentRoomId = roomId;

            blockedUntil = Time.time + doorCooldown;
            RoomEntered?.Invoke(next.Node);

            // Autoguardado al entrar en cada sala (GDD 10.1: al terminar cada sala). En un pasillo no se guarda:
            // al continuar se aparece en la última sala.
            if (run != null && run.currentFloor == builder.Map) RunManager.Instance.Save();
        }

        /// <summary>Fundido a negro (1) o desde negro (0). Lo usa MapBuilder al cambiar de piso.</summary>
        public IEnumerator FadeTo(float target) => Fade(target);

        private IEnumerator Fade(float target)
        {
            if (fade == null || fadeDuration <= 0f)
            {
                SetFadeAlpha(target);
                yield break;
            }

            float start = fade.alpha, t = 0f;
            while (t < fadeDuration)
            {
                t += Time.unscaledDeltaTime;
                SetFadeAlpha(Mathf.Lerp(start, target, t / fadeDuration));
                yield return null;
            }
            SetFadeAlpha(target);
        }

        // Con alfa 0 el Canvas se apaga: si no, se seguiría dibujando un quad transparente a pantalla completa.
        private void SetFadeAlpha(float alpha)
        {
            if (fade == null) return;
            fade.alpha = alpha;
            if (fadeCanvas != null) fadeCanvas.enabled = alpha > 0f;
        }

        /// <summary>Canvas negro a pantalla completa, por encima de todo y sin bloquear clics.</summary>
        private CanvasGroup CreateFadeOverlay()
        {
            var go = new GameObject("RoomFade", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            go.transform.SetParent(transform, false);

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;

            var image = new GameObject("Black", typeof(RectTransform), typeof(Image));
            image.transform.SetParent(go.transform, false);
            var rect = (RectTransform)image.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var img = image.GetComponent<Image>();
            img.color = Color.black;
            img.raycastTarget = false;

            fadeCanvas = canvas;
            canvas.enabled = false;

            var group = go.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;
            return group;
        }

        /// <summary>Lo usan las herramientas de editor al preparar la escena.</summary>
        public void SetUp(MapBuilder mapBuilder, RoomCamera camera, Transform playerRoot)
        {
            builder = mapBuilder;
            roomCamera = camera;
            player = playerRoot;
        }
    }
}
