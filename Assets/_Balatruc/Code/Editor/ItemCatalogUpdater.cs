using System.IO;
using System.Linq;
using Balatruc.Data;
using UnityEditor;
using UnityEngine;

namespace Balatruc.EditorTools
{
    /// <summary>
    /// Mantiene Resources/ItemCatalog.asset con todos los objetos (ItemDefinition): lo crea si falta y lo
    /// actualiza cuando se crea, mueve o borra un asset. Solo escribe si la lista ha cambiado.
    /// </summary>
    public sealed class ItemCatalogUpdater : AssetPostprocessor
    {
        private const string CatalogPath = "Assets/_Balatruc/Resources/" + ItemCatalog.ResourcePath + ".asset";
        private static bool queued;

        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            bool touchesAssets = imported.Concat(deleted).Concat(moved)
                .Any(path => path.EndsWith(".asset") && path != CatalogPath);
            if (touchesAssets) QueueRefresh(); // fuera de la importación: crear o guardar assets dentro no es seguro
        }

        // También tras cada recompilación: así el catálogo existe aunque no se haya tocado ningún asset.
        [InitializeOnLoadMethod]
        private static void QueueRefresh()
        {
            if (queued) return;
            queued = true;
            EditorApplication.delayCall += () =>
            {
                queued = false;
                Refresh(log: false);
            };
        }

        [MenuItem("Balatruc/Objetos/Actualizar catálogo")]
        private static void RefreshFromMenu() => Refresh(log: true);

        private static void Refresh(bool log)
        {
            var items = AssetDatabase.FindAssets("t:" + nameof(ItemDefinition))
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(path => path)
                .Select(AssetDatabase.LoadAssetAtPath<ItemDefinition>)
                .Where(item => item != null)
                .ToList();

            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>(CatalogPath);
            if (catalog == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(CatalogPath));
                catalog = ScriptableObject.CreateInstance<ItemCatalog>();
                catalog.SetItems(items);
                AssetDatabase.CreateAsset(catalog, CatalogPath);
                Debug.Log($"[Objetos] Catálogo creado en {CatalogPath} con {items.Count} objeto(s).", catalog);
                return;
            }

            if (catalog.Items.SequenceEqual(items))
            {
                if (log) Debug.Log($"[Objetos] El catálogo ya estaba al día ({items.Count} objeto(s)).", catalog);
                return;
            }

            catalog.SetItems(items);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssetIfDirty(catalog);
            Debug.Log($"[Objetos] Catálogo actualizado: {items.Count} objeto(s).", catalog);
        }
    }
}
