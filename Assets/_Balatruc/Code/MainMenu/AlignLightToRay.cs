using UnityEngine;

namespace Balatruc.MainMenu
{
    // Va en la Directional Light. Orienta la luz en la misma direccion que el rayo dibujado (ray_lowpoly).
    // Uso: menu ⋮ del componente > "Alinear luz con el rayo".
    [RequireComponent(typeof(Light))]
    public class AlignLightToRay : MonoBehaviour
    {
        [Tooltip("Arrastra aqui ray_lowpoly desde la Hierarchy")]
        [SerializeField] private MeshFilter ray;

        // El rayo va de la ventana (vertices altos) al suelo (vertices bajos).
        [ContextMenu("Alinear luz con el rayo")]
        private void Align()
        {
            if (ray == null || ray.sharedMesh == null)
            {
                Debug.LogWarning("AlignLightToRay: asigna el MeshFilter del rayo.", this);
                return;
            }

            Vector3[] verts = ray.sharedMesh.vertices;
            Vector3[] world = new Vector3[verts.Length];
            for (int i = 0; i < verts.Length; i++)
                world[i] = ray.transform.TransformPoint(verts[i]);

            System.Array.Sort(world, (a, b) => b.y.CompareTo(a.y));

            int half = world.Length / 2;
            Vector3 top = Vector3.zero, bottom = Vector3.zero;
            for (int i = 0; i < half; i++) top += world[i];
            for (int i = half; i < world.Length; i++) bottom += world[i];
            top /= half;
            bottom /= world.Length - half;

#if UNITY_EDITOR
            UnityEditor.Undo.RecordObject(transform, "Alinear luz con el rayo");
#endif
            transform.rotation = Quaternion.LookRotation((bottom - top).normalized);
        }
    }
}
