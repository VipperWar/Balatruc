using System.Linq;
using Balatruc.MainMenu;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Balatruc.EditorTools
{
    /// <summary>
    /// Balatruc > Menú > Crear prefab de opciones y enlazar en MainMenu:
    ///   1. Crea Prefabs/UI/UI_OptionsPanel.prefab con la UI por defecto de OptionsPanel (editable a mano).
    ///   2. En la escena MainMenu, lo asigna a MainMenuController.optionsPanelPrefab.
    ///   3. Añade MainMenuController.OpenOptions al On Click del objeto «Opciones» de la habitación.
    /// Se puede repetir: no duplica el enlace y pregunta antes de rehacer un prefab que ya existe.
    /// </summary>
    public static class MainMenuOptionsSetup
    {
        private const string PrefabPath = "Assets/_Balatruc/Prefabs/UI/UI_OptionsPanel.prefab";
        private const string ScenePath = "Assets/_Balatruc/Scenes/MainMenu.unity";
        private const string OptionsKey = "menu.item.options";
        private const long OptionsKeyId = 10006; // id de menu.item.options en «UI Shared Data»

        [MenuItem("Balatruc/Menú/Crear prefab de opciones y enlazar en MainMenu")]
        public static void CreateAndLink()
        {
            var prefab = CreateOrLoadPrefab();
            if (prefab == null) return;

            if (!SaveModifiedScenesIfUserWantsTo()) return;

            var scene = SceneManager.GetSceneByPath(ScenePath);
            bool openedHere = !scene.isLoaded;
            if (openedHere) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            try
            {
                if (!Link(scene, prefab, out string report))
                {
                    EditorUtility.DisplayDialog("Opciones del menú", report, "Vale");
                    return;
                }
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log("[MainMenuOptionsSetup] " + report, prefab);
                EditorUtility.DisplayDialog("Opciones del menú", report, "Vale");
            }
            finally
            {
                if (openedHere) EditorSceneManager.CloseScene(scene, true);
            }
        }

        /// <summary>Pregunta si guardar las escenas abiertas con cambios. false si el usuario cancela.</summary>
        private static bool SaveModifiedScenesIfUserWantsTo()
        {
            var dirty = Enumerable.Range(0, SceneManager.sceneCount)
                .Select(SceneManager.GetSceneAt)
                .Where(s => s.isLoaded && s.isDirty)
                .ToArray();
            return dirty.Length == 0 || EditorSceneManager.SaveModifiedScenesIfUserWantsTo(dirty);
        }

        private static OptionsPanel CreateOrLoadPrefab()
        {
            var existing = AssetDatabase.LoadAssetAtPath<OptionsPanel>(PrefabPath);
            if (existing != null)
            {
                int choice = EditorUtility.DisplayDialogComplex("Opciones del menú",
                    $"Ya existe {PrefabPath}.\n¿Rehacerlo (se pierden los cambios hechos a mano) o usar el que hay?",
                    "Usar el existente", "Cancelar", "Rehacerlo");
                if (choice == 0) return existing;
                if (choice == 1) return null;
            }

            var go = new GameObject("UI_OptionsPanel");
            try
            {
                go.AddComponent<OptionsPanel>().BuildDefaultUI(); // en el editor Awake no se ejecuta: la UI se crea aquí
                var saved = PrefabUtility.SaveAsPrefabAsset(go, PrefabPath, out bool ok);
                if (!ok) { Debug.LogError($"[MainMenuOptionsSetup] No se pudo guardar {PrefabPath}."); return null; }
                return saved.GetComponent<OptionsPanel>();
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        private static bool Link(Scene scene, OptionsPanel prefab, out string report)
        {
            var roots = scene.GetRootGameObjects();
            var controller = roots.SelectMany(r => r.GetComponentsInChildren<MainMenuController>(true)).FirstOrDefault();
            if (controller == null)
            {
                report = $"No hay MainMenuController en {ScenePath}.";
                return false;
            }

            var so = new SerializedObject(controller);
            so.FindProperty("optionsPanelPrefab").objectReferenceValue = prefab;
            so.ApplyModifiedProperties();

            var objects = roots.SelectMany(r => r.GetComponentsInChildren<InteractableObject>(true)).ToList();
            var options = objects.FirstOrDefault(IsOptionsObject);
            if (options == null)
            {
                report = "Prefab asignado, pero no encuentro el objeto «Opciones» (InteractableObject con la clave " +
                         $"{OptionsKey}). Objetos: {string.Join(", ", objects.Select(o => o.name))}.";
                return true;
            }

            bool linked = Enumerable.Range(0, options.onClick.GetPersistentEventCount()).Any(i =>
                options.onClick.GetPersistentTarget(i) == controller &&
                options.onClick.GetPersistentMethodName(i) == nameof(MainMenuController.OpenOptions));

            if (!linked)
            {
                Undo.RecordObject(options, "Enlazar opciones");
                UnityEventTools.AddPersistentListener(options.onClick, controller.OpenOptions);
                PrefabUtility.RecordPrefabInstancePropertyModifications(options);
            }

            report = $"Prefab {PrefabPath} asignado a MainMenuController y «{options.name}» → OpenOptions " +
                     (linked ? "(ya estaba enlazado)." : "enlazado.") + " Escena guardada.";
            return true;
        }

        private static bool IsOptionsObject(InteractableObject obj)
        {
            var so = new SerializedObject(obj);
            var keyId = so.FindProperty("label.m_TableEntryReference.m_KeyId");
            var key = so.FindProperty("label.m_TableEntryReference.m_Key");
            var display = so.FindProperty("displayName");
            return (keyId != null && keyId.longValue == OptionsKeyId)
                || (key != null && key.stringValue == OptionsKey)
                || (display != null && display.stringValue == "Opciones");
        }
    }
}
