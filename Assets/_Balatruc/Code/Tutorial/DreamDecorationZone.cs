using UnityEngine;

namespace Balatruc.Tutorial
{
    /// <summary>
    /// Volumen local donde se pueden colocar objetos flotantes alrededor de la isla.
    /// El centro y el tamaño se editan por zona y se dibujan en la vista Scene.
    /// </summary>
    public sealed class DreamDecorationZone : MonoBehaviour
    {
        [Tooltip("Centro del volumen respecto al origen de la zona.")]
        [SerializeField] private Vector3 center;

        [Tooltip("Ancho (X), alto (Y) y profundidad (Z) del volumen, en metros.")]
        [SerializeField] private Vector3 size = new Vector3(10f, 4f, 5f);

        [Tooltip("Cantidad de objetos que se intentará colocar en esta zona.")]
        [SerializeField, Min(0)] private int objectCount = 5;

        public Bounds LocalBounds => new Bounds(center, size);
        public int ObjectCount => objectCount;

        private void OnValidate()
        {
            size.x = Mathf.Max(0.1f, size.x);
            size.y = Mathf.Max(0.1f, size.y);
            size.z = Mathf.Max(0.1f, size.z);
        }

        private void OnDrawGizmosSelected()
        {
            var previousMatrix = Gizmos.matrix;
            var previousColor = Gizmos.color;

            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.2f, 0.85f, 1f, 0.12f);
            Gizmos.DrawCube(center, size);
            Gizmos.color = new Color(0.2f, 0.85f, 1f, 1f);
            Gizmos.DrawWireCube(center, size);

            Gizmos.matrix = previousMatrix;
            Gizmos.color = previousColor;
        }
    }
}