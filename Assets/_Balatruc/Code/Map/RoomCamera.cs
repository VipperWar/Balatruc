using Balatruc.Deck;
using UnityEngine;

namespace Balatruc.Map
{
    /// <summary>
    /// Cámara de sala. Por defecto, fija por sala (como en Isaac): al entrar salta a encuadrarla entera.
    /// Casi ortogonal: proyección ortográfica e inclinada 20° en X, mirando hacia +Z (North al fondo).
    /// Oculta la pared South de la sala (la que quedaría entre la cámara y el jugador).
    ///
    /// Con Follow Player (tutorial, salas más grandes que la vista), sigue al jugador con suavizado sin salirse
    /// de la celda de la sala. RoomNavigator la suelta (Release) al pasar a un pasillo, donde manda CorridorCamera.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class RoomCamera : MonoBehaviour
    {
        [Tooltip("Rotación de la cámara en X (grados).")]
        [SerializeField, Range(0f, 90f)] private float pitch = 20f;

        [Tooltip("Distancia hacia atrás desde el centro de la sala. En ortográfica solo afecta al recorte.")]
        [SerializeField, Min(1f)] private float distance = 30f;

        [SerializeField] private bool orthographic = true;

        [Tooltip("Ancho visible en metros. 0 = ancho de la celda del catálogo.")]
        [SerializeField, Min(0f)] private float visibleWidth;

        [Tooltip("Margen alrededor de la sala (1 = justo).")]
        [SerializeField, Min(0.5f)] private float margin = 1.1f;

        [Tooltip("Desplazamiento del punto de mira respecto al centro de la sala (p. ej., subirlo para ver la pared del fondo).")]
        [SerializeField] private Vector3 offset = new Vector3(0f, 1.5f, 0f);

        [Tooltip("Ocultar la pared del lado de la cámara (South). Tampoco proyecta sombra, pero sigue chocando.")]
        [SerializeField] private bool hideCameraSideWall = true;

        [Header("Seguimiento (opcional)")]
        [Tooltip("Seguir al jugador dentro de la sala en vez de encuadrarla entera. Úsalo con Visible Width menor que la sala.")]
        [SerializeField] private bool followPlayer;

        [Tooltip("Suavizado del seguimiento (0 = sin suavizar).")]
        [SerializeField, Range(0f, 30f)] private float followSmoothing = 6f;

        [Tooltip("Metros adicionales que la cámara puede mostrar más allá de los bordes norte y sur.")]
        [SerializeField, Min(0f)] private float depthOverscan = 0f;

        [Tooltip("Metros adicionales que la cámara puede mostrar más allá de los bordes este y oeste.")]
        [SerializeField, Min(0f)] private float sideOverscan = 0f;

        private Camera cam;
        private CameraZoom zoom;
        private float baseSize;
        private RoomController framed;
        private Transform target;
        private Vector2 cell;
        private Vector3 look;

        private bool UsePerspective => framed && framed.CameraFloor && framed.PerspectiveWallHeight > 0f;
        public bool FollowPlayer => followPlayer || UsePerspective;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            zoom = CameraZoom.On(gameObject);
        }

        // Size del encuadre con el zoom de la rueda (CameraZoom) aplicado.
        private float ZoomedSize
        {
            get
            {
                if (zoom == null) zoom = CameraZoom.On(gameObject);
                return zoom.Resolve(baseSize);
            }
        }

        public void Frame(RoomController room, Vector2 cellSize) => Frame(room, cellSize, null);

        /// <summary>Encuadra la sala. Con seguimiento activo y `follow` asignado, la sigue dentro de la sala.</summary>
        public void Frame(RoomController room, Vector2 cellSize, Transform follow)
        {
            if (cam == null) cam = GetComponent<Camera>();

            room.SetCameraSideVisible(!hideCameraSideWall);

            framed = room;
            if (UsePerspective)
            {
                cam.orthographic = false;
                cam.fieldOfView = 36f;
                baseSize = 3.2f;
                target = follow;
                look = target ? target.position : room.CameraFocus.position;
                ApplyPerspective();
                return;
            }

            cam.orthographic = orthographic;
            if (orthographic)
            {
                float width = (visibleWidth > 0f ? visibleWidth : cellSize.x) * margin;
                baseSize = width / Mathf.Max(0.01f, cam.aspect) * 0.5f;
                cam.orthographicSize = ZoomedSize;
            }

            cell = cellSize;
            target = followPlayer ? follow : null;
            look = target != null ? Clamp(target.position) : room.CameraFocus.position;
            Apply(look);
        }

        /// <summary>Deja de encuadrar la sala (el jugador pasa a un pasillo). Lo llama RoomNavigator.LeaveRoom.</summary>
        public void Release()
        {
            framed = null;
            target = null;
        }

