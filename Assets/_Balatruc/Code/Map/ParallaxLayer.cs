using UnityEngine;
using UnityEngine.Rendering;

namespace Balatruc.Map
{
    /// <summary>
    /// Capa de fondo del pasillo que se desplaza con la cámara para dar profundidad (estilo Hollow Knight).
    /// Con cámara ortográfica no hay paralaje real, así que se simula: la capa avanza en X una fracción
    /// del movimiento de la cámara respecto al centro del pasillo.
    /// 0 = quieta, pegada al pasillo · 1 = se mueve con la cámara (como si estuviera infinitamente lejos) ·
    /// negativo = primer plano, por delante del pasillo (se desplaza más que él, en sentido contrario a la cámara).
    /// Se ejecuta después de CorridorCamera.
    /// Ni proyecta ni recibe sombras: es fondo, y la sombra de una capa sobre otra delataría que son planos.
    /// Con cámara de perspectiva no hace nada (la capa se queda en su sitio): la profundidad real ya da el paralaje,
    /// y sumarle este lo duplicaría.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class ParallaxLayer : MonoBehaviour
    {
        [SerializeField, Range(-1f, 1f)] private float factor = 0.5f;

        private Vector3 basePosition;
        private Transform anchor;
        private Camera cam;

        public float Factor => factor;

        private void Awake()
        {
            basePosition = transform.localPosition;
            var corridor = GetComponentInParent<CorridorController>();
            anchor = corridor != null ? corridor.transform : transform.parent;

            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }

        private void LateUpdate()
        {
            if (cam == null) cam = Camera.main;
            if (cam == null || anchor == null) return;
            if (!cam.orthographic)
            {
                transform.localPosition = basePosition;
                return;
            }

            float offset = cam.transform.position.x - anchor.position.x;
            transform.localPosition = basePosition + Vector3.right * offset * factor;
        }

        /// <summary>Lo usan las herramientas de editor al montar un prefab de pasillo.</summary>
        public void SetUp(float layerFactor) => factor = layerFactor;
    }
}
