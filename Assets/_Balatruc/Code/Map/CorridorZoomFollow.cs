using UnityEngine;

namespace Balatruc.Map
{
    /// <summary>
    /// Planos de delante del puente (nubes del marco, objetos cercanos): con el zoom de la rueda acompañan a la cámara
    /// en Y y Z solo en parte (follow). Al alejar se van quedando atrás, como objetos de verdad, pero sin llegar a tapar
    /// el puente. En X no se mueven: el paralaje al andar sale de su profundidad. Solo hace algo con CorridorCamera en
    /// perspectiva (allí el zoom solo aleja).
    /// Se ejecuta después de CorridorCamera.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class CorridorZoomFollow : MonoBehaviour
    {
        [Tooltip("Cuánto acompañan a la cámara al alejar: 1 = pegados a ella (no cambian en pantalla), 0 = quietos " +
                 "en su sitio. Con 0,5, al alejar del todo el marco pasa de 7 a unos 12 m de la cámara y su borde queda " +
                 "justo por debajo del puente; con 0 llegaría a taparlo.")]
        [SerializeField, Range(0f, 1f)] private float follow = 0.5f;

        private Vector3 basePosition;
        private CorridorCamera corridorCamera;

        private void Awake() => basePosition = transform.localPosition;

        private void OnDisable() => transform.localPosition = basePosition;

        private void LateUpdate()
        {
            if (corridorCamera == null)
            {
                var cam = Camera.main;
                if (cam == null) return;
                corridorCamera = cam.GetComponent<CorridorCamera>();
                if (corridorCamera == null) return;
            }

            var offset = corridorCamera.IsActive ? corridorCamera.ZoomOffset * follow : Vector3.zero;
            offset.x = 0f;
            var parentOffset = transform.parent != null ? transform.parent.InverseTransformVector(offset) : offset;
            transform.localPosition = basePosition + parentOffset;
        }
    }
}
