using UnityEngine;

namespace Balatruc.Map
{
    /// <summary>
    /// Cámara fija por sala (como en Isaac): al entrar en una sala salta a encuadrarla entera.
    /// Casi ortogonal: proyección ortográfica e inclinada 20° en X, mirando hacia +Z (North al fondo).
    /// Oculta la pared South de la sala (la que quedaría entre la cámara y el jugador).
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

        [Tooltip("Ocultar la pared del lado de la cámara (South). Sigue proyectando sombra y chocando.")]
        [SerializeField] private bool hideCameraSideWall = true;

        private Camera cam;

        private void Awake() => cam = GetComponent<Camera>();

        public void Frame(RoomController room, Vector2 cellSize)
        {
            if (cam == null) cam = GetComponent<Camera>();

            room.SetCameraSideVisible(!hideCameraSideWall);

            var center = room.CameraFocus.position + offset;
            var rotation = Quaternion.Euler(pitch, 0f, 0f);
            transform.SetPositionAndRotation(center - rotation * Vector3.forward * distance, rotation);

            cam.orthographic = orthographic;
            if (orthographic)
            {
                float width = (visibleWidth > 0f ? visibleWidth : cellSize.x) * margin;
                cam.orthographicSize = width / Mathf.Max(0.01f, cam.aspect) * 0.5f;
            }
        }
    }
}
