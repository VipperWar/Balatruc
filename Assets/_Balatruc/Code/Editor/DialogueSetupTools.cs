using System.Collections.Generic;
using System.IO;
using Balatruc.Data;
using Balatruc.Dialogue;
using UnityEditor;
using UnityEngine;

namespace Balatruc.EditorTools
{
    /// <summary>
    /// Herramientas de editor para el sistema de diálogos de Balatruc (Menú: Balatruc > Diálogos):
    ///   · Crea/actualiza los 7 NpcDefinition editables en Content/Npcs/, las 6 conversaciones en Content/Dialogues/
    ///     y el catálogo en Resources/DialogueCatalog.asset, vinculando los retratos PNG automáticamente.
    ///   · Convierte Content_Event.prefab en un evento interactuable con bloques NPC provisionales.
    ///   · Valida todos los grafos de diálogo del proyecto buscando enlaces rotos o nodos vacíos.
    /// </summary>
    public static class DialogueSetupTools
    {
        private const string NpcsFolder = "Assets/_Balatruc/Content/Npcs";
        private const string DialoguesFolder = "Assets/_Balatruc/Content/Dialogues";
        private const string ResourcesFolder = "Assets/_Balatruc/Resources";
        private const string CatalogAssetPath = ResourcesFolder + "/DialogueCatalog.asset";
        private const string PortraitsFolder = "Assets/_Balatruc/Resources/DialoguePortraits";
        private const string EventPrefabPath = "Assets/_Balatruc/Prefabs/Rooms/Content/Content_Event.prefab";
        private const string EventPoolPath = "Assets/_Balatruc/Content/LootTables/Pool_Eventos.asset";

        [MenuItem("Balatruc/Diálogos/Crear o actualizar catálogo y assets de diálogo")]
        public static void CreateOrUpdateAllDialogueAssets()
        {
            EnsureFolder(NpcsFolder);
            EnsureFolder(DialoguesFolder);
            EnsureFolder(ResourcesFolder);

            var bundle = BuiltInSchoolDialogues.BuildInMemory(ResolveEditorPortrait);

            var savedNpcs = new Dictionary<NpcDefinition, NpcDefinition>();
            var allNpcAssets = new List<NpcDefinition>();
            foreach (var runtimeNpc in bundle.AllNpcs)
            {
                string path = $"{NpcsFolder}/{runtimeNpc.name}.asset";
                var asset = SaveOrUpdateAsset(runtimeNpc, path);
                savedNpcs[runtimeNpc] = asset;
                allNpcAssets.Add(asset);
            }

            var savedEvents = new List<DialogueSequence>();
            foreach (var seq in bundle.EventDialogues)
                savedEvents.Add(SaveSequenceWithNpcRefs(seq, savedNpcs));

            var savedSpecials = new List<DialogueSequence>();
            foreach (var seq in bundle.SpecialDialogues)
                savedSpecials.Add(SaveSequenceWithNpcRefs(seq, savedNpcs));

            var catalog = AssetDatabase.LoadAssetAtPath<DialogueCatalog>(CatalogAssetPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<DialogueCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogAssetPath);
            }
            catalog.SetUp(savedNpcs[bundle.Nino], allNpcAssets, savedEvents, savedSpecials);
            EditorUtility.SetDirty(catalog);

            WireEventRoomPrefab();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeObject = catalog;

            Debug.Log($"[Diálogos] Generados {allNpcAssets.Count} NPCs, {savedEvents.Count} eventos y {savedSpecials.Count} diálogos especiales en {CatalogAssetPath}.");
        }

