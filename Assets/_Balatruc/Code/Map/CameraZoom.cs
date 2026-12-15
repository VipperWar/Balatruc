using Balatruc.Deck;
using Balatruc.Run;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Balatruc.Map
{
    /// <summary>
    /// Zoom de la cámara de exploración con la rueda del ratón. Va en la misma cámara que RoomCamera y CorridorCamera,
    /// que calculan su Size de siempre y lo pasan por Resolve: aquí se le suma lo que el jugador haya acercado o alejado,
    /// sin pasar nunca de maxSize (como mucho 6,5) ni bajar de minSize. El mismo zoom vale para salas y pasillos.
    /// Si no está en la cámara, la añade la primera cámara que lo pide (On). No hace nada con el juego en pausa.
    /// Se activa en Opciones (GameplaySettings.WheelZoom, desactivado por defecto); al desactivarlo vuelve al Size normal.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CameraZoom : MonoBehaviour
    {
        [Tooltip("Size ortográfico mínimo (lo más cerca que se puede acercar).")]
        [SerializeField, Min(0.5f)] private float minSize = 3f;

        [Tooltip("Size ortográfico máximo (lo más lejos que se puede alejar).")]
        [SerializeField, Min(0.5f)] private float maxSize = 6.5f;

        [Tooltip("Cuánto cambia el Size con cada paso de la rueda.")]
        [SerializeField, Min(0.01f)] private float step = 0.4f;

        [Tooltip("Suavizado del zoom (0 = sin suavizar).")]
        [SerializeField, Range(0f, 30f)] private float smoothing = 10f;

        private float targetOffset;
        private float offset;
        private float lastBase = -1f;

        /// <summary>El CameraZoom de la cámara; lo añade si falta.</summary>
        public static CameraZoom On(GameObject cameraObject)
        {
            var zoom = cameraObject.GetComponent<CameraZoom>();
            return zoom != null ? zoom : cameraObject.AddComponent<CameraZoom>();
        }

        private void Update()
        {
            if (DeckManagementLauncher.IsActive || Balatruc.Rewards.RewardSceneLauncher.IsActive) return;
            if (!GameplaySettings.WheelZoom) targetOffset = 0f;
            else if (Time.timeScale > 0f && Mouse.current != null)
            {
                // Rueda hacia delante = acercar. Solo el signo: cada paso mueve lo mismo en cualquier ratón.
                float scroll = Mouse.current.scroll.ReadValue().y;
                if (scroll != 0f) targetOffset -= Mathf.Sign(scroll) * step;
            }
            if (GameplaySettings.WheelZoom && lastBase > 0f) targetOffset = ClampOffset(targetOffset, lastBase);

            offset = smoothing <= 0f ? targetOffset
                                     : Mathf.Lerp(offset, targetOffset, 1f - Mathf.Exp(-smoothing * Time.deltaTime));
        }

        /// <summary>Size final a partir del que calcula la cámara (sala o pasillo).</summary>
        public float Resolve(float baseSize)
        {
            lastBase = baseSize;
            // Desactivado: el Size de siempre (sin límites), volviendo suave si se acaba de desactivar.
            if (!GameplaySettings.WheelZoom) return baseSize + offset;
            return Mathf.Clamp(baseSize + offset, Mathf.Min(minSize, maxSize), maxSize);
        }

        // Así no se acumula zoom «de más» al seguir girando la rueda en un tope.
        private float ClampOffset(float value, float baseSize) =>
            Mathf.Clamp(value, Mathf.Min(minSize, maxSize) - baseSize, maxSize - baseSize);
    }
}
