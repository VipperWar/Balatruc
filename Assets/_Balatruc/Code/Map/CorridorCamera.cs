using Balatruc.Deck;
using UnityEngine;

namespace Balatruc.Map
{
    /// <summary>
    /// Cámara de pasillo (modo salas y pasillos): casi lateral, inclinada solo 5° en X, que sigue al jugador
    /// en X sin salirse del pasillo. Va en la misma cámara que RoomCamera: al volver a una sala, RoomCamera.Frame
    /// recoloca la cámara con su propia inclinación (20°), así que las salas no cambian.
    /// Yaw siempre 0: ChibiController orienta las teclas según el yaw, y así A/D recorre el pasillo.
    /// En perspectiva (como Hollow Knight) el paralaje sale solo de la profundidad de cada capa: lo lejano se mueve
    /// menos y se ve más pequeño. La distancia se calcula para ver visibleWidth en el plano del pasillo, y el zoom de
    /// la rueda aleja la cámara sin cambiar el ángulo de visión (acercar no: lo impide el marco de nubes de delante).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CorridorCamera : MonoBehaviour
    {
        [Tooltip("Rotación de la cámara en X en los pasillos (grados). Las salas usan la de RoomCamera.")]
        [SerializeField, Range(0f, 90f)] private float pitch = 5f;

        [Tooltip("Solo en ortográfica: distancia hacia atrás desde el foco (solo afecta al recorte). En perspectiva " +
                 "se calcula con el ángulo de visión y el ancho visible.")]
        [SerializeField, Min(1f)] private float distance = 30f;

        [Tooltip("Desactivado: perspectiva, con paralaje real según la profundidad de cada capa.")]
        [SerializeField] private bool orthographic = true;

        [Tooltip("Solo en perspectiva: ángulo de visión vertical (grados). Menos = más plano y menos paralaje; " +
                 "más = más paralaje, pero se deforma más el borde.")]
        [SerializeField, Range(5f, 60f)] private float fieldOfView = 22f;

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

        /// <summary>
        /// Cuánto se ha movido la cámara por el zoom de la rueda respecto a su sitio sin zoom (solo en perspectiva; en
        /// ortográfica, cero). Lo usa CorridorZoomFollow para que los planos de delante guarden su encuadre.
        /// </summary>
        public Vector3 ZoomOffset { get; private set; }

        /// <summary>
        /// Encuadre sin zoom, en perspectiva: dónde está la cámara respecto al foco del pasillo, su giro, la tangente de
        /// medio ángulo vertical y la proporción de la pantalla. Lo usan las nubes y los objetos de delante del puente
        /// para colocarse en pantalla. False en ortográfica.
        /// </summary>
        public bool TryGetDefaultView(out Vector3 eyeFromFocus, out Quaternion rotation, out float tanHalfFov, out float aspect)
        {
            if (cam == null) cam = GetComponent<Camera>();
            rotation = Quaternion.Euler(pitch, 0f, 0f);
            aspect = cam != null ? Mathf.Max(0.01f, cam.aspect) : 16f / 9f;
            tanHalfFov = Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad);
            eyeFromFocus = offset - rotation * Vector3.forward * (visibleWidth / aspect * 0.5f / tanHalfFov);
            return !orthographic;
        }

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
            if (cam != null) cam.transparencySortMode = TransparencySortMode.Default;
        }

        private void LateUpdate()
        {
            if (DeckManagementLauncher.IsActive || Balatruc.Rewards.RewardSceneLauncher.IsActive) return;
            if (corridor == null) return;
            if (target != null)
            {
                float goal = ClampX(target.position.x);
                x = smoothing <= 0f ? goal : Mathf.Lerp(x, goal, 1f - Mathf.Exp(-smoothing * Time.deltaTime));
            }
            Apply();
        }

        // Mitad del alto visible en el plano del pasillo, con el zoom de la rueda: el Size en ortográfica.
        private float halfHeight;

        // Mitad del ancho que se ve de verdad (en el plano del pasillo): con el zoom puede ser más o menos que visibleWidth.
        private float HalfWidth => halfHeight > 0f && cam != null ? halfHeight * cam.aspect : visibleWidth * 0.5f;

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

            // Size de siempre, con el zoom de la rueda (CameraZoom) aplicado. En perspectiva es el medio alto que se ve
            // en el plano del foco.
            if (zoom == null) zoom = CameraZoom.On(gameObject);
            float baseHalfHeight = visibleWidth / Mathf.Max(0.01f, cam.aspect) * 0.5f;
            halfHeight = zoom.Resolve(baseHalfHeight);
            // En perspectiva solo se aleja: al acercarse, el puente baja en pantalla y lo taparía el marco de nubes de
            // delante (que casi guarda su sitio en pantalla, CorridorZoomFollow). En las salas el zoom sigue igual.
            if (!orthographic) halfHeight = Mathf.Max(halfHeight, baseHalfHeight);

            cam.orthographic = orthographic;
            // Transparentes ordenados por profundidad a lo largo de la vista, no por distancia en línea recta: la
            // cámara recorre el pasillo de lado y, con la distancia, dos nubes solapadas cambiaban de orden al pasar
            // (parecía z-fighting). En ortográfica ya es así.
            cam.transparencySortMode = TransparencySortMode.Orthographic;
            float back = distance;
            if (orthographic)
            {
                cam.orthographicSize = halfHeight;
                ZoomOffset = Vector3.zero;
            }
            else
            {
                cam.fieldOfView = fieldOfView;
                float tan = Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad);
                back = halfHeight / tan;
                ZoomOffset = -(rotation * Vector3.forward) * (back - baseHalfHeight / tan);
            }
            transform.SetPositionAndRotation(center - rotation * Vector3.forward * back, rotation);
        }
    }
}
