using Balatruc.Deck;
using UnityEngine;

namespace Balatruc.Map
{
    /// <summary>
    /// Cámara de pasillo (modo salas y pasillos): casi lateral, inclinada solo 5° en X, que sigue al jugador
    /// en X sin salirse del pasillo. Va en la misma cámara que RoomCamera: al volver a una sala, RoomCamera.Frame
    /// recoloca la cámara con su propia inclinación (20°), así que las salas no cambian.
    /// Yaw siempre 0: ChibiController orienta las teclas según el yaw, y así A/D recorre el pasillo.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CorridorCamera : MonoBehaviour
    {
        [Tooltip("Rotación de la cámara en X en los pasillos (grados). Las salas usan la de RoomCamera.")]
        [SerializeField, Range(0f, 90f)] private float pitch = 5f;

        [Tooltip("Distancia hacia atrás desde el foco. En ortográfica solo afecta al recorte.")]
        [SerializeField, Min(1f)] private float distance = 30f;

        [SerializeField] private bool orthographic = true;

        [Tooltip("Ancho visible en metros.")]
        [SerializeField, Min(2f)] private float visibleWidth = 16f;

        [Tooltip("Desplazamiento del punto de mira respecto al foco del pasillo.")]
        [SerializeField] private Vector3 offset = new Vector3(0f, 1.5f, 0f);

        [Tooltip("Suavizado del seguimiento (0 = sin suavizar).")]
        [SerializeField, Range(0f, 30f)] private float smoothing = 8f;

        private Camera cam;
        private CameraZoom zoom;
        private CorridorController corridor;
        private Transform target;
        private float x;

        public bool IsActive => corridor != null;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            zoom = CameraZoom.On(gameObject);
        }

        /// <summary>Empieza a encuadrar el pasillo siguiendo a `follow` (puede ser null: se queda en el centro).</summary>
        public void Begin(CorridorController corridorToFrame, Transform follow)
        {
            corridor = corridorToFrame;
            target = follow;
            x = ClampX(target != null ? target.position.x : corridor.transform.position.x);
            Apply();
        }

        public void End()
        {
            corridor = null;
            target = null;
        }

        private void LateUpdate()
        {
            if (DeckManagementLauncher.IsActive) return;
            if (corridor == null) return;
            if (target != null)
            {
                float goal = ClampX(target.position.x);
                x = smoothing <= 0f ? goal : Mathf.Lerp(x, goal, 1f - Mathf.Exp(-smoothing * Time.deltaTime));
            }
            Apply();
        }

        // Mitad del ancho que se ve de verdad: con el zoom de la rueda puede ser más o menos que visibleWidth.
        private float HalfWidth => cam != null && cam.orthographic ? cam.orthographicSize * cam.aspect : visibleWidth * 0.5f;

        // Si el pasillo es más corto que la vista, la cámara se queda en el centro.
        private float ClampX(float worldX)
        {
            float min = corridor.MinX + HalfWidth, max = corridor.MaxX - HalfWidth;
            return min > max ? corridor.transform.position.x : Mathf.Clamp(worldX, min, max);
        }

        private void Apply()
        {
            if (cam == null) cam = GetComponent<Camera>();

            var focus = corridor.CameraFocus.position;
            var center = new Vector3(x, focus.y, focus.z) + offset;
            var rotation = Quaternion.Euler(pitch, 0f, 0f);
            transform.SetPositionAndRotation(center - rotation * Vector3.forward * distance, rotation);

            cam.orthographic = orthographic;
            if (orthographic)
            {
                if (zoom == null) zoom = CameraZoom.On(gameObject);
                // Size de siempre, con el zoom de la rueda (CameraZoom) aplicado.
                cam.orthographicSize = zoom.Resolve(visibleWidth / Mathf.Max(0.01f, cam.aspect) * 0.5f);
            }
        }
    }
}
