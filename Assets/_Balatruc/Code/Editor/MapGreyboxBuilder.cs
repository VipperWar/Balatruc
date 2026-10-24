using System.Collections.Generic;
using System.Linq;
using Balatruc.Core.Map;
using Balatruc.Data;
using Balatruc.Map;
using Balatruc.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Balatruc.EditorTools
{
    /// <summary>
    /// Crea el greybox del mapa (sala de 4 puertas, contenido de color por tipo, catálogo y configuración),
    /// el prefab del jugador a partir de un FBX, y prepara la escena abierta
    /// (MapBuilder, RoomNavigator, RoomCamera, jugador y, en sandbox, MapDebugTool). Menú: Balatruc > Mapa.
    /// </summary>
    public static class MapGreyboxBuilder
    {
        private const string MaterialsFolder = "Assets/_Balatruc/Art/Environment/Greybox/Materials";
        private const string RoomsFolder = "Assets/_Balatruc/Prefabs/Rooms/Greybox";
        private const string ContentFolder = "Assets/_Balatruc/Prefabs/Rooms/Content";
        private const string DataFolder = "Assets/_Balatruc/Content/Map";

        private const string CatalogPath = DataFolder + "/RoomCatalog_Greybox.asset";
        private const string ConfigPath = DataFolder + "/MapGenerationConfig.asset";

        private const string CharactersFolder = "Assets/_Balatruc/Prefabs/Characters";
        private const string DefaultPlayerModel = "Assets/_Balatruc/Art/Characters/Chibi/chibi_unity.fbx";
        private const string DefaultAnimator = "Assets/_Balatruc/Art/Characters/Chibi/Chibi.controller";
        private const string InputActionsPath = "Assets/Settings/InputSystem_Actions.inputactions";

        private static readonly Vector2 CellSize = new Vector2(20f, 12f);
        private const float WallHeight = 3f;        // la pared South también: RoomCamera la oculta (solo sombra)
        private const float WallThickness = 0.5f;
        private const float DoorWidth = 3f;

        // Colores color.room.* del Design System.
        private static readonly Dictionary<RoomType, Color32> RoomColors = new Dictionary<RoomType, Color32>
        {
            { RoomType.Start,  new Color32(0xD9, 0xC6, 0xA0, 0xFF) },
            { RoomType.Combat, new Color32(0xE0, 0x4A, 0x1F, 0xFF) },
            { RoomType.Event,  new Color32(0x8A, 0x5B, 0xC4, 0xFF) },
            { RoomType.Chest,  new Color32(0xF9, 0xAC, 0x13, 0xFF) },
            { RoomType.Shop,   new Color32(0x4E, 0x8A, 0x3A, 0xFF) },
            { RoomType.Exit,   new Color32(0xEF, 0x7D, 0x1A, 0xFF) },
            { RoomType.Boss,   new Color32(0x03, 0x20, 0x27, 0xFF) },
        };

        // ------------------------------------------------------------------ Greybox

        [MenuItem("Balatruc/Mapa/Crear greybox de salas")]
        public static void CreateGreybox()
        {
            foreach (var folder in new[] { MaterialsFolder, RoomsFolder, ContentFolder, DataFolder }) EnsureFolder(folder);

            var floor = GetMaterial("Floor", new Color(0.55f, 0.55f, 0.58f));
            var wall = GetMaterial("Wall", new Color(0.78f, 0.78f, 0.80f));
            var hidden = GetMaterial("WallHidden", new Color(0.72f, 0.72f, 0.76f));
            var doorMat = GetMaterial("Door", new Color(0.30f, 0.75f, 0.95f));

            var room = CreateRoomPrefab("Room_Greybox_4Doors", floor, wall, hidden, doorMat);

            var contents = RoomColors
                .Select(kv => new RoomCatalog.TypedContent(kv.Key, CreateContentPrefab(kv.Key, GetMaterial($"Room_{kv.Key}", kv.Value))))
                .ToList();

            var catalog = LoadOrCreate<RoomCatalog>(CatalogPath);
            catalog.SetUp(CellSize, new[] { room }, contents);
            EditorUtility.SetDirty(catalog);

            LoadOrCreate<MapGenerationConfig>(ConfigPath);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeObject = catalog;
            Debug.Log($"[MapGreyboxBuilder] Greybox creado: {RoomsFolder}, {ContentFolder} y {DataFolder}.");
        }

        private static GameObject CreateRoomPrefab(string name, Material floorMat, Material wallMat, Material hiddenMat, Material doorMat)
        {
            var root = new GameObject(name);
            var room = root.AddComponent<RoomController>();

            var floor = Cube("Floor", root.transform, new Vector3(0f, -0.1f, 0f), new Vector3(CellSize.x, 0.2f, CellSize.y), floorMat);
            floor.isStatic = true;

            var walls = new GameObject("Walls").transform;
            walls.SetParent(root.transform, false);

            foreach (var direction in DirectionExtensions.All)
                CreateDoor(root.transform, walls, direction, wallMat, hiddenMat, doorMat);

            var content = Anchor("ContentAnchor", root.transform, new Vector3(0f, 0f, 1f));
            var focus = Anchor("CameraFocus", root.transform, Vector3.zero);
            var start = Anchor("StartPoint", root.transform, new Vector3(0f, 0f, -2f));
            room.SetUp(content, focus, start);

            string path = $"{RoomsFolder}/{name}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>Un lado de la sala: dos tramos de pared fijos y, en el hueco, la puerta (pared, abierta u oculta).</summary>
        private static void CreateDoor(Transform room, Transform walls, Direction direction, Material wallMat, Material hiddenMat, Material doorMat)
        {
            bool alongX = direction == Direction.North || direction == Direction.South;
            float length = alongX ? CellSize.x : CellSize.y;
            float height = WallHeight;

            var offset = direction.Offset();
            var outward = new Vector3(offset.x, 0f, offset.y);
            var along = alongX ? Vector3.right : Vector3.forward;
            var center = new Vector3(outward.x * CellSize.x * 0.5f, 0f, outward.z * CellSize.y * 0.5f);

            Vector3 Size(float alongSize, float h, float across) =>
                alongX ? new Vector3(alongSize, h, across) : new Vector3(across, h, alongSize);

            // Tramos fijos a los lados del hueco.
            float segment = (length - DoorWidth) * 0.5f;
            foreach (int side in new[] { -1, 1 })
            {
                var pos = center + along * side * (DoorWidth * 0.5f + segment * 0.5f) + Vector3.up * height * 0.5f;
                Cube($"Wall_{direction}_{(side < 0 ? "A" : "B")}", walls, pos, Size(segment, height, WallThickness), wallMat).isStatic = true;
            }

            // Puerta.
            var doorGo = new GameObject($"Door_{direction}");
            doorGo.transform.SetParent(room, false);
            doorGo.transform.localPosition = center;

            var trigger = doorGo.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = Vector3.up;
            trigger.size = Size(DoorWidth, 2f, 1f);

            var wall = Cube("Wall", doorGo.transform, Vector3.up * height * 0.5f, Size(DoorWidth, height, WallThickness), wallMat);
            var hidden = Cube("HiddenWall", doorGo.transform, Vector3.up * height * 0.5f, Size(DoorWidth, height, WallThickness), hiddenMat);

            // Señal en el suelo de la puerta abierta (sin colisión, para no estorbar).
            var open = Cube("Open", doorGo.transform, -outward * 0.75f + Vector3.up * 0.01f, Size(DoorWidth, 0.02f, 1.5f), doorMat);
            Object.DestroyImmediate(open.GetComponent<Collider>());

            var spawn = Anchor("Spawn", doorGo.transform, -outward * 2.5f);

            var door = doorGo.AddComponent<RoomTransitionTrigger>();
            door.SetUp(direction, open, wall, hidden, spawn, trigger);
            door.Configure(DoorState.Wall);
        }

        private static GameObject CreateContentPrefab(RoomType type, Material material)
        {
            var root = new GameObject($"Content_{type}");
            bool big = type == RoomType.Boss;
            var size = big ? new Vector3(2f, 2.5f, 2f) : new Vector3(1.2f, 1.6f, 1.2f);
            Cube("Marker", root.transform, Vector3.up * size.y * 0.5f, size, material);

            // Salida y jefe: acercarse y pulsar E (radio de interacción = trigger esférico).
            if (type == RoomType.Exit || type == RoomType.Boss)
            {
                var area = root.AddComponent<SphereCollider>();
                area.isTrigger = true;
                area.radius = 2.5f;
                area.center = Vector3.up;
                root.AddComponent<FloorExit>();
            }

            string path = $"{ContentFolder}/Content_{type}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        // ------------------------------------------------------------------ Jugador

        /// <summary>
        /// Crea Prefabs/Characters/&lt;modelo&gt;.prefab: raíz con CharacterController y ChibiController
        /// (acciones Player/Move y Player/Sprint asignadas) y el modelo como hijo con su Animator.
        /// Usa el FBX seleccionado en el Project; si no hay ninguno, el del chibi.
        /// </summary>
        [MenuItem("Balatruc/Mapa/Crear prefab de jugador (FBX seleccionado o chibi)")]
        public static GameObject CreatePlayerPrefab()
        {
            string modelPath = AssetDatabase.GetAssetPath(Selection.activeObject);
            if (string.IsNullOrEmpty(modelPath) || !modelPath.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase))
                modelPath = DefaultPlayerModel;

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (model == null) { Debug.LogError($"[MapGreyboxBuilder] No encuentro el modelo {modelPath}."); return null; }

            EnsureFolder(CharactersFolder);
            string name = char.ToUpperInvariant(model.name[0]) + model.name.Substring(1).Replace("_unity", "");

            var root = new GameObject(name);
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(model);
            visual.name = "Model";
            visual.transform.SetParent(root.transform, false);

            // Tamaño del CharacterController a partir del modelo (pivote del modelo en los pies).
            var bounds = new Bounds(Vector3.zero, Vector3.zero);
            bool any = false;
            foreach (var r in visual.GetComponentsInChildren<Renderer>())
            {
                if (!any) { bounds = r.bounds; any = true; }
                else bounds.Encapsulate(r.bounds);
            }
            float height = any ? bounds.size.y : 1.2f;
            if (height < 0.3f || height > 5f)
            {
                Debug.LogWarning($"[MapGreyboxBuilder] El modelo mide {height:F2} m; se usa 1.2 m. Revisa la escala del FBX.");
                height = 1.2f;
            }
            float radius = Mathf.Clamp(Mathf.Max(bounds.size.x, bounds.size.z) * 0.35f, 0.15f, height * 0.5f);

            var controller = root.AddComponent<CharacterController>();
            controller.height = height;
            controller.radius = radius;
            controller.center = new Vector3(0f, height * 0.5f + 0.02f, 0f);
            controller.stepOffset = Mathf.Min(0.3f, height * 0.25f);

            var animator = visual.GetComponent<Animator>();
            if (animator == null) animator = visual.AddComponent<Animator>();
            var animatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(DefaultAnimator);
            if (animatorController != null) animator.runtimeAnimatorController = animatorController;
            animator.applyRootMotion = false;

            var chibi = root.AddComponent<ChibiController>();
            var so = new SerializedObject(chibi);
            AssignInputAction(so, "moveAction", "Move");
            AssignInputAction(so, "sprintAction", "Sprint");
            var animatorProp = so.FindProperty("animator");
            if (animatorProp != null) animatorProp.objectReferenceValue = animator;
            so.ApplyModifiedPropertiesWithoutUndo();

            EnsureInteractor(root);

            string path = $"{CharactersFolder}/{name}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            Selection.activeObject = prefab;
            Debug.Log($"[MapGreyboxBuilder] Jugador creado: {path} (alto {height:F2} m, radio {radius:F2} m).");
            return prefab;
        }

        // Las referencias a acciones son sub-assets del .inputactions llamados "Player/Move", "Player/Sprint"...
        private static void AssignInputAction(SerializedObject so, string field, string action)
        {
            var prop = so.FindProperty(field);
            if (prop == null) { Debug.LogWarning($"[MapGreyboxBuilder] {so.targetObject.GetType().Name} no tiene el campo '{field}'."); return; }

            var reference = AssetDatabase.LoadAllAssetsAtPath(InputActionsPath)
                .FirstOrDefault(o => o != null && (o.name == $"Player/{action}" || o.name.EndsWith("/" + action)));
            if (reference == null) { Debug.LogWarning($"[MapGreyboxBuilder] No encuentro la acción Player/{action} en {InputActionsPath}; asígnala a mano."); return; }
            prop.objectReferenceValue = reference;
        }

        /// <summary>Añade PlayerInteractor (con Player/Interact) al jugador si no lo tiene.</summary>
        private static PlayerInteractor EnsureInteractor(GameObject player)
        {
            var interactor = player.GetComponent<PlayerInteractor>();
            if (interactor == null) interactor = player.AddComponent<PlayerInteractor>();
            var so = new SerializedObject(interactor);
            var prop = so.FindProperty("interactAction");
            if (prop != null && prop.objectReferenceValue == null)
            {
                AssignInputAction(so, "interactAction", "Interact");
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return interactor;
        }

        // El prefab de jugador seleccionado en el Project; si no, el primero de Prefabs/Characters.
        private static GameObject FindPlayerPrefab()
        {
            if (Selection.activeObject is GameObject selected && PrefabUtility.IsPartOfPrefabAsset(selected) &&
                selected.GetComponent<ChibiController>() != null)
                return selected;

            if (!AssetDatabase.IsValidFolder(CharactersFolder)) return null;
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { CharactersFolder }))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (prefab != null && prefab.GetComponent<ChibiController>() != null) return prefab;
            }
            return null;
        }

        // ------------------------------------------------------------------ Escena

        [MenuItem("Balatruc/Mapa/Preparar escena abierta")]
        public static void SetUpOpenScene()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<RoomCatalog>(CatalogPath);
            var config = AssetDatabase.LoadAssetAtPath<MapGenerationConfig>(ConfigPath);
            if (catalog == null || config == null)
            {
                CreateGreybox();
                catalog = AssetDatabase.LoadAssetAtPath<RoomCatalog>(CatalogPath);
                config = AssetDatabase.LoadAssetAtPath<MapGenerationConfig>(ConfigPath);
            }

            var scene = EditorSceneManager.GetActiveScene();

            if (scene.name == "Boot")
            {
                SetUpBoot(scene, config);
                return;
            }

            var builder = Object.FindFirstObjectByType<MapBuilder>(FindObjectsInactive.Include);
            if (builder == null) builder = new GameObject("MapBuilder").AddComponent<MapBuilder>();

            var roomsGo = GameObject.Find("Rooms");
            if (roomsGo == null) roomsGo = new GameObject("Rooms");

            var navigator = builder.GetComponent<RoomNavigator>();
            if (navigator == null) navigator = builder.gameObject.AddComponent<RoomNavigator>();

            var camera = Camera.main != null ? Camera.main : Object.FindFirstObjectByType<Camera>();
            if (camera == null)
            {
                camera = new GameObject("Main Camera").AddComponent<Camera>();
                camera.tag = "MainCamera";
            }
            var roomCamera = camera.GetComponent<RoomCamera>();
            if (roomCamera == null) roomCamera = camera.gameObject.AddComponent<RoomCamera>();

            var chibi = Object.FindFirstObjectByType<ChibiController>(FindObjectsInactive.Include);
            if (chibi == null)
            {
                var playerPrefab = FindPlayerPrefab();
                if (playerPrefab == null) playerPrefab = CreatePlayerPrefab();
                if (playerPrefab != null)
                {
                    var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
                    var spawn = GameObject.Find("PlayerSpawn");
                    if (spawn != null) player.transform.position = spawn.transform.position;
                    chibi = player.GetComponent<ChibiController>();
                }
            }

            if (chibi != null)
            {
                var interactor = EnsureInteractor(chibi.gameObject);
                EditorUtility.SetDirty(interactor);
            }

            builder.SetUp(catalog, roomsGo.transform, navigator);
            navigator.SetUp(builder, roomCamera, chibi != null ? chibi.transform : null);

            bool sandbox = scene.name.StartsWith("Sandbox");
            if (sandbox)
            {
                var debugTool = builder.GetComponent<MapDebugTool>();
                if (debugTool == null) debugTool = builder.gameObject.AddComponent<MapDebugTool>();
                debugTool.SetUp(config, builder, navigator);
                EditorUtility.SetDirty(debugTool);
            }

            EditorUtility.SetDirty(builder);
            EditorUtility.SetDirty(navigator);
            EditorUtility.SetDirty(roomCamera);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeObject = builder.gameObject;

            Debug.Log($"[MapGreyboxBuilder] Escena '{scene.name}' preparada" +
                      (sandbox ? " con MapDebugTool. Dale a Play." : ". Prepara también Boot con este mismo menú.") +
                      (chibi != null ? $" Jugador: {chibi.name}." : ""));
        }

        /// <summary>Boot: RunManager (con la configuración del mapa) y Bootstrapper en el objeto [Boot].</summary>
        private static void SetUpBoot(UnityEngine.SceneManagement.Scene scene, MapGenerationConfig config)
        {
            var bootGo = GameObject.Find("[Boot]");
            if (bootGo == null) bootGo = new GameObject("[Boot]");

            var runManager = Object.FindFirstObjectByType<RunManager>(FindObjectsInactive.Include);
            if (runManager == null) runManager = bootGo.AddComponent<RunManager>();
            runManager.SetUp(config, 2);

            var bootstrapper = Object.FindFirstObjectByType<Bootstrapper>(FindObjectsInactive.Include);
            if (bootstrapper == null) bootstrapper = bootGo.AddComponent<Bootstrapper>();
            bootstrapper.SetUp(runManager);

            EditorUtility.SetDirty(runManager);
            EditorUtility.SetDirty(bootstrapper);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeObject = bootGo;
            Debug.Log("[MapGreyboxBuilder] Boot preparado: RunManager (2 pisos) y Bootstrapper en [Boot].");
        }

        // ------------------------------------------------------------------ Utilidades

        private static GameObject Cube(string name, Transform parent, Vector3 localPos, Vector3 size, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        private static Transform Anchor(string name, Transform parent, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
        }

        private static Material GetMaterial(string name, Color color)
        {
            string path = $"{MaterialsFolder}/M_Greybox_{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            material.color = color;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
        }
    }
}
