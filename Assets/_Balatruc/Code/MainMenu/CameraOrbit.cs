using Balatruc.Deck;
using UnityEngine;
using Balatruc.Presentation.Hud;
using Unity.Cinemachine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Balatruc.MainMenu
{
    // Va en la CinemachineCamera del menu (CM_Menu): el CinemachineBrain de la Main Camera copia su posicion.
    // Tambien funciona puesto directamente en una Camera sin Cinemachine.
    // Con clic derecho + arrastrar gira la camara alrededor de la habitacion,
    // que en pantalla se ve como si la habitacion rotara (sin mover objetos estaticos).
    // Con la rueda del raton se aleja; la posicion inicial de la camara es el maximo acercamiento.
    // La cinemática de «Nueva expedición» (NewRunCinematic) lo desactiva mientras dura.
    public class CameraOrbit : MonoBehaviour
    {
        [Tooltip("Arrastra aqui isometric_room_unity")]
        [SerializeField] private Transform room;

        [SerializeField] private float sensitivity = 0.25f;
        [SerializeField, Range(1f, 30f)] private float smoothing = 10f;

        // Mas alla de ~60 grados se ve la parte de atras de las paredes.
        [SerializeField, Range(-180f, 0f)] private float minAngle = -60f;
        [SerializeField, Range(0f, 180f)] private float maxAngle = 60f;

        [SerializeField] private bool returnOnRelease;

        [Header("Zoom")]
        [Tooltip("Unidades que se puede alejar desde la posicion inicial. En ortografica se suman al Size")]
        [SerializeField, Min(0f)] private float maxZoomOut = 5f;
        [Tooltip("Unidades por cada paso de la rueda")]
        [SerializeField, Min(0f)] private float zoomStep = 0.5f;

        private Vector3 pivot;
        private Vector3 startOffset;
        private Quaternion startRotation;
        private Camera cam;
        private CinemachineCamera vcam;
        private float startOrthoSize;
        private float targetZoom;
        private float zoom;
        private float targetAngle;
        private float angle;

        void Start()
        {
            if (room == null)
            {
                Debug.LogError("CameraOrbit: falta asignar la habitacion.", this);
                enabled = false;
                return;
            }

            cam = GetComponent<Camera>();
            vcam = GetComponent<CinemachineCamera>();
            if (cam == null && vcam == null)
            {
                Debug.LogError("CameraOrbit: tiene que ir en una CinemachineCamera o en una Camera.", this);
                enabled = false;
                return;
            }

            pivot = RoomCenter();
            startOffset = transform.position - pivot;
            startRotation = transform.rotation;
            startOrthoSize = OrthographicSize;
        }

        void Update()
        {
            if (DeckManagementLauncher.IsActive || Balatruc.Rewards.RewardSceneLauncher.IsActive) return;
            if (Mouse.current == null) return;
            // Con Opciones abierto, el ratón es solo para el panel.
            bool blocked = UiLayers.OptionsOpen;

            if (!blocked && Mouse.current.rightButton.isPressed)
                targetAngle += Mouse.current.delta.ReadValue().x * sensitivity;
            else if (returnOnRelease)
                targetAngle = 0f;

            targetAngle = Mathf.Clamp(targetAngle, minAngle, maxAngle);
            // Rueda hacia atras = alejar. Se usa solo el signo para que cada paso mueva lo mismo en cualquier raton.
            // Con el ratón sobre la interfaz (p. ej., el scroll de Opciones), la rueda es para ella.
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            float scroll = overUi || blocked ? 0f : Mouse.current.scroll.ReadValue().y;
            if (scroll != 0f) targetZoom -= Mathf.Sign(scroll) * zoomStep;
            targetZoom = Mathf.Clamp(targetZoom, 0f, maxZoomOut);

            float t = 1f - Mathf.Exp(-smoothing * Time.deltaTime);
            angle = Mathf.Lerp(angle, targetAngle, t);
            zoom = Mathf.Lerp(zoom, targetZoom, t);

            // En ortografica alejarse no cambia el tamano, asi que se agranda el Size en su lugar
            Vector3 offset = startOffset;
            if (IsOrthographic) OrthographicSize = startOrthoSize + zoom;
            else offset += startOffset.normalized * zoom;

            Quaternion orbit = Quaternion.Euler(0f, angle, 0f);
            transform.position = pivot + orbit * offset;
            transform.rotation = orbit * startRotation;
        }

        // Con Cinemachine la lente es la de la CinemachineCamera (el brain la aplica a la Main Camera).
        private bool IsOrthographic => vcam != null ? vcam.Lens.Orthographic : cam.orthographic;

        private float OrthographicSize
        {
            get => vcam != null ? vcam.Lens.OrthographicSize : cam.orthographicSize;
            set
            {
                if (vcam != null) vcam.Lens.OrthographicSize = value;
                else cam.orthographicSize = value;
            }
        }

        private Vector3 RoomCenter()
        {
            Renderer[] renderers = room.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return room.position;

            Bounds bounds = renderers[0].bounds;
            foreach (Renderer r in renderers) bounds.Encapsulate(r.bounds);
            return bounds.center;
        }
    }
}
