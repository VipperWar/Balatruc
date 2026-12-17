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
    /// Para el modo salas y pasillos: greybox de pasillo, CorridorCatalog, CorridorNavigator y CorridorCamera.
    /// </summary>
    public static class MapGreyboxBuilder
    {
        private const string MaterialsFolder = "Assets/_Balatruc/Art/Environment/Greybox/Materials";
        private const string RoomsFolder = "Assets/_Balatruc/Prefabs/Rooms/Greybox";
        private const string ContentFolder = "Assets/_Balatruc/Prefabs/Rooms/Content";
        private const string DataFolder = "Assets/_Balatruc/Content/Map";

        private const string CatalogPath = DataFolder + "/RoomCatalog_Greybox.asset";
        private const string CorridorCatalogPath = DataFolder + "/CorridorCatalog_Greybox.asset";
        private const string OptionsPanelPrefabPath = "Assets/_Balatruc/Prefabs/UI/UI_OptionsPanel.prefab";

        // Pasillo (modo salas y pasillos): estrecho y a lo largo de X.
        private const float CorridorLength = 24f;
        private const float CorridorWidth = 5f;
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

        // Guardián (subjefe): rojo de combate oscurecido. Provisional hasta que esté en el Design System §3.5.
        private static readonly Color32 GuardianColor = new Color32(0x8E, 0x1F, 0x0B, 0xFF);
        private const string GuardianRoomContentPath = ContentFolder + "/Content_Guardian.prefab";
        private const string GuardianCorridorContentPath = ContentFolder + "/Content_CorridorGuardian.prefab";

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
            var guardianContent = AssetDatabase.LoadAssetAtPath<GameObject>(GuardianRoomContentPath);
            if (guardianContent != null) catalog.SetGuardianContent(guardianContent);
            EditorUtility.SetDirty(catalog);

            LoadOrCreate<MapGenerationConfig>(ConfigPath);

            AssetDatabase.SaveAssets();
            GameContentSetup.SetUpMap(); // personajes, sobres y cofre, encima de los cubos recién hechos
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
            if (type == RoomType.Shop)
            {
                var booth = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Balatruc/Art/Environment/CabinaSueno/CabinaSueno.prefab");
                PrefabUtility.InstantiatePrefab(booth, root.transform);
            }
            else Cube("Marker", root.transform, Vector3.up * size.y * 0.5f, size, material);

            // Salida y jefe: acercarse y pulsar E (radio de interacción = trigger esférico).
            if (type == RoomType.Exit || type == RoomType.Boss)
            {
                var area = root.AddComponent<SphereCollider>();
                area.isTrigger = true;
                area.radius = 2.5f;
                area.center = Vector3.up;
                root.AddComponent<FloorExit>();
            }

            // Tienda: acercarse y pulsar E abre la interfaz (ShopStall + ShopView), con la pool de la tienda.
            if (type == RoomType.Shop) AddShopStall(root);

            // Evento: acercarse y pulsar E inicia una conversación con bloques NPC provisionales (DialogueNpc + EventRoomDirector).
            if (type == RoomType.Event) AddEventNpc(root);

            string path = $"{ContentFolder}/Content_{type}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private const string ShopPoolPath = "Assets/_Balatruc/Content/LootTables/Pool_Tienda.asset";
        private const string EventPoolPath = "Assets/_Balatruc/Content/LootTables/Pool_Eventos.asset";

        private static void AddEventNpc(GameObject root)
        {
            var area = root.AddComponent<SphereCollider>();
            area.isTrigger = true;
            area.radius = 2.6f;
            area.center = Vector3.up;
            root.AddComponent<Balatruc.Dialogue.DialogueNpc>();
            var director = root.AddComponent<Balatruc.Dialogue.EventRoomDirector>();
            var pool = AssetDatabase.LoadAssetAtPath<LootTable>(EventPoolPath);
            director.SetUp(pool);
        }

        private static void AddShopStall(GameObject root)
        {
            var area = root.AddComponent<SphereCollider>();
            area.isTrigger = true;
            area.radius = 2.5f;
            area.center = Vector3.up;
            var stall = root.AddComponent<ShopStall>();
            var pool = AssetDatabase.LoadAssetAtPath<LootTable>(ShopPoolPath);
            if (pool == null) Debug.LogWarning($"[Greybox] No encuentro {ShopPoolPath}: la tienda saldrá vacía.");
            stall.SetUp(pool);
        }

        /// <summary>Añade el puesto de la tienda (ShopStall) al Content_Shop que ya existe, sin regenerar nada más.</summary>
        [MenuItem("Balatruc/Mapa/Hacer interactuable la tienda (greybox)")]
        public static void AddShopStallToExistingPrefab()
        {
            string path = $"{ContentFolder}/Content_{RoomType.Shop}.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            if (root == null) { Debug.LogError($"[Greybox] No existe {path}"); return; }
            try
            {
                if (root.GetComponent<ShopStall>() == null) AddShopStall(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                Debug.Log($"[Greybox] Tienda interactuable: {path}");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        // ------------------------------------------------------------------ Guardián

        /// <summary>
        /// Contenido del guardián (subjefe) para los dos modos, sin tocar las salas ni los pasillos:
        /// Content_Guardian en la sala (sala a sala) y Content_CorridorGuardian en el pasillo que lleva a ella.
        /// </summary>
        [MenuItem("Balatruc/Mapa/Crear contenido del guardián")]
        public static void CreateGuardianContent()
        {
            foreach (var folder in new[] { MaterialsFolder, ContentFolder, DataFolder }) EnsureFolder(folder);
            var material = GetMaterial("Room_Guardian", GuardianColor);

            var root = new GameObject("Content_Guardian");
            Cube("Marker", root.transform, Vector3.up * 1.25f, new Vector3(1.8f, 2.5f, 1.8f), material);
            var roomContent = PrefabUtility.SaveAsPrefabAsset(root, GuardianRoomContentPath);
            Object.DestroyImmediate(root);

            var roomCatalog = AssetDatabase.LoadAssetAtPath<RoomCatalog>(CatalogPath);
            if (roomCatalog != null)
            {
                roomCatalog.SetGuardianContent(roomContent);
                EditorUtility.SetDirty(roomCatalog);
            }

            var corridorCatalog = AssetDatabase.LoadAssetAtPath<CorridorCatalog>(CorridorCatalogPath);
            if (corridorCatalog != null)
            {
                var duel = CreateCorridorDuelPrefab("Content_CorridorGuardian", material,
                                                    GetMaterial("Corridor_Barrier", new Color(0.88f, 0.29f, 0.12f)),
                                                    new Vector3(1.3f, 2.4f, 1.3f));
                corridorCatalog.SetUp(corridorCatalog.Shapes, corridorCatalog.CombatContent, duel);
                EditorUtility.SetDirty(corridorCatalog);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[MapGreyboxBuilder] Contenido del guardián creado: {GuardianRoomContentPath} y {GuardianCorridorContentPath}.");
        }

        // ------------------------------------------------------------------ Pasillo

        /// <summary>
        /// Crea el pasillo gris (24 × 5 m, a lo largo de X), el contenido del duelo de pasillo y el catálogo de pasillos.
        /// No toca los prefabs de sala ni su catálogo.
        /// </summary>
        [MenuItem("Balatruc/Mapa/Crear greybox de pasillo")]
        public static void CreateCorridorGreybox()
        {
            foreach (var folder in new[] { MaterialsFolder, RoomsFolder, ContentFolder, DataFolder }) EnsureFolder(folder);

            var floor = GetMaterial("Floor", new Color(0.55f, 0.55f, 0.58f));
            var wall = GetMaterial("Wall", new Color(0.78f, 0.78f, 0.80f));
            var doorMat = GetMaterial("Door", new Color(0.30f, 0.75f, 0.95f));
            var layers = new[]
            {
                GetMaterial("Corridor_Near", new Color(0.62f, 0.66f, 0.74f)),
                GetMaterial("Corridor_Mid", new Color(0.45f, 0.50f, 0.62f)),
                GetMaterial("Corridor_Far", new Color(0.30f, 0.35f, 0.50f)),
            };

            var corridor = CreateCorridorPrefab("Corridor_Greybox", floor, wall, doorMat, layers);
            var barrier = GetMaterial("Corridor_Barrier", new Color(0.88f, 0.29f, 0.12f));
            var duel = CreateCorridorDuelPrefab("Content_CorridorDuel", GetMaterial($"Room_{RoomType.Combat}", RoomColors[RoomType.Combat]),
                                                barrier, new Vector3(0.8f, 1.6f, 0.8f));
            var guardianDuel = CreateCorridorDuelPrefab("Content_CorridorGuardian", GetMaterial("Room_Guardian", GuardianColor),
                                                        barrier, new Vector3(1.3f, 2.4f, 1.3f));

            var catalog = LoadOrCreate<CorridorCatalog>(CorridorCatalogPath);
            catalog.SetUp(new[] { corridor }, duel, guardianDuel);
            EditorUtility.SetDirty(catalog);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeObject = catalog;
            Debug.Log($"[MapGreyboxBuilder] Greybox de pasillo creado: {RoomsFolder}/Corridor_Greybox.prefab y {CorridorCatalogPath}.");
        }

        private static GameObject CreateCorridorPrefab(string name, Material floorMat, Material wallMat, Material doorMat, Material[] layerMats)
        {
            const float half = CorridorLength * 0.5f, depth = CorridorWidth * 0.5f;

            var root = new GameObject(name);
            var corridor = root.AddComponent<CorridorController>();

            Cube("Floor", root.transform, new Vector3(0f, -0.1f, 0f), new Vector3(CorridorLength, 0.2f, CorridorWidth), floorMat).isStatic = true;

            // Fondo (+Z): pared visible, más baja que la vista para que se vean las capas de detrás.
            Cube("Wall_Back", root.transform, new Vector3(0f, WallHeight * 0.5f, depth + WallThickness * 0.5f),
                 new Vector3(CorridorLength, WallHeight, WallThickness), wallMat).isStatic = true;

            // Frente (−Z) y extremos: solo colisión; la cámara casi lateral los atravesaría.
            Blocker("Wall_Front", root.transform, new Vector3(0f, WallHeight * 0.5f, -depth - WallThickness * 0.5f),
                    new Vector3(CorridorLength, WallHeight, WallThickness));
            Blocker("Wall_StartEnd", root.transform, new Vector3(-half - WallThickness * 0.5f, WallHeight * 0.5f, 0f),
                    new Vector3(WallThickness, WallHeight, CorridorWidth));
            Blocker("Wall_EndEnd", root.transform, new Vector3(half + WallThickness * 0.5f, WallHeight * 0.5f, 0f),
                    new Vector3(WallThickness, WallHeight, CorridorWidth));

            CreateCorridorExit(root.transform, CorridorEnd.Start, -half, doorMat);
            CreateCorridorExit(root.transform, CorridorEnd.End, half, doorMat);

            // Capas de fondo con paralaje: cuanto más lejos, más grandes y más se mueven con la cámara.
            var background = new GameObject("Background").transform;
            background.SetParent(root.transform, false);
            CreateParallaxLayer(background, "Layer_Near", depth + 1.5f, 0.25f, CorridorLength * 1.6f, 6f, 3f, layerMats[0], 3f);
            CreateParallaxLayer(background, "Layer_Mid", depth + 6f, 0.5f, CorridorLength * 2f, 8f, 4f, layerMats[1], 5f);
            CreateParallaxLayer(background, "Layer_Far", depth + 14f, 0.75f, CorridorLength * 2.5f, 10f, 5f, layerMats[2], 8f);

            var start = Anchor("StartSpawn", root.transform, new Vector3(-half + 2.5f, 0f, 0f));
            var end = Anchor("EndSpawn", root.transform, new Vector3(half - 2.5f, 0f, 0f));
            var encounter = Anchor("EncounterAnchor", root.transform, Vector3.zero);
            var focus = Anchor("CameraFocus", root.transform, Vector3.zero);
            corridor.SetUp(CorridorLength, start, end, encounter, focus);

            string path = $"{RoomsFolder}/{name}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void CreateCorridorExit(Transform root, CorridorEnd end, float x, Material doorMat)
        {
            float inward = end == CorridorEnd.Start ? 1f : -1f;
            var go = new GameObject($"Exit_{end}");
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(x + inward * 0.6f, 0f, 0f);

            var trigger = go.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = Vector3.up;
            trigger.size = new Vector3(1f, 2f, CorridorWidth);
            go.AddComponent<CorridorExitTrigger>().SetUp(end);

            // Señal en el suelo, del color de las puertas abiertas (sin colisión).
            var mark = Cube("Mark", go.transform, new Vector3(inward * 0.4f, 0.01f, 0f), new Vector3(1.5f, 0.02f, CorridorWidth), doorMat);
            Object.DestroyImmediate(mark.GetComponent<Collider>());
        }

        private static void CreateParallaxLayer(Transform parent, string name, float z, float factor, float width, float height,
                                                float centerY, Material material, float postSpacing)
        {
            var layer = new GameObject(name);
            layer.transform.SetParent(parent, false);
            layer.transform.localPosition = new Vector3(0f, 0f, z);
            layer.AddComponent<ParallaxLayer>().SetUp(factor);

            var panel = Cube("Panel", layer.transform, new Vector3(0f, centerY, 0f), new Vector3(width, height, 0.1f), material);
            Object.DestroyImmediate(panel.GetComponent<Collider>());

            // Postes delante del panel: dan referencia para que se note el paralaje en el greybox.
            for (float px = -width * 0.5f + postSpacing * 0.5f; px < width * 0.5f; px += postSpacing)
            {
                var post = Cube("Post", layer.transform, new Vector3(px, centerY, -0.2f), new Vector3(0.4f, height * 0.9f, 0.1f), material);
                Object.DestroyImmediate(post.GetComponent<Collider>());
            }
        }

        /// <summary>Duelo de pasillo provisional: rival, barrera que corta el paso y trigger que es el radio para retarle (E).</summary>
        private static GameObject CreateCorridorDuelPrefab(string name, Material rivalMat, Material barrierMat, Vector3 rivalSize)
        {
            var root = new GameObject(name);
            var area = root.AddComponent<BoxCollider>();
            area.isTrigger = true;
            area.center = Vector3.up;
            area.size = new Vector3(6f, 2f, CorridorWidth);

            // El rival se coloca del lado por el que llega el jugador (CorridorDuel usa el valor absoluto de X).
            var rival = Cube("Rival", root.transform, new Vector3(0.6f + rivalSize.x * 0.5f, rivalSize.y * 0.5f, 1.2f), rivalSize, rivalMat);
            Object.DestroyImmediate(rival.GetComponent<Collider>());

            var barrier = Cube("Barrier", root.transform, new Vector3(0f, WallHeight * 0.5f, 0f), new Vector3(0.3f, WallHeight, CorridorWidth), barrierMat);

            barrier.GetComponent<MeshRenderer>().enabled = false;
            root.AddComponent<CorridorDuel>().SetUp(barrier, rival);

            string path = $"{ContentFolder}/{name}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>Collider sólido sin malla.</summary>
        private static void Blocker(string name, Transform parent, Vector3 localPos, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.AddComponent<BoxCollider>().size = size;
            go.isStatic = true;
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

            // Modo salas y pasillos: navegador y cámara de pasillo (solo se activan si la run lo pide).
            var corridorCatalog = AssetDatabase.LoadAssetAtPath<CorridorCatalog>(CorridorCatalogPath);
            if (corridorCatalog == null)
            {
                CreateCorridorGreybox();
                corridorCatalog = AssetDatabase.LoadAssetAtPath<CorridorCatalog>(CorridorCatalogPath);
            }
            if (AssetDatabase.LoadAssetAtPath<GameObject>(GuardianRoomContentPath) == null ||
                AssetDatabase.LoadAssetAtPath<GameObject>(GuardianCorridorContentPath) == null)
                CreateGuardianContent();

            var corridorNavigator = builder.GetComponent<CorridorNavigator>();
            if (corridorNavigator == null) corridorNavigator = builder.gameObject.AddComponent<CorridorNavigator>();
            var corridorCamera = camera.GetComponent<CorridorCamera>();
            if (corridorCamera == null) corridorCamera = camera.gameObject.AddComponent<CorridorCamera>();
            var corridorsGo = GameObject.Find("Corridors");
            if (corridorsGo == null) corridorsGo = new GameObject("Corridors");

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

            // Los greybox son solo para empezar: si la escena ya tiene sus catálogos (p. ej. el colegio), se respetan.
            var current = new SerializedObject(builder);
            if (current.FindProperty("catalog").objectReferenceValue is RoomCatalog ownRooms) catalog = ownRooms;
            if (current.FindProperty("corridorCatalog").objectReferenceValue is CorridorCatalog ownCorridors) corridorCatalog = ownCorridors;
            builder.SetUp(catalog, roomsGo.transform, navigator);
            builder.SetUpCorridors(corridorCatalog, corridorNavigator, corridorsGo.transform);

            // Menú de pausa (Esc), con el prefab de opciones si existe.
            var pause = builder.GetComponent<PauseMenu>();
            if (pause == null) pause = builder.gameObject.AddComponent<PauseMenu>();
            pause.SetUp(builder, AssetDatabase.LoadAssetAtPath<Balatruc.MainMenu.OptionsPanel>(OptionsPanelPrefabPath));
            EditorUtility.SetDirty(pause);

            // HUD de exploración: semilla y piso, ESC, TAB, M, mapa (M) y brújula.
            var minimap = builder.GetComponent<MinimapView>();
            if (minimap == null) minimap = builder.gameObject.AddComponent<MinimapView>();
            minimap.SetUp(builder);
            var compass = builder.GetComponent<CompassView>();
            if (compass == null) compass = builder.gameObject.AddComponent<CompassView>();
            compass.SetUp(builder, minimap);
            var hud = builder.GetComponent<ExplorationHud>();
            if (hud == null) hud = builder.gameObject.AddComponent<ExplorationHud>();
            hud.SetUp(builder, minimap, compass);
            EditorUtility.SetDirty(minimap);
            EditorUtility.SetDirty(compass);
            EditorUtility.SetDirty(hud);
            navigator.SetUp(builder, roomCamera, chibi != null ? chibi.transform : null);
            corridorNavigator.SetUp(builder, navigator, corridorCamera);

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
            EditorUtility.SetDirty(corridorNavigator);
            EditorUtility.SetDirty(corridorCamera);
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