        private void LateUpdate()
        {
            if (DeckManagementLauncher.IsActive || Balatruc.Rewards.RewardSceneLauncher.IsActive) return;
            if (framed == null) return;
            if (UsePerspective)
            {
                if (target)
                    look = followSmoothing <= 0f ? target.position :
                        Vector3.Lerp(look, target.position, 1f - Mathf.Exp(-followSmoothing * Time.deltaTime));
                ApplyPerspective();
                return;
            }
            if (orthographic) cam.orthographicSize = ZoomedSize;
            if (target == null) return;
            var goal = Clamp(target.position);
            look = followSmoothing <= 0f ? goal : Vector3.Lerp(look, goal, 1f - Mathf.Exp(-followSmoothing * Time.deltaTime));
            Apply(look);
        }

        /// <summary>Punto de mira dentro de la sala: el jugador, sin que la vista se salga de la celda.</summary>
        private Vector3 Clamp(Vector3 worldPos)
        {
            var center = framed.CameraFocus.position;
            if (cam == null || !orthographic) return center;

            Vector2 floorSize = cell;
            if (framed.CameraFloor != null)
            {
                Bounds bounds = framed.CameraFloor.bounds;
                floorSize = new Vector2(bounds.size.x, bounds.size.z);
                center.x = bounds.center.x;
                center.z = bounds.center.z;
            }

            float halfWidth = cam.orthographicSize * cam.aspect;
            // En ortográfica inclinada, la mitad de la altura de la vista cubre size / sen(pitch) metros de suelo.
            float halfDepth = cam.orthographicSize / Mathf.Max(0.2f, Mathf.Sin(pitch * Mathf.Deg2Rad));
            float maxX = Mathf.Max(0f, floorSize.x * 0.5f + sideOverscan - halfWidth);
            float maxZ = Mathf.Max(0f, floorSize.y * 0.5f + depthOverscan - halfDepth);
            return new Vector3(center.x + Mathf.Clamp(worldPos.x - center.x, -maxX, maxX),
                               center.y,
                               center.z + Mathf.Clamp(worldPos.z - center.z, -maxZ, maxZ));
        }

        private void ApplyPerspective()
        {
            const float tilt = 39f;
            const float eyeHeight = 0.8f;
            var floor = framed.CameraFloor.bounds;
            float angle = tilt * Mathf.Deg2Rad;
            float half = cam.fieldOfView * 0.5f * Mathf.Deg2Rad;
            float bottom = 1f / Mathf.Tan(angle + half);
            float top = 1f / Mathf.Tan(angle - half);
            float wall = framed.PerspectiveWallHeight;
            // Intersecciones de los rayos inferior y superior con el suelo sur y la coronación norte.
            float maxHeight = (floor.size.z + wall * top) / (top - bottom);
            float widthFactor = cam.aspect * Mathf.Sin(half) / Mathf.Sin(angle + half);
            float height = eyeHeight + ZoomedSize * Mathf.Sin(angle) / Mathf.Tan(half);
            height = Mathf.Min(height, maxHeight, floor.extents.x / widthFactor);
            float south = floor.min.z - height * bottom;
            float north = floor.max.z - (height - wall) * top;
            float z = Mathf.Clamp(look.z - (height - eyeHeight) / Mathf.Tan(angle), south, Mathf.Max(south, north));
            // Junto a las esquinas sur, la cabeza queda más cerca de la cámara que los pies.
            float headDepth = (height - 1.6f) * Mathf.Sin(angle) + (look.z - z) * Mathf.Cos(angle);
            float halfWidth = Mathf.Min(height * widthFactor, headDepth * Mathf.Tan(half) * cam.aspect);
            float travel = Mathf.Max(0f, floor.extents.x - halfWidth);
            float x = Mathf.Clamp(look.x, floor.center.x - travel, floor.center.x + travel);
            transform.SetPositionAndRotation(new Vector3(x, floor.max.y + height, z), Quaternion.Euler(tilt, 0f, 0f));
        }

        private void Apply(Vector3 point)
        {
            var center = point + offset;
            var rotation = Quaternion.Euler(pitch, 0f, 0f);
            transform.SetPositionAndRotation(center - rotation * Vector3.forward * distance, rotation);
        }

        /// <summary>Lo usan las herramientas de editor (tutorial: cámara más cenital que sigue al jugador).</summary>
        public void SetUp(float cameraPitch, float width, bool follow, bool hideSideWall)
        {
            pitch = cameraPitch;
            visibleWidth = width;
            followPlayer = follow;
            hideCameraSideWall = hideSideWall;
        }
    }
}
