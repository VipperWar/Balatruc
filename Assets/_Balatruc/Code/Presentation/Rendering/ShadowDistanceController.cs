using Balatruc.Map;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Balatruc.Presentation.Rendering
{
    /// <summary>
    /// Distancia de sombras de la cámara de exploración, según el espacio. El mapa de sombras se reparte por toda la
    /// distancia: cuanto más justa, más nítidas. En las salas es fija; en los pasillos, donde la cámara puede estar a
    /// 9 m o a 35, se calcula con el encuadre de cada fotograma (zoom y forma de la pantalla incluidos).
    /// Solo cambia el valor del URP Asset mientras se dibuja esta cámara y lo devuelve al acabar: el asset no se queda
    /// modificado y vale para cualquier nivel de calidad. Las demás cámaras usan la distancia del asset.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    [DisallowMultipleComponent]
    public sealed class ShadowDistanceController : MonoBehaviour
    {
        // Margen sobre el punto visible más lejano: URP desvanece las sombras en el último 10 % de la distancia.
        private const float Margin = 1.1f;

        // Se redondea hacia arriba a múltiplos de esto para que las sombras no tiemblen al hacer zoom.
        private const float Step = 5f;

        [Tooltip("Distancia en las salas (metros): hasta el punto visible más lejano con el zoom al máximo, más un 10 %.")]
        [SerializeField, Min(1f)] private float roomDistance = 42f;

        [Tooltip("Pasillos: metros por detrás de la línea por la que se anda en los que tiene que haber sombras.")]
        [SerializeField, Min(0f)] private float corridorDepth = 8f;

        [Tooltip("Pasillos: distancia máxima.")]
        [SerializeField, Min(1f)] private float corridorMax = 60f;

        private Camera cam;
        private CorridorCamera corridorCamera;
        private UniversalRenderPipelineAsset changedAsset;
        private float assetDistance;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            corridorCamera = GetComponent<CorridorCamera>();
        }

        private void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
            RenderPipelineManager.endCameraRendering += OnEndCamera;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
            RenderPipelineManager.endCameraRendering -= OnEndCamera;
            Restore();
        }

        private void OnBeginCamera(ScriptableRenderContext context, Camera rendered)
        {
            if (rendered != cam) return;
            Restore(); // por si el fotograma anterior se cortó a medias
            var asset = UniversalRenderPipeline.asset;
            if (asset == null) return;

            changedAsset = asset;
            assetDistance = asset.shadowDistance;
            asset.shadowDistance = CurrentDistance();
        }

        private void OnEndCamera(ScriptableRenderContext context, Camera rendered)
        {
            if (rendered == cam) Restore();
        }

        private void Restore()
        {
            if (changedAsset != null) changedAsset.shadowDistance = assetDistance;
            changedAsset = null;
        }

        /// <summary>Distancia que corresponde al espacio y al encuadre de ahora.</summary>
        public float CurrentDistance()
        {
            var corridor = corridorCamera != null ? corridorCamera.Corridor : null;
            return corridor == null ? roomDistance : CorridorDistance(cam, corridor.CameraFocus.position.z + corridorDepth, corridorMax);
        }

        /// <summary>
        /// Distancia de la cámara al punto más lejano que se ve en el plano z = farZ (una esquina de la pantalla), con el
        /// margen y redondeada.
        /// </summary>
        public static float CorridorDistance(Camera cam, float farZ, float max)
        {
            var eye = cam.transform.position;
            float farthest = 0f;
            for (int i = 0; i < 4; i++)
            {
                var ray = cam.ViewportPointToRay(new Vector3(i & 1, i >> 1, 0f));
                if (ray.direction.z <= 0.01f) return max;
                var point = ray.GetPoint(Mathf.Max(0f, (farZ - ray.origin.z) / ray.direction.z));
                farthest = Mathf.Max(farthest, Vector3.Distance(eye, point));
            }
            return Mathf.Min(max, Mathf.Ceil(farthest * Margin / Step) * Step);
        }

        /// <summary>Lo usan las herramientas de editor.</summary>
        public void SetUp(float distanceInRooms) => roomDistance = distanceInRooms;
    }
}
