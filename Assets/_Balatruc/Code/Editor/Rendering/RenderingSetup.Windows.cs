using System.Linq;
using Balatruc.Map;
using UnityEditor;
using UnityEngine;

namespace Balatruc.EditorTools
{
    /// <summary>
    /// Paisajes de las ventanas de las salas. Son tres láminas (Cercano, Medio y Lejano) pegadas al muro por fuera, del
    /// tamaño del muro: desde la cámara de sala asomaban por encima de él y, mirando de lado, dejaban huecos en el marco.
    /// </summary>
    public static partial class RenderingSetup
    {
        private const string RoomsFolder = "Assets/_Balatruc/Prefabs/Rooms/Colegio";

        // Más anchas que la ventana y más bajas que el muro (3,05 m). Con más ancho taparían la puerta de al lado.
        private const float BackdropWidth = 1.25f;
        private const float BackdropHeight = 0.895f;

        // Metros por detrás de la línea del muro, cuya cara exterior está a 0,15. Van casi juntas porque cada una tiene
        // recortada en negro la silueta de la siguiente: separadas, ese recorte se ve.
        private static readonly (string suffix, float depth)[] BackdropLayers =
        {
            ("_Cercano", 0.17f), ("_Medio", 0.175f), ("_Lejano", 0.18f),
        };

        [MenuItem("Balatruc/Rendering/Ajustar paisajes de las ventanas")]
        public static void ConfigureWindowBackdrops()
        {
            if (!CanRun()) return;
            foreach (string path in AssetDatabase.FindAssets("t:Prefab", new[] { RoomsFolder }).Select(AssetDatabase.GUIDToAssetPath))
            {
                // Solo las salas: los pasillos se ven de frente y no tienen este problema.
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!prefab.GetComponent<RoomController>() || FitBackdrops(prefab, apply: false) == 0) continue;

                using var edit = new PrefabUtility.EditPrefabContentsScope(path);
                int changed = FitBackdrops(edit.prefabContentsRoot, apply: true);
                Debug.Log($"[RenderingSetup] {path}: {changed} láminas ajustadas.");
            }
        }

        /// <summary>Cuántas láminas de `root` están fuera de su sitio. Con `apply`, además las ajusta.</summary>
        public static int FitBackdrops(GameObject root, bool apply)
        {
            int wrong = 0;
            foreach (var layer in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var parent = layer.transform.parent;
                if (parent == null || !parent.name.StartsWith("Fondo_")) continue;
                foreach (var (suffix, depth) in BackdropLayers)
                {
                    if (!layer.name.EndsWith(suffix)) continue;
                    // En la malla, X es el ancho, Z el alto (desde el suelo) e Y la distancia al muro.
                    var scale = new Vector3(BackdropWidth, 1f, BackdropHeight);
                    var position = new Vector3(0f, depth - layer.sharedMesh.bounds.center.y, 0f);
                    if (layer.transform.localScale == scale && layer.transform.localPosition == position) continue;
                    wrong++;
                    if (!apply) continue;
                    layer.transform.localScale = scale;
                    layer.transform.localPosition = position;
                }
            }
            return wrong;
        }
    }
}
