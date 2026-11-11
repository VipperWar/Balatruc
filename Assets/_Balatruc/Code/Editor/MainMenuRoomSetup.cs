using System.Collections.Generic;
using System.Linq;
using System.Text;
using Balatruc.MainMenu;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Balatruc.EditorTools
{
    /// <summary>
    /// Balatruc > Menú > Montar habitación nueva y cinemática en MainMenu:
    ///   1. Ajusta el import de MainMenu_Room.fbx (sin rig, cámaras ni luces) y lo enlaza a los materiales de
    ///      Art/Environment/MainMenuRoom/Materials (crea los cuatro nuevos si faltan).
    ///   2. Crea Prefabs/Rooms/MainMenu_Room.prefab copiando del prefab viejo (MainMenuRoom) lo que hace funcionar el
    ///      menú: InteractableObject, MeshCollider, estáticos y sombras de cada objeto. Las paredes delanteras, la
    ///      puerta y el pasillo quedan ocultos (MainMenuRoomParts).
    ///   3. En la escena MainMenu sustituye la habitación vieja por la nueva en el mismo sitio y reengancha todo lo
    ///      que apuntaba a la vieja (RoomRaycaster, CameraOrbit, la luz, los On Click).
    ///   4. Pone el CinemachineBrain en la Main Camera, crea CM_Menu (con la órbita) y CM_Door, y el objeto
    ///      NewRunCinematic con los puntos del recorrido del niño.
    /// Se puede repetir: no duplica nada ni pisa lo que ya esté colocado a mano (cámaras, puntos, materiales).
    /// No hornea la luz: después de cambiar la habitación hay que volver a hornearla.
    /// </summary>
    public static class MainMenuRoomSetup
    {
        private const string Title = "Habitación del menú";
        private const string ArtDir = "Assets/_Balatruc/Art/Environment/MainMenuRoom";
        private const string ModelPath = ArtDir + "/MainMenu_Room.fbx";
        private const string MaterialsDir = ArtDir + "/Materials";
        private const string TexturesDir = ArtDir + "/Textures";
        private const string OldPrefabPath = "Assets/_Balatruc/Prefabs/Rooms/MainMenuRoom.prefab";
        private const string PrefabPath = "Assets/_Balatruc/Prefabs/Rooms/MainMenu_Room.prefab";
        private const string CharacterPath = "Assets/_Balatruc/Prefabs/Characters/Nino.prefab";
        private const string ScenePath = "Assets/_Balatruc/Scenes/MainMenu.unity";

        private const string MenuCameraName = "CM_Menu";
        private const string DoorCameraName = "CM_Door";
        private const string CinematicName = "NewRunCinematic";

        // Objetos del FBX nuevo que el menú no enseña. La hoja y lo que cuelga de ella se mueven: no son estáticos.
        private static readonly string[] DoorSide =
            { "Wall_Front_R", "Door_Frame", "Door_Leaf", "Corridor_Shell", "Corridor_Ceiling", "Corridor_EndLight" };
        private static readonly string[] CameraSide = { "Wall_Front_L" };
        private static readonly string[] Moving = { "Door_Leaf", "Door_Handle", "Door_Hinge_Leaf_01", "Door_Hinge_Leaf_02" };
        // El pasillo solo tiene caras interiores: sin sombras a dos caras, el sol lo atravesaría.
        private static readonly string[] TwoSidedShadows = { "Corridor_Shell", "Corridor_Ceiling" };

        // Objetos que cambiaron de nombre respecto al FBX viejo.
        private static readonly Dictionary<string, string> Renamed = new Dictionary<string, string> { { "ray_lowpoly", "LightShaft" } };

        // Pose de CM_Door en el espacio de la habitación: de frente a la pared del escritorio, con la cama a la
        // izquierda y el armario a la derecha (Assets/Docs/assets/mainmenu-camara-puerta.webp). Solo al crearla.
        private static readonly Vector3 DoorCameraPosition = new Vector3(0.45f, 3.3f, 8.6f);
        private static readonly Vector3 DoorCameraEuler = new Vector3(3f, 180f, 0f);

        // Recorrido del niño en el espacio de la habitación (suelo en y = 0). La puerta está en x = −3, entre z = 0,05
        // y 1,75, con las bisagras en z = 0,05: DoorPoint queda fuera del arco de la hoja (radio 1,7).
        private static readonly Vector3 SpawnPosition = new Vector3(0.3f, 0f, 1.2f);
        private static readonly Vector3 DoorPointPosition = new Vector3(-1.3f, 0f, 1.5f);
        private static readonly Vector3[] ExitPositions = { new Vector3(-2.5f, 0f, 0.9f), new Vector3(-8.6f, 0f, 0.9f) };

        [MenuItem("Balatruc/Menú/Montar habitación nueva y cinemática en MainMenu")]
        public static void RunFromMenu()
        {
            bool rebuild = false;
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null)
            {
                int choice = EditorUtility.DisplayDialogComplex(Title,
                    $"Ya existe {PrefabPath}.\n¿Rehacerlo desde el FBX (se pierden los cambios hechos a mano en el prefab) o usar el que hay?",
                    "Usar el existente", "Cancelar", "Rehacerlo");
                if (choice == 1) return;
                rebuild = choice == 2;
            }

            var dirty = Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt)
                .Where(s => s.isLoaded && s.isDirty && s.path != ScenePath).ToArray();
            if (dirty.Length > 0 && !EditorSceneManager.SaveModifiedScenesIfUserWantsTo(dirty)) return;

            string report = Run(rebuild);
            EditorUtility.DisplayDialog(Title, report, "Vale");
        }

        /// <summary>Hace todo el montaje sin preguntar nada y devuelve el informe. Guarda la escena MainMenu.</summary>
        public static string Run(bool rebuildPrefab)
        {
            var log = new StringBuilder();
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath) == null) return $"No encuentro {ModelPath}.";

            ConfigureModel(log);
            GameObject prefab = CreateOrLoadPrefab(rebuildPrefab, log);
            if (prefab == null) return log.ToString();

            var scene = SceneManager.GetSceneByPath(ScenePath);
            bool openedHere = !scene.isLoaded;
            if (openedHere) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                if (SetUpScene(scene, prefab, log))
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                    log.AppendLine("Escena MainMenu guardada. Falta volver a hornear la luz (Window > Rendering > Lighting).");
                }
            }
            finally
            {
                if (openedHere) EditorSceneManager.CloseScene(scene, true);
            }

            Debug.Log("[MainMenuRoomSetup]\n" + log, prefab);
            return log.ToString();
        }

        // ------------------------------------------------------------------ 1. FBX y materiales

        private static void ConfigureModel(StringBuilder log)
        {
            // La textura de normales nueva tiene que estar importada como tal antes de crear el material.
            SetNormalMap(TexturesDir + "/wall_front_normal.jpg");

            Material room = LoadMaterial("room_material");
            var materials = new Dictionary<string, Material>
            {
                { "room_material", room },
                { "equipment_material", LoadMaterial("equipment_material") },
                { "ray_material", LoadMaterial("ray_material") },
                { "M_Wall_Front", WallMaterial("M_Wall_Front", room, false, log) },
                { "M_Corridor", WallMaterial("M_Corridor", room, true, log) },
                { "M_Corridor_Light", CorridorLightMaterial(room, log) },
                { "M_Laptop_Screen", LaptopScreenMaterial(room, log) },
            };

            var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
            bool changed = false;
            if (importer.animationType != ModelImporterAnimationType.None) { importer.animationType = ModelImporterAnimationType.None; changed = true; }
            if (importer.importAnimation) { importer.importAnimation = false; changed = true; }
            if (importer.importCameras) { importer.importCameras = false; changed = true; }
            if (importer.importLights) { importer.importLights = false; changed = true; }
            if (importer.importBlendShapes) { importer.importBlendShapes = false; changed = true; }

            var current = importer.GetExternalObjectMap();
            foreach (var pair in materials)
            {
                if (pair.Value == null) { log.AppendLine($"⚠ Falta el material {pair.Key} en {MaterialsDir}."); continue; }
                var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key);
                if (current.TryGetValue(id, out Object mapped) && mapped == pair.Value) continue;
                importer.AddRemap(id, pair.Value);
                changed = true;
            }

            if (changed)
            {
                importer.SaveAndReimport();
                log.AppendLine("FBX: sin rig, animación, cámaras ni luces; materiales enlazados a los de la carpeta Materials.");
            }
            else log.AppendLine("FBX: el import ya estaba bien.");
        }

        private static Material LoadMaterial(string name) => AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/{name}.mat");

        private static Texture2D LoadTexture(string file) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesDir}/{file}");

        private static void SetNormalMap(string path)
        {
            if (AssetImporter.GetAtPath(path) is TextureImporter importer && importer.textureType != TextureImporterType.NormalMap)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.SaveAndReimport();
            }
        }

        /// <summary>Copia de room_material (mismo shader y ajustes que las paredes originales) con el atlas nuevo.</summary>
        private static Material WallMaterial(string name, Material source, bool doubleSidedGI, StringBuilder log)
        {
            Material existing = LoadMaterial(name);
            if (existing != null || source == null) return existing;

            var material = new Material(source) { name = name };
            Texture2D diffuse = LoadTexture("wall_front_diffuse.jpg"), normal = LoadTexture("wall_front_normal.jpg");
            if (diffuse == null || normal == null) log.AppendLine($"⚠ Faltan wall_front_diffuse.jpg o wall_front_normal.jpg en {TexturesDir}.");
            material.SetTexture("_BaseMap", diffuse);
            material.SetTexture("_MainTex", diffuse);
            material.SetTexture("_BumpMap", normal);
            // El pasillo solo tiene caras interiores: para el horneado tienen que tapar la luz por las dos.
            material.doubleSidedGI = doubleSidedGI;
            return Save(material, log);
        }

        /// <summary>Luz cálida del fondo del pasillo: emisiva y horneable (Global Illumination = Baked).</summary>
        private static Material CorridorLightMaterial(Material source, StringBuilder log)
        {
            Material existing = LoadMaterial("M_Corridor_Light");
            if (existing != null || source == null) return existing;

            var material = new Material(source.shader) { name = "M_Corridor_Light" };
            material.SetColor("_BaseColor", new Color(1f, 0.82f, 0.58f));
            material.SetFloat("_Smoothness", 0f);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", new Color(1f, 0.8f, 0.55f) * 1.6f);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            return Save(material, log);
        }

        /// <summary>Pantalla del portátil con el logo de Balatruc: se ve aunque la habitación esté a oscuras.</summary>
        private static Material LaptopScreenMaterial(Material source, StringBuilder log)
        {
            Material existing = LoadMaterial("M_Laptop_Screen");
            if (existing != null || source == null) return existing;

            Texture2D screen = LoadTexture("laptop_screen_diffuse.png");
            if (screen == null) log.AppendLine($"⚠ Falta laptop_screen_diffuse.png en {TexturesDir}.");
            var material = new Material(source.shader) { name = "M_Laptop_Screen" };
            material.SetTexture("_BaseMap", screen);
            material.SetTexture("_MainTex", screen);
            material.SetColor("_BaseColor", new Color(0.55f, 0.55f, 0.55f));
            material.SetFloat("_Smoothness", 0.7f);
            material.EnableKeyword("_EMISSION");
            material.SetTexture("_EmissionMap", screen);
            material.SetColor("_EmissionColor", new Color(0.5f, 0.5f, 0.5f));
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            return Save(material, log);
        }

        private static Material Save(Material material, StringBuilder log)
        {
            string path = $"{MaterialsDir}/{material.name}.mat";
            AssetDatabase.CreateAsset(material, path);
            log.AppendLine($"Material creado: {path}");
            return material;
        }

        // ------------------------------------------------------------------ 2. Prefab

        private static GameObject CreateOrLoadPrefab(bool rebuild, StringBuilder log)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (existing != null && !rebuild)
            {
                log.AppendLine($"Prefab: se usa el que ya existe ({PrefabPath}).");
                return existing;
            }

            var oldPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(OldPrefabPath);
            if (oldPrefab == null)
            {
                log.AppendLine($"No encuentro {OldPrefabPath}: de él se copian los objetos interactuables, así que no puedo crear el prefab nuevo.");
                return null;
            }

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            Scene preview = EditorSceneManager.NewPreviewScene();
            try
            {
                var root = (GameObject)PrefabUtility.InstantiatePrefab(model, preview);
                var copied = new List<string>();
                var staticFlags = GameObjectUtility.GetStaticEditorFlags(oldPrefab);
                GameObjectUtility.SetStaticEditorFlags(root, staticFlags);

                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                {
                    if (child == root.transform) continue;
                    Transform old = FindOld(oldPrefab.transform, child.name);
                    if (old != null) CopyObjectSetup(old.gameObject, child.gameObject, copied);
                    else GameObjectUtility.SetStaticEditorFlags(child.gameObject, Moving.Contains(child.name) ? 0 : staticFlags);
                }

                foreach (string name in TwoSidedShadows) SetShadows(root.transform, name, ShadowCastingMode.TwoSided);
                SetShadows(root.transform, "Corridor_EndLight", ShadowCastingMode.Off);

                var parts = root.AddComponent<MainMenuRoomParts>();
                var so = new SerializedObject(parts);
                Fill(so.FindProperty("doorSide"), DoorSide.Select(n => Find(root.transform, n)));
                Fill(so.FindProperty("cameraSide"), CameraSide.Select(n => Find(root.transform, n)));
                so.FindProperty("doorLeaf").objectReferenceValue = Find(root.transform, "Door_Leaf")?.transform;
                so.ApplyModifiedPropertiesWithoutUndo();
                foreach (string name in DoorSide.Concat(CameraSide)) Find(root.transform, name)?.SetActive(false);

                var saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out bool ok);
                if (!ok) { log.AppendLine($"No se pudo guardar {PrefabPath}."); return null; }
                log.AppendLine($"Prefab {(existing != null ? "rehecho" : "creado")}: {PrefabPath}. Copiado del prefab viejo: {string.Join(", ", copied)}.");
                return saved;
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        private static Transform FindOld(Transform oldRoot, string newName)
        {
            string oldName = Renamed.FirstOrDefault(p => p.Value == newName).Key ?? newName;
            return oldRoot.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t != oldRoot && t.name == oldName);
        }

        /// <summary>Estáticos, sombras, InteractableObject y MeshCollider del objeto viejo al nuevo del mismo nombre.</summary>
        private static void CopyObjectSetup(GameObject from, GameObject to, List<string> copied)
        {
            GameObjectUtility.SetStaticEditorFlags(to, GameObjectUtility.GetStaticEditorFlags(from));
            to.layer = from.layer;
            to.tag = from.tag;

            var fromRenderer = from.GetComponent<MeshRenderer>();
            var toRenderer = to.GetComponent<MeshRenderer>();
            if (fromRenderer != null && toRenderer != null)
            {
                toRenderer.shadowCastingMode = fromRenderer.shadowCastingMode;
                toRenderer.receiveShadows = fromRenderer.receiveShadows;
                toRenderer.receiveGI = fromRenderer.receiveGI;
                toRenderer.scaleInLightmap = fromRenderer.scaleInLightmap;
            }

            var fromCollider = from.GetComponent<MeshCollider>();
            if (fromCollider != null && to.GetComponent<Collider>() == null)
            {
                var collider = to.AddComponent<MeshCollider>();
                collider.sharedMesh = to.GetComponent<MeshFilter>()?.sharedMesh; // la malla del FBX nuevo
                collider.convex = fromCollider.convex;
                collider.isTrigger = fromCollider.isTrigger;
                collider.cookingOptions = fromCollider.cookingOptions;
            }

            var fromInteractable = from.GetComponent<InteractableObject>();
            if (fromInteractable != null)
            {
                var interactable = to.GetComponent<InteractableObject>();
                if (interactable == null) interactable = to.AddComponent<InteractableObject>();
                EditorUtility.CopySerialized(fromInteractable, interactable);
                copied.Add($"{to.name} («{fromInteractable.DisplayName}»)");
            }
        }

        private static void SetShadows(Transform root, string name, ShadowCastingMode mode)
        {
            var renderer = Find(root, name)?.GetComponent<MeshRenderer>();
            if (renderer != null) renderer.shadowCastingMode = mode;
        }

        private static GameObject Find(Transform root, string name) =>
            root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name)?.gameObject;

        private static void Fill(SerializedProperty array, IEnumerable<GameObject> objects)
        {
            var list = objects.Where(o => o != null).ToList();
            array.arraySize = list.Count;
            for (int i = 0; i < list.Count; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
        }

        // ------------------------------------------------------------------ 3 y 4. Escena

        private static bool SetUpScene(Scene scene, GameObject prefab, StringBuilder log)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            var controller = roots.SelectMany(r => r.GetComponentsInChildren<MainMenuController>(true)).FirstOrDefault();
            var raycaster = roots.SelectMany(r => r.GetComponentsInChildren<RoomRaycaster>(true)).FirstOrDefault();
            if (controller == null || raycaster == null)
            {
                log.AppendLine($"No hay MainMenuController o RoomRaycaster en {ScenePath}: no toco la escena.");
                return false;
            }
            Camera mainCamera = raycaster.GetComponent<Camera>();

            GameObject room = ReplaceRoom(scene, prefab, controller, log);
            if (room == null) return false;

            FixRaycasterExclusions(raycaster);
            SetUpCameras(scene, mainCamera, room.transform, log,
                out CinemachineBrain brain, out CinemachineCamera menuCamera, out CinemachineCamera doorCamera, out CameraOrbit orbit);
            SetUpCinematic(scene, controller, room, brain, menuCamera, doorCamera, orbit, log);
            return true;
        }

        /// <summary>Pone la habitación nueva donde está la vieja, le pasa lo que tenía la vieja en la escena y borra la vieja.</summary>
        private static GameObject ReplaceRoom(Scene scene, GameObject prefab, MainMenuController controller, StringBuilder log)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            GameObject room = roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject)
                .FirstOrDefault(g => PrefabUtility.IsOutermostPrefabInstanceRoot(g) && SourcePath(g) == PrefabPath);
            GameObject old = roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject)
                .FirstOrDefault(g => PrefabUtility.IsOutermostPrefabInstanceRoot(g) && SourcePath(g) == OldPrefabPath);

            if (room == null)
            {
                room = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                if (old != null)
                {
                    room.transform.SetParent(old.transform.parent, false);
                    room.transform.SetSiblingIndex(old.transform.GetSiblingIndex());
                    room.transform.SetLocalPositionAndRotation(old.transform.localPosition, old.transform.localRotation);
                    room.transform.localScale = old.transform.localScale;
                }
                log.AppendLine($"Escena: «{room.name}» colocada{(old != null ? $" donde estaba «{old.name}»" : " en el origen (no había habitación vieja)")}.");
            }

            if (old != null)
            {
                // Los InteractableObject de la escena llevan los On Click enlazados al MainMenuController: se copian tal cual.
                foreach (InteractableObject oldInteractable in old.GetComponentsInChildren<InteractableObject>(true))
                {
                    var target = Counterpart(old.transform, room.transform, oldInteractable) as InteractableObject;
                    if (target == null) { log.AppendLine($"⚠ «{oldInteractable.name}» no tiene equivalente en la habitación nueva."); continue; }
                    EditorUtility.CopySerialized(oldInteractable, target);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(target);
                }

                int relinked = RelinkReferences(scene, old.transform, room.transform, log);
                Object.DestroyImmediate(old);
                log.AppendLine($"Escena: habitación vieja borrada; {relinked} referencias pasadas a la nueva.");
            }

            // Comprobación final: cada On Click de la habitación tiene que apuntar al MainMenuController de la escena.
            foreach (InteractableObject interactable in room.GetComponentsInChildren<InteractableObject>(true))
            {
                var so = new SerializedObject(interactable);
                SerializedProperty calls = so.FindProperty("onClick.m_PersistentCalls.m_Calls");
                var methods = new List<string>();
                for (int i = 0; i < calls.arraySize; i++)
                {
                    SerializedProperty call = calls.GetArrayElementAtIndex(i);
                    SerializedProperty target = call.FindPropertyRelative("m_Target");
                    string method = call.FindPropertyRelative("m_MethodName").stringValue;
                    bool forController = call.FindPropertyRelative("m_TargetAssemblyTypeName").stringValue.StartsWith(typeof(MainMenuController).FullName);
                    if (forController && target.objectReferenceValue == null) target.objectReferenceValue = controller;
                    methods.Add(method + (target.objectReferenceValue == null ? " (sin destino)" : ""));
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                log.AppendLine($"  · {interactable.name} («{interactable.DisplayName}») → {(methods.Count > 0 ? string.Join(", ", methods) : "sin On Click")}");
            }
            return room;
        }

        private static string SourcePath(GameObject instanceRoot) => PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(instanceRoot);

        /// <summary>El objeto o componente de la habitación nueva que corresponde a uno de la vieja (mismo nombre y tipo).</summary>
        private static Object Counterpart(Transform oldRoot, Transform newRoot, Object oldObject)
        {
            GameObject oldGo = oldObject is Component c ? c.gameObject : oldObject as GameObject;
            if (oldGo == null) return null;

            GameObject newGo;
            if (oldGo.transform == oldRoot) newGo = newRoot.gameObject;
            else
            {
                string name = Renamed.TryGetValue(oldGo.name, out string renamed) ? renamed : oldGo.name;
                newGo = Find(newRoot, name);
            }
            if (newGo == null) return null;
            return oldObject is Component component ? newGo.GetComponent(component.GetType()) : newGo;
        }

        /// <summary>Recorre los componentes de la escena y cambia cada referencia a la habitación vieja por su equivalente.</summary>
        private static int RelinkReferences(Scene scene, Transform oldRoot, Transform newRoot, StringBuilder log)
        {
            int count = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Component component in root.GetComponentsInChildren<Component>(true))
                {
                    if (component == null || component is Transform || component.transform.IsChildOf(oldRoot)) continue;

                    var so = new SerializedObject(component);
                    SerializedProperty property = so.GetIterator();
                    bool changed = false;
                    while (property.Next(true))
                    {
                        if (property.propertyType != SerializedPropertyType.ObjectReference) continue;
                        Object value = property.objectReferenceValue;
                        GameObject go = value is Component c ? c.gameObject : value as GameObject;
                        if (go == null || !go.transform.IsChildOf(oldRoot)) continue;

                        Object replacement = Counterpart(oldRoot, newRoot, value);
                        if (replacement == null)
                        {
                            log.AppendLine($"⚠ {component.name}.{component.GetType().Name}.{property.propertyPath} apuntaba a «{go.name}» y no tiene equivalente.");
                            continue;
                        }
                        property.objectReferenceValue = replacement;
                        changed = true;
                        count++;
                    }
                    if (changed) so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            return count;
        }

        // «Configurar objetos de la habitación» no debe hacer interactuable el haz de luz, que ahora se llama LightShaft.
        private static void FixRaycasterExclusions(RoomRaycaster raycaster)
        {
            var so = new SerializedObject(raycaster);
            SerializedProperty excluded = so.FindProperty("excluded");
            var names = Enumerable.Range(0, excluded.arraySize).Select(i => excluded.GetArrayElementAtIndex(i).stringValue).ToList();
            foreach (var pair in Renamed)
                if (names.Contains(pair.Key) && !names.Contains(pair.Value)) names[names.IndexOf(pair.Key)] = pair.Value;
            foreach (string name in DoorSide.Concat(CameraSide))
                if (!names.Contains(name)) names.Add(name);

            excluded.arraySize = names.Count;
            for (int i = 0; i < names.Count; i++) excluded.GetArrayElementAtIndex(i).stringValue = names[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetUpCameras(Scene scene, Camera mainCamera, Transform room, StringBuilder log,
            out CinemachineBrain brain, out CinemachineCamera menuCamera, out CinemachineCamera doorCamera, out CameraOrbit orbit)
        {
            brain = mainCamera.GetComponent<CinemachineBrain>();
            if (brain == null)
            {
                brain = mainCamera.gameObject.AddComponent<CinemachineBrain>();
                brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 2.2f);
                log.AppendLine("Main Camera: CinemachineBrain añadido (Default Blend: Ease In Out, 2,2 s).");
            }

            var cameras = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<CinemachineCamera>(true)).ToList();
            menuCamera = cameras.FirstOrDefault(c => c.name == MenuCameraName);
            if (menuCamera == null)
            {
                // Misma pose y lente que la Main Camera: el menú se ve igual que antes.
                menuCamera = NewCamera(scene, MenuCameraName, mainCamera.transform.position, mainCamera.transform.rotation, mainCamera, 10);
                menuCamera.transform.SetSiblingIndex(mainCamera.transform.GetSiblingIndex() + 1);
                log.AppendLine($"{MenuCameraName} creada con la pose de la Main Camera (prioridad 10).");
            }

            doorCamera = cameras.FirstOrDefault(c => c.name == DoorCameraName);
            if (doorCamera == null)
            {
                doorCamera = NewCamera(scene, DoorCameraName, room.TransformPoint(DoorCameraPosition),
                    room.rotation * Quaternion.Euler(DoorCameraEuler), mainCamera, 0);
                doorCamera.transform.SetSiblingIndex(menuCamera.transform.GetSiblingIndex() + 1);
                log.AppendLine($"{DoorCameraName} creada de frente a la pared del escritorio (prioridad 0). Muévela para afinar el encuadre.");
            }

            // La órbita pasa de la Main Camera a CM_Menu: la Main Camera ahora la mueve el brain.
            orbit = menuCamera.GetComponent<CameraOrbit>();
            var oldOrbit = mainCamera.GetComponent<CameraOrbit>();
            if (orbit == null)
            {
                orbit = menuCamera.gameObject.AddComponent<CameraOrbit>();
                if (oldOrbit != null) EditorUtility.CopySerialized(oldOrbit, orbit);
                log.AppendLine($"CameraOrbit {(oldOrbit != null ? "movido de la Main Camera a" : "añadido a")} {MenuCameraName}.");
            }
            if (oldOrbit != null) Object.DestroyImmediate(oldOrbit);

            var orbitSo = new SerializedObject(orbit);
            if (orbitSo.FindProperty("room").objectReferenceValue == null)
            {
                orbitSo.FindProperty("room").objectReferenceValue = room;
                orbitSo.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static CinemachineCamera NewCamera(Scene scene, string name, Vector3 position, Quaternion rotation, Camera lensSource, int priority)
        {
            var go = new GameObject(name);
            SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.SetPositionAndRotation(position, rotation);
            var camera = go.AddComponent<CinemachineCamera>();
            camera.Lens = LensSettings.FromCamera(lensSource);
            camera.Priority = priority;
            return camera;
        }

        private static void SetUpCinematic(Scene scene, MainMenuController controller, GameObject room, CinemachineBrain brain,
            CinemachineCamera menuCamera, CinemachineCamera doorCamera, CameraOrbit orbit, StringBuilder log)
        {
            var cinematic = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<NewRunCinematic>(true)).FirstOrDefault();
            bool created = cinematic == null;
            if (created)
            {
                // Mismo sitio y giro que la habitación: las posiciones de los puntos son las del espacio de la habitación.
                var go = new GameObject(CinematicName);
                SceneManager.MoveGameObjectToScene(go, scene);
                go.transform.SetPositionAndRotation(room.transform.position, room.transform.rotation);
                cinematic = go.AddComponent<NewRunCinematic>();
            }

            var so = new SerializedObject(cinematic);
            SetIfEmpty(so, "brain", brain);
            SetIfEmpty(so, "menuCamera", menuCamera);
            SetIfEmpty(so, "doorCamera", doorCamera);
            SetIfEmpty(so, "orbit", orbit);
            SetIfEmpty(so, "room", room.GetComponent<MainMenuRoomParts>());
            SetIfEmpty(so, "characterPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(CharacterPath));

            if (created)
            {
                Transform parent = cinematic.transform;
                Transform doorPoint = NewPoint(parent, "DoorPoint", DoorPointPosition, null);
                Transform spawn = NewPoint(parent, "Spawn", SpawnPosition, doorPoint);
                spawn.SetAsFirstSibling();
                so.FindProperty("spawnPoint").objectReferenceValue = spawn;
                so.FindProperty("doorPoint").objectReferenceValue = doorPoint;

                SerializedProperty path = so.FindProperty("exitPath");
                path.arraySize = ExitPositions.Length;
                for (int i = 0; i < ExitPositions.Length; i++)
                    path.GetArrayElementAtIndex(i).objectReferenceValue = NewPoint(parent, $"Exit_{i + 1:00}", ExitPositions[i], null);
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            var controllerSo = new SerializedObject(controller);
            SetIfEmpty(controllerSo, "cinematic", cinematic);
            controllerSo.ApplyModifiedPropertiesWithoutUndo();

            log.AppendLine(created
                ? $"{CinematicName} creado con los puntos Spawn, DoorPoint y Exit_01–{ExitPositions.Length:00}, y asignado a MainMenuController."
                : $"{CinematicName} ya existía: solo se han rellenado las referencias vacías.");
            if (so.FindProperty("characterPrefab").objectReferenceValue == null) log.AppendLine($"⚠ No encuentro {CharacterPath}: asigna el prefab del niño a mano.");
        }

        private static void SetIfEmpty(SerializedObject so, string property, Object value)
        {
            SerializedProperty p = so.FindProperty(property);
            if (p != null && p.objectReferenceValue == null && value != null) p.objectReferenceValue = value;
        }

        // Punto del recorrido, hijo del objeto de la cinemática. Si se da lookAt, su eje Z apunta hacia él.
        private static Transform NewPoint(Transform parent, string name, Vector3 localPosition, Transform lookAt)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            if (lookAt != null)
            {
                Vector3 direction = lookAt.localPosition - localPosition;
                direction.y = 0f;
                if (direction.sqrMagnitude > 0.0001f) go.transform.localRotation = Quaternion.LookRotation(direction, Vector3.up);
            }
            return go.transform;
        }
    }
}
