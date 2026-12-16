using System;
using System.Linq;
using System.Text;
using Balatruc.MainMenu;
using Balatruc.Presentation.Vfx;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace Balatruc.EditorTools
{
    /// <summary>
    /// Balatruc > Menú > Montar créditos (persiana) y salir (cama):
    ///   · Prefab MainMenu_Room: la persiana (shutter_lowpoly) pasa a ser interactuable («Créditos»), con su
    ///     MeshCollider y el mismo contorno que el portátil. La cama son 7 piezas sueltas del FBX que Unity no deja
    ///     emparentar (el prefab es una variante del modelo), así que se agrupan sin moverlas: un objeto «Bed» con
    ///     ObjectParts (las piezas), InteractableObject («Salir») y ObjectOutline, y un MeshCollider en cada pieza.
    ///     Las piezas no se mueven: ni la cinemática (BedSeatPoint es hijo de NewRunCinematic, no de la cama) ni la
    ///     luz horneada cambian.
    ///   · Todos los objetos del menú: el contorno dorado de serie pasa a un crema suave. Las piezas de la cama dejan de ser
    ///     Batching Static, para que pueda crecer un poco con el ratón encima; siguen contando para la luz horneada.
    ///   · Escena MainMenu: enlaza el On Click de la persiana a MainMenuController.OpenCredits y el de la cama a
    ///     MainMenuController.QuitGame.
    /// Se puede repetir: no duplica nada ni pisa los textos o colores que ya se hayan cambiado a mano.
    /// También lo hace «Montar habitación nueva y cinemática en MainMenu», así que rehacer el prefab no lo pierde.
    /// </summary>
    public static class MainMenuCreditsExitSetup
    {
        private const string Title = "Créditos y salir";
        private const string PrefabPath = "Assets/_Balatruc/Prefabs/Rooms/MainMenu_Room.prefab";
        private const string ScenePath = "Assets/_Balatruc/Scenes/MainMenu.unity";

        public const string BedName = "Bed";
        public const string ShutterName = "shutter_lowpoly";

        /// <summary>Piezas del FBX que forman la cama: estructura, colchón, manta y cojines.</summary>
        public static readonly string[] BedParts =
        {
            "bed_lowpoly", "mattress_lowpoly", "blanket_lowpoly",
            "pillow_01_lowpoly", "pillow_02_lowpoly", "pillow_03_lowpoly", "pillow_big_lowpoly"
        };

        // De este objeto se copia el aspecto del contorno, para que todos los del menú se vean igual.
        private const string OutlineReference = "laptop_lowpoly";

        private static readonly Color DefaultOutline = new Color(1f, 0.83f, 0.35f), SoftOutline = new Color(0.93f, 0.86f, 0.7f);

        [MenuItem("Balatruc/Menú/Montar créditos (persiana) y salir (cama)")]
        public static void RunFromMenu()
        {
            var dirty = Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt)
                .Where(s => s.isLoaded && s.isDirty && s.path != ScenePath).ToArray();
            if (dirty.Length > 0 && !EditorSceneManager.SaveModifiedScenesIfUserWantsTo(dirty)) return;
            EditorUtility.DisplayDialog(Title, Run(), "Vale");
        }

        /// <summary>Monta el prefab y enlaza la escena sin preguntar. Guarda el prefab y la escena MainMenu.</summary>
        public static string Run()
        {
            var log = new StringBuilder();
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null) return $"No encuentro {PrefabPath}.";

            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                if (ConfigurePrefab(root, log)) PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                else log.AppendLine("Prefab: ya estaba montado.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            var scene = SceneManager.GetSceneByPath(ScenePath);
            bool openedHere = !scene.isLoaded;
            if (openedHere) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                var roots = scene.GetRootGameObjects();
                var controller = roots.SelectMany(r => r.GetComponentsInChildren<MainMenuController>(true)).FirstOrDefault();
                var room = roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject)
                    .FirstOrDefault(g => PrefabUtility.IsOutermostPrefabInstanceRoot(g) &&
                                         PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(g) == PrefabPath);
                if (controller == null || room == null)
                {
                    log.AppendLine($"⚠ En {ScenePath} falta el MainMenuController o la habitación: no enlazo los On Click.");
                }
                else if (WireScene(room, controller, log))
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                    log.AppendLine("Escena MainMenu guardada.");
                }
                else
                {
                    log.AppendLine("Escena: los On Click ya estaban enlazados.");
                }
            }
            finally
            {
                if (openedHere) EditorSceneManager.CloseScene(scene, true);
            }

            Debug.Log("[MainMenuCreditsExitSetup]\n" + log);
            return log.ToString();
        }

        /// <summary>Persiana interactuable y grupo de la cama en el prefab (abierto con LoadPrefabContents). true si cambió algo.</summary>
        public static bool ConfigurePrefab(GameObject root, StringBuilder log)
        {
            bool changed = false;
            var reference = Find(root.transform, OutlineReference)?.GetComponent<ObjectOutline>();

            GameObject shutter = Find(root.transform, ShutterName);
            if (shutter == null) log.AppendLine($"⚠ No encuentro {ShutterName}: no hay créditos.");
            else
            {
                changed |= EnsureMeshCollider(shutter);
                changed |= MakeInteractable(shutter, "Créditos", "menu.item.credits", reference);
            }

            var parts = BedParts.Select(n => Find(root.transform, n)).Where(p => p != null).ToArray();
            var missing = BedParts.Where(n => Find(root.transform, n) == null).ToArray();
            if (missing.Length > 0) log.AppendLine($"⚠ Piezas de la cama que no encuentro: {string.Join(", ", missing)}.");
            if (parts.Length == 0) return changed;

            Transform bed = root.transform.Find(BedName);
            if (bed == null)
            {
                // Vacío, en el centro de la cama: solo para verlo y seleccionarlo; las piezas se quedan donde están.
                var go = new GameObject(BedName);
                bed = go.transform;
                bed.SetParent(root.transform, false);
                var bounds = parts.Select(p => p.GetComponent<Renderer>()).Where(r => r != null)
                    .Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
                bed.localPosition = root.transform.InverseTransformPoint(bounds.center);
                changed = true;
                log.AppendLine($"Prefab: grupo «{BedName}» creado con {parts.Length} piezas ({string.Join(", ", parts.Select(p => p.name))}).");
            }

            foreach (var part in parts) changed |= EnsureMeshCollider(part);

            // ObjectParts antes que el contorno, para que este ya encuentre las piezas.
            var group = bed.GetComponent<ObjectParts>();
            if (group == null) { group = bed.gameObject.AddComponent<ObjectParts>(); changed = true; }
            if (!group.Parts.SequenceEqual(parts))
            {
                group.SetParts(parts);
                EditorUtility.SetDirty(group);
                changed = true;
            }
            changed |= MakeInteractable(bed.gameObject, "Salir", "menu.item.exit", reference);
            changed |= ClearBatching(parts);
            changed |= SoftenOutlines(root);
            if (changed && shutter != null) log.AppendLine("Prefab: persiana («Créditos») y cama («Salir») interactuables, con collider y contorno.");
            return changed;
        }

        private static bool ClearBatching(GameObject[] parts)
        {
            bool changed = false;
            foreach (var part in parts)
            {
                var flags = GameObjectUtility.GetStaticEditorFlags(part);
                if ((flags & StaticEditorFlags.BatchingStatic) == 0) continue;
                GameObjectUtility.SetStaticEditorFlags(part, flags & ~StaticEditorFlags.BatchingStatic);
                changed = true;
            }
            return changed;
        }

        // Solo cambia el color de serie: si alguien ha elegido otro en el inspector, se respeta.
        private static bool SoftenOutlines(GameObject root)
        {
            bool changed = false;
            foreach (var outline in root.GetComponentsInChildren<ObjectOutline>(true))
            {
                if (outline.Color != DefaultOutline) continue;
                outline.Color = SoftOutline;
                EditorUtility.SetDirty(outline);
                changed = true;
            }
            return changed;
        }

        /// <summary>On Click de la persiana → OpenCredits y de la cama → QuitGame, en la instancia de la escena. true si cambió algo.</summary>
        public static bool WireScene(GameObject room, MainMenuController controller, StringBuilder log)
        {
            bool changed = false;
            changed |= Wire(Find(room.transform, ShutterName), controller, nameof(MainMenuController.OpenCredits), log);
            changed |= Wire(room.transform.Find(BedName)?.gameObject, controller, nameof(MainMenuController.QuitGame), log);
            return changed;
        }

        private static bool Wire(GameObject go, MainMenuController controller, string method, StringBuilder log)
        {
            var interactable = go != null ? go.GetComponent<InteractableObject>() : null;
            if (interactable == null)
            {
                log.AppendLine($"⚠ Falta el InteractableObject de «{(go != null ? go.name : "?")}»: no enlazo {method}.");
                return false;
            }

            var click = interactable.onClick;
            for (int i = 0; i < click.GetPersistentEventCount(); i++)
                if (click.GetPersistentTarget(i) == controller && click.GetPersistentMethodName(i) == method) return false;

            var action = (UnityAction)Delegate.CreateDelegate(typeof(UnityAction), controller, method);
            UnityEventTools.AddVoidPersistentListener(click, action);
            PrefabUtility.RecordPrefabInstancePropertyModifications(interactable);
            log.AppendLine($"Escena: «{go.name}» → MainMenuController.{method}.");
            return true;
        }

        private static bool EnsureMeshCollider(GameObject go)
        {
            if (go.GetComponent<Collider>() != null) return false;
            var collider = go.AddComponent<MeshCollider>();
            collider.sharedMesh = go.GetComponent<MeshFilter>()?.sharedMesh;
            return true;
        }

        // InteractableObject con su texto (tabla UI) y contorno con el aspecto del de referencia. Respeta lo ya puesto.
        private static bool MakeInteractable(GameObject go, string displayName, string labelKey, ObjectOutline reference)
        {
            bool changed = false;
            var interactable = go.GetComponent<InteractableObject>();
            if (interactable == null) { interactable = go.AddComponent<InteractableObject>(); changed = true; }

            var so = new SerializedObject(interactable);
            var name = so.FindProperty("displayName");
            if (string.IsNullOrEmpty(name.stringValue)) { name.stringValue = displayName; changed = true; }
            var key = so.FindProperty("label.m_TableEntryReference.m_Key");
            var keyId = so.FindProperty("label.m_TableEntryReference.m_KeyId");
            if (string.IsNullOrEmpty(key.stringValue) && keyId.longValue == 0)
            {
                so.FindProperty("label.m_TableReference.m_TableCollectionName").stringValue = "UI";
                key.stringValue = labelKey;
                changed = true;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            if (go.GetComponent<ObjectOutline>() == null)
            {
                var outline = go.AddComponent<ObjectOutline>();
                if (reference != null) EditorUtility.CopySerialized(reference, outline);
                changed = true;
            }
            return changed;
        }

        private static GameObject Find(Transform root, string name) =>
            root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name)?.gameObject;
    }
}