        [MenuItem("Balatruc/Diálogos/Hacer interactuable la sala de evento (Content_Event)")]
        public static void WireEventRoomPrefab()
        {
            var root = PrefabUtility.LoadPrefabContents(EventPrefabPath);
            if (root == null)
            {
                Debug.LogWarning($"[Diálogos] No existe {EventPrefabPath}.");
                return;
            }

            try
            {
                bool hasTrigger = false;
                foreach (var c in root.GetComponents<Collider>())
                    if (c.isTrigger) { hasTrigger = true; break; }
                if (!hasTrigger)
                {
                    var area = root.AddComponent<SphereCollider>();
                    area.isTrigger = true;
                    area.radius = 2.6f;
                    area.center = Vector3.up;
                }

                if (root.GetComponent<DialogueNpc>() == null)
                    root.AddComponent<DialogueNpc>();

                var director = root.GetComponent<EventRoomDirector>();
                if (director == null)
                    director = root.AddComponent<EventRoomDirector>();

                var pool = AssetDatabase.LoadAssetAtPath<LootTable>(EventPoolPath);
                director.SetUp(pool);

                PrefabUtility.SaveAsPrefabAsset(root, EventPrefabPath);
                Debug.Log($"[Diálogos] Sala de evento interactuable actualizada: {EventPrefabPath}");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [MenuItem("Balatruc/Diálogos/Validar todos los diálogos")]
        public static void ValidateAllDialogues()
        {
            var guids = AssetDatabase.FindAssets("t:DialogueSequence");
            int total = 0;
            int errors = 0;

            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var seq = AssetDatabase.LoadAssetAtPath<DialogueSequence>(path);
                if (seq == null) continue;
                total++;
                var issues = seq.ToGraphModel().Validate();
                foreach (var issue in issues)
                {
                    errors++;
                    Debug.LogError($"[Diálogos] {path}: {issue}", seq);
                }
            }

            if (total == 0)
            {
                var runtime = BuiltInSchoolDialogues.CreateRuntimeCatalog();
                foreach (var seq in runtime.AllDialogues())
                {
                    total++;
                    foreach (var issue in seq.ToGraphModel().Validate())
                    {
                        errors++;
                        Debug.LogError($"[Diálogos] {seq.name}: {issue}");
                    }
                }
            }

            if (errors == 0) Debug.Log($"[Diálogos] Validación correcta: {total} conversaciones sin errores.");
            else Debug.LogError($"[Diálogos] Validación con {errors} error(es) en {total} conversaciones.");
        }

        private static DialogueSequence SaveSequenceWithNpcRefs(DialogueSequence runtimeSeq, Dictionary<NpcDefinition, NpcDefinition> npcMap)
        {
            NpcDefinition Map(NpcDefinition n) => n != null && npcMap.TryGetValue(n, out var mapped) ? mapped : n;

            var remappedNodes = new List<DialogueNodeAsset>(runtimeSeq.Nodes.Count);
            foreach (var n in runtimeSeq.Nodes)
            {
                remappedNodes.Add(new DialogueNodeAsset
                {
                    id = n.id,
                    speaker = Map(n.speaker),
                    speakerOverrideName = n.speakerOverrideName,
                    side = n.side,
                    emotion = n.emotion,
                    text = n.text,
                    nextNodeId = n.nextNodeId,
                    onEnterEffect = n.onEnterEffect,
                    choices = n.choices
                });
            }

            string path = $"{DialoguesFolder}/{runtimeSeq.name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<DialogueSequence>(path);
            if (existing == null)
            {
                existing = ScriptableObject.CreateInstance<DialogueSequence>();
                AssetDatabase.CreateAsset(existing, path);
            }
            existing.Configure(
                runtimeSeq.Id,
                runtimeSeq.Title,
                runtimeSeq.Repeatable,
                runtimeSeq.FarewellLine,
                Map(runtimeSeq.LeftSpeaker),
                Map(runtimeSeq.RightSpeaker),
                remappedNodes);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        private static NpcDefinition SaveOrUpdateAsset(NpcDefinition src, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<NpcDefinition>(path);
            if (existing == null)
            {
                existing = ScriptableObject.CreateInstance<NpcDefinition>();
                AssetDatabase.CreateAsset(existing, path);
            }
            existing.Configure(
                src.Id, src.DisplayName, src.RoleTitle,
                src.AccentColor, src.PlaceholderSecondaryColor,
                src.VoiceStyle, src.VoicePitch,
                src.PlaceholderArchetype, src.PlaceholderHeight,
                src.DefaultPortrait);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        private static Sprite ResolveEditorPortrait(string key)
        {
            string pngPath = $"{PortraitsFolder}/{key}.png";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(pngPath);
            if (sprite != null) return sprite;

            // Respaldo a los iconos 3D de Pau y Trufa si ya existen en Art/Items.
            if (key == "portrait_pau")
                return AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Balatruc/Art/Items/companion-pau.png");
            if (key == "portrait_trufa")
                return AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Balatruc/Art/Items/companion-trufa.png");
            return null;
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            var parts = assetPath.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = cur + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(cur, parts[i]);
                cur = next;
            }
        }
    }
}
