using UnityEngine;

namespace Balatruc.Tutorial
{
    /// <summary>
    /// Marco de nubes pegado a la cámara de pasillo: sus hijas están colocadas en el espacio de la cámara, así que
    /// ocupan siempre los mismos bordes de la pantalla, también al andar y con el zoom de la rueda.
    /// Lo crea DreamCloudField. Se ejecuta después de CorridorCamera y de CorridorZoomFollow, que mueve a su padre.
    /// </summary>
    [DefaultExecutionOrder(110)]
    public sealed class DreamCloudFrame : MonoBehaviour
    {
        private Balatruc.Map.CorridorCamera corridorCamera;

        private void LateUpdate()
        {
            if (corridorCamera == null)
            {
                var cam = Camera.main;
                if (cam == null || !cam.TryGetComponent(out corridorCamera)) return;
            }
            if (!corridorCamera.IsActive) return;
            var view = corridorCamera.transform;
            transform.SetPositionAndRotation(view.position, view.rotation);
        }
    }
}
