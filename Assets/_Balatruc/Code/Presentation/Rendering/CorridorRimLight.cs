using Balatruc.Map;
using UnityEngine;

namespace Balatruc.Presentation.Rendering
{
    /// <summary>
    /// Contraluz de los pasillos: direccional suave y sin sombras que separa al personaje del fondo en la vista lateral.
    /// Se enciende solo mientras CorridorCamera encuadra un pasillo; en las salas queda apagada.
    /// </summary>
    [RequireComponent(typeof(Light))]
    [DisallowMultipleComponent]
    public sealed class CorridorRimLight : MonoBehaviour
    {
        [SerializeField] private CorridorCamera corridorCamera;

        private Light rim;

        private void Awake()
        {
            rim = GetComponent<Light>();
            rim.enabled = false;
        }

        private void LateUpdate()
        {
            bool on = corridorCamera != null && corridorCamera.IsActive;
            if (rim.enabled != on) rim.enabled = on;
        }

        /// <summary>Lo usan las herramientas de editor.</summary>
        public void SetUp(CorridorCamera camera) => corridorCamera = camera;
    }
}
