using UnityEngine;

namespace Balatruc.Presentation.Vfx
{
    /// <summary>Ilustración de pie en el mundo: gira sobre su eje vertical para mirar siempre a la cámara.</summary>
    public sealed class Billboard : MonoBehaviour
    {
        private void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null) return;
            var forward = cam.transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(forward);
        }
    }
}
