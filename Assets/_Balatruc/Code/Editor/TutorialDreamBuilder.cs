using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Balatruc.Core.Map;
using Balatruc.Data;
using Balatruc.Map;
using Balatruc.Presentation.Vfx;
using Balatruc.Tutorial;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace Balatruc.EditorTools
{
    /// <summary>
    /// Balatruc > Tutorial > Crear o actualizar el sueño: todo el tutorial «El sueño del Truc» (GDD 7.2) de una vez.
    ///   · Texturas y materiales con la paleta del sueño (Design System §3.7): noche, azul noche, lavanda y oro viejo,
    ///     con el crema, la tinta y el oro del núcleo.
    ///   · Cuatro islas flotantes (una por sala de TutorialLayout), sin paredes: bordes con colliders invisibles y un
    ///     velo lavanda que aparece al acercarse. Las puertas son marcos con un haz de luz blanca tenue abajo.
    ///   · Pasillos del sueño para el modo salas y pasillos (el último, más largo y con obstáculos para explorar).
    ///   · Contenido de cada sala (carta, duelos provisionales, corona, avión de papel) y del duelo de pasillo.
    ///   · Niebla (Art/VFX/Niebla): el prefab VFX_Niebla en cada isla y dos capas de pie en cada pasillo.
    ///   · Catálogos con las salas y pasillos fijos, y la escena Scenes/Tutorial.unity preparada y en el build.
    /// Se puede repetir: sobrescribe los prefabs y vuelve a preparar la escena sin duplicar objetos.
    /// </summary>
    public static class TutorialDreamBuilder
    {
        private const string ArtFolder = "Assets/_Balatruc/Art/Environment/Dream";
        private const string MaterialsFolder = ArtFolder + "/Materials";
        private const string TexturesFolder = ArtFolder + "/Textures";
        // PNG de nubes con transparencia (de Blender). Cada uno da un material; se pueden añadir más.
        private const string CloudTexturesFolder = TexturesFolder + "/Clouds";
        // Cuántas nubes, tamaños y colores: se ajustan en este asset (también en Play) y la herramienta no los pisa.
        // Copias de las nubes a poca resolución: estiradas se ven desenfocadas (falso desenfoque por distancia).
        private const string CloudBlurFolder = TexturesFolder + "/CloudsBlur";
        // Nubes del marco de los pasillos: siluetas oscuras ya desenfocadas en Blender (no pasan por CloudsBlur).
        private const string CloudFrameFolder = TexturesFolder + "/CloudsFrame";
        private const int CloudBlurSize = 128;
        private const string CloudSettingsPath = ArtFolder + "/DreamCloudSettings.asset";
        private const string RoomsFolder = "Assets/_Balatruc/Prefabs/Rooms/Dream";
        private const string ContentFolder = RoomsFolder + "/Content";
        private const string DataFolder = "Assets/_Balatruc/Content/Map/Tutorial";
        private const string RoomCatalogPath = DataFolder + "/RoomCatalog_Tutorial.asset";
        private const string CorridorCatalogPath = DataFolder + "/CorridorCatalog_Tutorial.asset";
        private const string ScenePath = "Assets/_Balatruc/Scenes/Tutorial.unity";
        private const string FogPrefabPath = "Assets/_Balatruc/Prefabs/VFX/VFX_Niebla.prefab";
        private const string FogCorridorMaterialPath = "Assets/_Balatruc/Art/VFX/Niebla/Materials/M_Niebla_Pasillo.mat";
        // Cuánto cubre la niebla respecto a la isla o al pasillo (1 = justo; 1,1 = un 10 % más).
        private const float FogCoverage = 1.1f;

        // Islas más grandes que la vista: la cámara de sala las recorre siguiendo al jugador.
        private static readonly Vector2 Cell = new Vector2(22.5f, 15f); // 30 × 20 reducido un 25 %
        private const float DoorWidth = 3f;
        private const float BeamHeight = 1.4f;   // el haz solo ocupa la parte de abajo del marco
        private const float FrameHeight = 3f;
        private const float FrameDepth = 0.36f;  // grosor del marco (el del dintel)
        private const float BoundaryHeight = 3f;
        private const float CorridorWidth = 6f;

        // Cámara del tutorial (salas): más cenital que la de 20° y siguiendo al jugador.
        private const float RoomPitch = 35f;
        private const float RoomVisibleWidth = 18f;
        // Inclinación por defecto de CorridorCamera: solo orienta las nubes del pasillo en el editor.
        private const float CorridorPitch = 5f;

        // ------------------------------------------------------------------ Paleta (Design System §3.1 y §3.7)

        private static readonly Color Noche = Hex(0x2E3560);
        private static readonly Color AzulNoche = Hex(0x516796);
        private static readonly Color Lavanda = Hex(0xCFB7DB);
        private static readonly Color OroViejo = Hex(0xC6A363);
        private static readonly Color Tinta = Hex(0x032027);
        private static readonly Color Crema = Hex(0xFBEBC9);
        private static readonly Color Marfil = Hex(0xFFF8EC);
        private static readonly Color Oro = Hex(0xF9AC13);
        private static readonly Color Naranja = Hex(0xEF7D1A);
        private static readonly Color Rojo = Hex(0xE04A1F);
        private static readonly Color Madera = Hex(0x5A3E1D);
        private static readonly Color Garbanzo = Hex(0xECC478);
        private static readonly Color Especial = Hex(0x8A5BC4);
        private static readonly Color Marino = Hex(0x222D4C);
        private static readonly Color AzulRecreo = Hex(0x0C7FC7);

        private sealed class Palette
        {
            public Material card, cardBack, rim, edge, wood, gold, red, plane, special, navy, chickpea;
            public Material beam, veil, mote, sky, barrier;
            public Material[] clouds; // uno por textura de Textures/Clouds (blancos: el color lo pone DreamCloud)
            public Material cloudSea; // bruma bajo el puente de los pasillos
            public DreamCloudSettings cloudSettings;
        }

        // Colores de las nubes, por turnos: lavanda clara, lavanda rosada y lavanda azulada. Las texturas son grises
        // (≈ 0,8), así que los colores van claros y un poco por encima de 1 (HDR) para que no queden grisáceas.
        private static readonly Color[] CloudTints =
        {
            Bright(Color.Lerp(Lavanda, Marfil, 0.5f), 1.2f),
            Bright(Color.Lerp(Lavanda, Crema, 0.35f), 1.2f),
            Bright(Color.Lerp(AzulNoche, Lavanda, 0.8f), 1.15f),
        };

        private static Color Bright(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, 1f);

        // ------------------------------------------------------------------ Menú

        [MenuItem("Balatruc/Tutorial/Crear o actualizar el sueño")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            foreach (var folder in new[] { MaterialsFolder, TexturesFolder, RoomsFolder, ContentFolder, DataFolder }) EnsureFolder(folder);
            var p = CreatePalette();
            p.cloudSettings = CloudSettings(p.clouds, BlurredCloudMaterials(), p.cloudSea);

            // Salas (ids de TutorialLayout) y su contenido.
            var dream = CreateIsland("Island_Dream", p, seed: 11, startOffset: new Vector3(0f, 0f, -3f));
            var firstDuel = CreateIsland("Island_FirstDuel", p, seed: 23, startOffset: new Vector3(-6f, 0f, -3f));
            var crown = CreateIsland("Island_Crown", p, seed: 37, startOffset: new Vector3(0f, 0f, -4f));
            var practice = CreateIsland("Island_Practice", p, seed: 41, startOffset: new Vector3(-6f, 0f, -4f));

            var rooms = new List<RoomCatalog.FixedRoom>
            {
                new RoomCatalog.FixedRoom(TutorialLayout.DreamId, dream, CreateDreamContent(p)),
                new RoomCatalog.FixedRoom(TutorialLayout.FirstDuelId, firstDuel, CreateFirstDuelContent(p, withRival: true),
                                          CreateFirstDuelContent(p, withRival: false)),
                new RoomCatalog.FixedRoom(TutorialLayout.CrownId, crown, CreateCrownContent(p)),
                new RoomCatalog.FixedRoom(TutorialLayout.PracticeId, practice, CreatePracticeContent(p)),
            };

            var roomCatalog = LoadOrCreate<RoomCatalog>(RoomCatalogPath);
            roomCatalog.SetUp(Cell, new[] { dream, firstDuel, crown, practice }, Array.Empty<RoomCatalog.TypedContent>());
            roomCatalog.SetFixedRooms(rooms);
            EditorUtility.SetDirty(roomCatalog);

            // Pasillos (ids de CorridorPlanner sobre TutorialLayout: 0 Sueño→Duelo, 1 Duelo→Corona, 2 Corona→Práctica).
            var shortCorridor = CreateCorridor("Corridor_Dream_Short", p, 28f, seed: 5, backdropCards: new[] { -4f });
            var longCorridor = CreateCorridor("Corridor_Dream_Long", p, 46f, seed: 9, backdropCards: new[] { -12f, -3f, 7f, 15f });
            var corridorCatalog = LoadOrCreate<CorridorCatalog>(CorridorCatalogPath);
            corridorCatalog.SetUp(new[] { shortCorridor }, CreateCorridorDuelContent(p));
            corridorCatalog.SetFixedShapes(new[]
            {
                new CorridorCatalog.FixedCorridor(0, shortCorridor),
                new CorridorCatalog.FixedCorridor(1, shortCorridor),
                new CorridorCatalog.FixedCorridor(2, longCorridor),
            });
            EditorUtility.SetDirty(corridorCatalog);

            AssetDatabase.SaveAssets();
            GameContentSetup.SetUpTutorial(); // Reyes, Trufa y rivales, encima de los prefabs recién hechos
            SetUpScene(p, roomCatalog, corridorCatalog);
            AssetDatabase.SaveAssets();
            Debug.Log($"[TutorialDreamBuilder] Sueño creado: {RoomsFolder}, {DataFolder} y {ScenePath}. " +
                      "Dale a Play en la escena Tutorial (P cambia de modo de mapa) o empieza desde Boot.");
        }

        // ------------------------------------------------------------------ Escena

        private static void SetUpScene(Palette p, RoomCatalog roomCatalog, CorridorCatalog corridorCatalog)
        {
            var scene = File.Exists(ScenePath)
                ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Luz y ambiente del sueño: luz de lámpara cálida y ambiente azul lavanda, sin niebla (el cielo es un plano).
            var light = Object.FindObjectsByType<Light>(FindObjectsSortMode.None)
                .FirstOrDefault(l => !l.GetComponent<Balatruc.Presentation.Rendering.CorridorRimLight>());
            if (light == null)
            {
                light = new GameObject("Dream Light").AddComponent<Light>();
                light.type = LightType.Directional;
            }
            light.color = Color.Lerp(Crema, Lavanda, 0.25f);
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;
            RenderSettings.fog = false;
            RenderSettings.skybox = null;

            // Cámara propia (con AudioListener: Tutorial sustituye a Map) antes de preparar el mapa.
            var camera = Camera.main != null ? Camera.main : Object.FindFirstObjectByType<Camera>();
            if (camera == null)
            {
                camera = new GameObject("Main Camera").AddComponent<Camera>();
                camera.tag = "MainCamera";
            }
            if (camera.GetComponent<AudioListener>() == null) camera.gameObject.AddComponent<AudioListener>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Noche;
            camera.farClipPlane = 800f;
            EnsureSky(camera, p);

            // Lo común de cualquier escena de mapa (MapBuilder, navegadores, cámaras, jugador, pausa y HUD)...
            MapGreyboxBuilder.SetUpOpenScene();

            // Dirección de la luz, ambiente, contraluz y sombras: los mismos que en Tutorial_PruebaModelos.
            RenderingSetup.ConfigureOpenScene(RenderingSetup.Dream);

            // ...con los catálogos del sueño y la cámara del tutorial.
            var builder = Object.FindFirstObjectByType<MapBuilder>(FindObjectsInactive.Include);
            var navigator = builder.GetComponent<RoomNavigator>();
            var corridorNavigator = builder.GetComponent<CorridorNavigator>();
            var roomsRoot = GameObject.Find("Rooms");
            var corridorsRoot = GameObject.Find("Corridors");
            builder.SetUp(roomCatalog, roomsRoot != null ? roomsRoot.transform : null, navigator);
            builder.SetUpCorridors(corridorCatalog, corridorNavigator, corridorsRoot != null ? corridorsRoot.transform : null);
            EditorUtility.SetDirty(builder);

            var roomCamera = camera.GetComponent<RoomCamera>();
            if (roomCamera != null)
            {
                roomCamera.SetUp(RoomPitch, RoomVisibleWidth, follow: true, hideSideWall: false);
                EditorUtility.SetDirty(roomCamera);
            }

            // Red contra caídas: el jugador vuelve a su último punto firme.
            var chibi = Object.FindFirstObjectByType<ChibiController>(FindObjectsInactive.Include);
            if (chibi != null && chibi.GetComponent<LastSafeGround>() == null)
            {
                chibi.gameObject.AddComponent<LastSafeGround>();
                EditorUtility.SetDirty(chibi.gameObject);
            }

            var director = Object.FindFirstObjectByType<TutorialDirector>(FindObjectsInactive.Include);
            if (director == null) director = new GameObject("TutorialDirector").AddComponent<TutorialDirector>();
            director.SetUp(builder);
            EditorUtility.SetDirty(director);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuild(ScenePath);
            Selection.activeObject = director.gameObject;
        }

        /// <summary>Cielo: plano lejano hijo de la cámara con el degradado noche → azul noche → lavanda.</summary>
        private static void EnsureSky(Camera camera, Palette p)
        {
            var existing = camera.transform.Find("DreamSky");
            var sky = existing != null ? existing.gameObject : GameObject.CreatePrimitive(PrimitiveType.Quad);
            sky.name = "DreamSky";
            Object.DestroyImmediate(sky.GetComponent<Collider>());
            sky.transform.SetParent(camera.transform, false);
            sky.transform.localPosition = new Vector3(0f, 0f, 600f);
            sky.transform.localRotation = Quaternion.identity;
            sky.transform.localScale = new Vector3(260f, 150f, 1f);
            var r = sky.GetComponent<MeshRenderer>();
            r.sharedMaterial = p.sky;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        private static void AddToBuild(string path)
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Any(s => s.path == path)) return;
            scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // ------------------------------------------------------------------ Islas (salas)

        /// <summary>
        /// Isla flotante del tamaño de la celda: naipe crema con canto oro viejo y contorno tinta, sin paredes.
        /// Cuatro huecos de puerta (MapBuilder abre los que tienen sala al otro lado). Bordes invisibles con velo.
        /// </summary>
        private static GameObject CreateIsland(string name, Palette p, int seed, Vector3 startOffset)
        {
            var rng = new Random(seed);
            var root = new GameObject(name);
            var room = root.AddComponent<RoomController>();

            // Suelo: naipe gigante. Debajo, el canto (oro viejo) y el contorno (tinta) un poco más grandes.
            var floor = Cube("Floor_Card", root.transform, new Vector3(0f, -0.15f, 0f), new Vector3(Cell.x, 0.3f, Cell.y), p.card);
            floor.isStatic = true;
            NoCollider(Cube("Floor_Rim", root.transform, new Vector3(0f, -0.33f, 0f), new Vector3(Cell.x + 0.5f, 0.12f, Cell.y + 0.5f), p.rim));
            NoCollider(Cube("Floor_Edge", root.transform, new Vector3(0f, -0.48f, 0f), new Vector3(Cell.x + 0.8f, 0.2f, Cell.y + 0.8f), p.edge));
            NoCollider(Cube("Floor_Back", root.transform, new Vector3(0f, -1.1f, 0f), new Vector3(Cell.x - 2f, 1f, Cell.y - 2f), p.cardBack));
            // Marco interior dibujado en el naipe (como las esquinas de una carta).
            Inlay(root.transform, p, Cell.x - 3f, Cell.y - 3f);

            var boundary = new GameObject("Boundary").transform;
            boundary.SetParent(root.transform, false);
            var veils = new List<Renderer>();
            foreach (var direction in DirectionExtensions.All) CreateIslandSide(root.transform, boundary, direction, p, veils);
            root.AddComponent<BoundaryHint>().SetUp(veils.ToArray(), new Color(Lavanda.r, Lavanda.g, Lavanda.b, 0.6f), 3f);

            CreateDecor(root.transform, p, rng, Cell);
            CreateMotes(root.transform, p, new Vector3(Cell.x, 3f, Cell.y));
            AddRoomFog(root.transform);

            var content = Anchor("ContentAnchor", root.transform, new Vector3(0f, 0f, 1f));
            var focus = Anchor("CameraFocus", root.transform, Vector3.zero);
            var start = Anchor("StartPoint", root.transform, startOffset);
            room.SetUp(content, focus, start);
            SetCameraSideRenderers(room, floor.GetComponent<Renderer>());

            return SavePrefab(root, $"{RoomsFolder}/{name}.prefab");
        }

        /// <summary>Un lado de la isla: dos tramos de borde invisible con velo y, en el centro, la puerta.</summary>
        private static void CreateIslandSide(Transform room, Transform boundary, Direction direction, Palette p, List<Renderer> veils)
        {
            bool alongX = direction == Direction.North || direction == Direction.South;
            float length = alongX ? Cell.x : Cell.y;
            var offset = direction.Offset();
            var outward = new Vector3(offset.x, 0f, offset.y);
            var along = alongX ? Vector3.right : Vector3.forward;
            var edge = new Vector3(outward.x * Cell.x * 0.5f, 0f, outward.z * Cell.y * 0.5f);

            Vector3 Size(float a, float h, float across) => alongX ? new Vector3(a, h, across) : new Vector3(across, h, a);

            float segment = (length - DoorWidth) * 0.5f;
            foreach (int side in new[] { -1, 1 })
            {
                var center = edge + along * side * (DoorWidth * 0.5f + segment * 0.5f);
                Blocker($"Edge_{direction}_{(side < 0 ? "A" : "B")}", boundary, center + outward * 0.25f + Vector3.up * BoundaryHeight * 0.5f,
                        Size(segment, BoundaryHeight, 0.5f));
                veils.Add(Veil($"Veil_{direction}_{(side < 0 ? "A" : "B")}", boundary, center, alongX, segment, p));
            }

            // Puerta: abierta = marco con haz de luz; cerrada o sin sala = borde invisible con velo, como el resto.
            var doorGo = new GameObject($"Door_{direction}");
            doorGo.transform.SetParent(room, false);
            doorGo.transform.localPosition = edge;

            var trigger = doorGo.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = Vector3.up;
            trigger.size = Size(DoorWidth, 2f, 1f);

            var wall = new GameObject("Closed");
            wall.transform.SetParent(doorGo.transform, false);
            var wallCollider = wall.AddComponent<BoxCollider>();
            wallCollider.center = outward * 0.25f + Vector3.up * BoundaryHeight * 0.5f;
            wallCollider.size = Size(DoorWidth, BoundaryHeight, 0.5f);
            veils.Add(Veil("Veil", wall.transform, Vector3.zero, alongX, DoorWidth, p));

            var open = DoorFrame(doorGo.transform, alongX, p);
            var spawn = Anchor("Spawn", doorGo.transform, -outward * 2.5f);

            var door = doorGo.AddComponent<RoomTransitionTrigger>();
            door.SetUp(direction, open, wall, null, spawn, trigger);
            door.Configure(DoorState.Wall);
        }

        /// <summary>
        /// Marco de puerta con haz de luz blanca tenue solo en la parte de abajo: dos postes tinta, dintel oro viejo y
        /// dos planos de luz cruzados (así el haz se ve desde la cámara en las puertas de cualquier lado).
        /// </summary>
        private static GameObject DoorFrame(Transform parent, bool alongX, Palette p)
        {
            var root = new GameObject("Open");
            root.transform.SetParent(parent, false);
            var along = alongX ? Vector3.right : Vector3.forward;

            foreach (int side in new[] { -1, 1 })
                NoCollider(Cube($"Post_{(side < 0 ? "A" : "B")}", root.transform, along * side * (DoorWidth * 0.5f + 0.14f) + Vector3.up * FrameHeight * 0.5f,
                                new Vector3(0.28f, FrameHeight, 0.28f), p.edge));
            NoCollider(Cube("Lintel", root.transform, Vector3.up * (FrameHeight + 0.12f),
                            alongX ? new Vector3(DoorWidth + 0.84f, 0.24f, 0.36f) : new Vector3(0.36f, 0.24f, DoorWidth + 0.84f), p.rim));

            // Dos planos en cruz para que el haz se vea desde cualquier lado: uno ocupa el hueco de la puerta y el otro,
            // de canto, solo el grosor del marco (antes medía lo mismo que la puerta y salía hacia fuera en horizontal).
            var beams = new List<Renderer>();
            for (int i = 0; i < 2; i++)
            {
                float width = i == 0 ? DoorWidth : FrameDepth;
                var quad = Quad($"Beam_{i}", root.transform, Vector3.up * BeamHeight * 0.5f,
                                Quaternion.Euler(0f, (alongX ? 0f : 90f) + i * 90f, 0f), new Vector3(width, BeamHeight, 1f), p.beam);
                beams.Add(quad.GetComponent<Renderer>());
            }
            root.AddComponent<DoorBeam>().SetUp(beams.ToArray(), new Color(1f, 1f, 1f, 0.35f));
            return root;
        }

        private static Renderer Veil(string name, Transform parent, Vector3 localPos, bool alongX, float length, Palette p)
        {
            var quad = Quad(name, parent, localPos + Vector3.up * 1.1f, Quaternion.Euler(0f, alongX ? 0f : 90f, 0f),
                            new Vector3(length, 2.2f, 1f), p.veil);
            var r = quad.GetComponent<Renderer>();
            r.enabled = false; // BoundaryHint lo muestra al acercarse
            return r;
        }

        /// <summary>Filete interior del naipe: cuatro tiras oro viejo a ras de suelo, sin colisión.</summary>
        private static void Inlay(Transform parent, Palette p, float w, float d)
        {
            const float t = 0.18f, y = 0.005f;
            NoCollider(Cube("Inlay_N", parent, new Vector3(0f, y, d * 0.5f), new Vector3(w, 0.01f, t), p.rim));
            NoCollider(Cube("Inlay_S", parent, new Vector3(0f, y, -d * 0.5f), new Vector3(w, 0.01f, t), p.rim));
            NoCollider(Cube("Inlay_E", parent, new Vector3(w * 0.5f, y, 0f), new Vector3(t, 0.01f, d), p.rim));
            NoCollider(Cube("Inlay_W", parent, new Vector3(-w * 0.5f, y, 0f), new Vector3(t, 0.01f, d), p.rim));
        }

        /// <summary>Atrezo flotante fuera del borde: naipes, nubes y garbanzos. Sin colisión.</summary>
        private static void CreateDecor(Transform parent, Palette p, Random rng, Vector2 area)
        {
            var decor = new GameObject("Decor").transform;
            decor.SetParent(parent, false);

            for (int i = 0; i < 10; i++)
            {
                var pos = OutsideRing(rng, area, 3f, 10f, -3f, 6f);
                var card = new GameObject($"FloatingCard_{i}").transform;
                card.SetParent(decor, false);
                card.localPosition = pos;
                card.localRotation = Quaternion.Euler(Range(rng, -25f, 25f), Range(rng, 0f, 360f), Range(rng, -40f, 40f));
                float s = Range(rng, 1.2f, 3f);
                NoCollider(Cube("Face", card, Vector3.zero, new Vector3(s, s * 1.5f, 0.06f), p.card));
                NoCollider(Cube("Edge", card, new Vector3(0f, 0f, 0.04f), new Vector3(s + 0.12f, s * 1.5f + 0.12f, 0.04f), p.edge));
                if (i % 3 == 0) NoCollider(Cube("Suit", card, new Vector3(0f, 0f, -0.04f), new Vector3(s * 0.35f, s * 0.35f, 0.02f),
                                                i % 2 == 0 ? p.gold : p.red));
                card.gameObject.AddComponent<DreamFloat>().SetUp(Range(rng, 0.15f, 0.5f), Range(rng, 0.3f, 0.8f), Range(rng, -8f, 8f));
            }

            // Nubes lejanas alrededor de la isla: las coloca DreamCloudField según los ajustes de nubes.
            var clouds = new GameObject("Clouds");
            clouds.transform.SetParent(decor, false);
            clouds.AddComponent<DreamCloudField>().SetUp(p.cloudSettings, DreamCloudField.Kind.Room, area, RoomPitch, rng.Next());

            for (int i = 0; i < 6; i++)
            {
                var pea = Sphere($"Chickpea_{i}", decor, OutsideRing(rng, area, 1f, 6f, 0.5f, 4f), Vector3.one * Range(rng, 0.35f, 0.6f), p.chickpea);
                pea.AddComponent<DreamFloat>().SetUp(0.3f, 0.9f, 20f);
            }
        }

        /// <summary>Motas de luz (luciérnagas del sueño): partículas oro y crema que suben despacio.</summary>
        private static void CreateMotes(Transform parent, Palette p, Vector3 box)
        {
            var go = new GameObject("Motes");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.up * 1.5f;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.25f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
            main.startColor = new ParticleSystem.MinMaxGradient(Oro, Crema);
            main.gravityModifier = -0.02f;
            main.maxParticles = 90;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;

            var emission = ps.emission;
            emission.rateOverTime = 12f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = box;

            var color = ps.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                             new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0f, 1f) });
            color.color = gradient;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = p.mote;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        // ------------------------------------------------------------------ Contenido de las salas

        /// <summary>Sueño: la carta que brilla en el aire (enseña la E) y la abre la primera puerta.</summary>
        private static GameObject CreateDreamContent(Palette p)
        {
            var root = new GameObject("Content_Dream");
            var sign = new GameObject("Sign");
            sign.transform.SetParent(root.transform, false);
            sign.transform.localPosition = new Vector3(0f, 0f, 3f);
            InteractionArea(sign, 2.6f);
            sign.AddComponent<TutorialSign>();

            var card = new GameObject("GlowingCard").transform;
            card.SetParent(sign.transform, false);
            card.localPosition = Vector3.up * 1.7f;
            NoCollider(Cube("Face", card, Vector3.zero, new Vector3(1f, 1.5f, 0.05f), p.card));
            NoCollider(Cube("Edge", card, new Vector3(0f, 0f, 0.035f), new Vector3(1.12f, 1.62f, 0.03f), p.edge));
            NoCollider(Cube("Suit", card, new Vector3(0f, 0f, -0.035f), new Vector3(0.35f, 0.35f, 0.02f), p.gold));
            card.gameObject.AddComponent<DreamFloat>().SetUp(0.18f, 1.1f, 25f);
            var glow = Quad("Glow", sign.transform, Vector3.up * 0.7f, Quaternion.identity, new Vector3(2.2f, 1.4f, 1f), p.beam);
            glow.AddComponent<DoorBeam>().SetUp(new[] { glow.GetComponent<Renderer>() }, new Color(Oro.r, Oro.g, Oro.b, 0.4f));

            return SavePrefab(root, $"{ContentFolder}/Content_Dream.prefab");
        }

        /// <summary>
        /// Primer duelo. Con rival (sala a sala): mesa, rival y TutorialDuel. Sin rival (modo pasillos, sala de paso):
        /// la misma mesa vacía, porque el duelo ya se jugó en el pasillo.
        /// </summary>
        private static GameObject CreateFirstDuelContent(Palette p, bool withRival)
        {
            var root = new GameObject(withRival ? "Content_FirstDuel" : "Content_FirstDuel_Transit");
            var table = DuelTable(root.transform, p, new Vector3(0f, 0f, 3f), 1f);
            for (int i = 0; i < 3; i++)
                NoCollider(Cube($"Card_{i}", table, new Vector3(-0.5f + i * 0.5f, 0.86f, -0.2f), new Vector3(0.32f, 0.02f, 0.48f), p.card));

            if (withRival)
            {
                var duel = new GameObject("Duel");
                duel.transform.SetParent(root.transform, false);
                duel.transform.localPosition = new Vector3(0f, 0f, 3f);
                InteractionArea(duel, 3f);
                var rival = Rival(duel.transform, p.red, new Vector3(0f, 0f, 1.6f), 1f);
                duel.AddComponent<TutorialDuel>().SetUp(rival, companionRequired: false,
                    new LocalizedString("UI", "tutorial.duel1.prompt"), new LocalizedString("UI", "tutorial.duel1.text"));
            }
            return SavePrefab(root, $"{ContentFolder}/{root.name}.prefab");
        }

        /// <summary>Corona: pedestal con la corona y dos naipes de Rey flotando encima.</summary>
        private static GameObject CreateCrownContent(Palette p)
        {
            var root = new GameObject("Content_Crown");
            var pedestal = new GameObject("Pedestal");
            pedestal.transform.SetParent(root.transform, false);
            pedestal.transform.localPosition = new Vector3(0f, 0f, 3f);
            InteractionArea(pedestal, 3f);

            var column = Cylinder("Column", pedestal.transform, Vector3.up * 0.5f, new Vector3(1.2f, 0.5f, 1.2f), p.wood);
            column.isStatic = true;
            NoCollider(Cylinder("Top", pedestal.transform, Vector3.up * 1.02f, new Vector3(1.5f, 0.04f, 1.5f), p.rim));

            var offer = new GameObject("Offer").transform;
            offer.SetParent(pedestal.transform, false);
            offer.localPosition = Vector3.up * 1.9f;
            var crown = new GameObject("Crown").transform;
            crown.SetParent(offer, false);
            NoCollider(Cylinder("Band", crown, Vector3.zero, new Vector3(0.7f, 0.12f, 0.7f), p.gold));
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 2f / 5f;
                NoCollider(Cube($"Point_{i}", crown, new Vector3(Mathf.Cos(a) * 0.3f, 0.22f, Mathf.Sin(a) * 0.3f),
                                new Vector3(0.12f, 0.3f, 0.12f), p.gold));
            }
            crown.gameObject.AddComponent<DreamFloat>().SetUp(0.12f, 1f, 30f);
            KingCard(offer, p, new Vector3(-1.1f, 0.2f, 0f), p.gold);
            KingCard(offer, p, new Vector3(1.1f, 0.2f, 0f), p.red);

            pedestal.AddComponent<KingPedestal>().SetUp(offer.gameObject);
            return SavePrefab(root, $"{ContentFolder}/Content_Crown.prefab");
        }

        /// <summary>Práctica: mesa grande con rival y, apartado (hay que explorar), el avión de papel de la amiga.</summary>
        private static GameObject CreatePracticeContent(Palette p)
        {
            var root = new GameObject("Content_Practice");
            DuelTable(root.transform, p, new Vector3(3f, 0f, 3.5f), 1.3f);

            var duel = new GameObject("Duel");
            duel.transform.SetParent(root.transform, false);
            duel.transform.localPosition = new Vector3(3f, 0f, 3.5f);
            InteractionArea(duel, 3.4f);
            var rival = Rival(duel.transform, p.navy, new Vector3(0f, 0f, 1.9f), 1.25f);
            duel.AddComponent<TutorialDuel>().SetUp(rival, companionRequired: true,
                new LocalizedString("UI", "tutorial.duel2.prompt"), new LocalizedString("UI", "tutorial.duel2.text"));

            var pickup = new GameObject("PaperPlane");
            pickup.transform.SetParent(root.transform, false);
            pickup.transform.localPosition = new Vector3(-8f, 0f, 4f); // apartado, pero lejos del borde (isla de 22,5 × 15)
            InteractionArea(pickup, 2.4f);
            var plane = new GameObject("Plane").transform;
            plane.SetParent(pickup.transform, false);
            plane.localPosition = Vector3.up * 1.4f;
            NoCollider(Cube("WingL", plane, new Vector3(-0.22f, 0f, 0f), new Vector3(0.45f, 0.02f, 0.9f), p.plane)).transform.localRotation =
                Quaternion.Euler(0f, 0f, 12f);
            NoCollider(Cube("WingR", plane, new Vector3(0.22f, 0f, 0f), new Vector3(0.45f, 0.02f, 0.9f), p.plane)).transform.localRotation =
                Quaternion.Euler(0f, 0f, -12f);
            NoCollider(Cube("Keel", plane, new Vector3(0f, -0.08f, 0f), new Vector3(0.04f, 0.16f, 0.9f), p.edge));
            plane.gameObject.AddComponent<DreamFloat>().SetUp(0.25f, 0.9f, 35f);
            var glow = Quad("Glow", pickup.transform, Vector3.up * 0.7f, Quaternion.identity, new Vector3(1.8f, 1.4f, 1f), p.beam);
            glow.AddComponent<DoorBeam>().SetUp(new[] { glow.GetComponent<Renderer>() }, new Color(Lavanda.r, Lavanda.g, Lavanda.b, 0.45f));
            pickup.AddComponent<CompanionPickup>().SetUp(plane.gameObject);

            return SavePrefab(root, $"{ContentFolder}/Content_Practice.prefab");
        }

        private static Transform DuelTable(Transform parent, Palette p, Vector3 pos, float scale)
        {
            var table = new GameObject("Table").transform;
            table.SetParent(parent, false);
            table.localPosition = pos;
            table.localScale = Vector3.one * scale;
            Cube("Top", table, Vector3.up * 0.78f, new Vector3(2.4f, 0.12f, 1.6f), p.card).isStatic = true;
            NoCollider(Cube("TopEdge", table, Vector3.up * 0.7f, new Vector3(2.55f, 0.06f, 1.75f), p.edge));
            foreach (var leg in new[] { new Vector3(-1f, 0.35f, -0.6f), new Vector3(1f, 0.35f, -0.6f), new Vector3(-1f, 0.35f, 0.6f), new Vector3(1f, 0.35f, 0.6f) })
                NoCollider(Cube("Leg", table, leg, new Vector3(0.12f, 0.7f, 0.12f), p.wood));
            return table;
        }

        private static GameObject Rival(Transform parent, Material material, Vector3 pos, float scale)
        {
            var rival = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            rival.name = "Rival";
            Object.DestroyImmediate(rival.GetComponent<Collider>());
            rival.transform.SetParent(parent, false);
            rival.transform.localPosition = pos + Vector3.up * 0.9f * scale;
            rival.transform.localScale = new Vector3(0.8f, 0.9f, 0.8f) * scale;
            rival.GetComponent<Renderer>().sharedMaterial = material;
            return rival;
        }

        private static void KingCard(Transform parent, Palette p, Vector3 pos, Material suit)
        {
            var card = new GameObject("KingCard").transform;
            card.SetParent(parent, false);
            card.localPosition = pos;
            NoCollider(Cube("Face", card, Vector3.zero, new Vector3(0.7f, 1.05f, 0.04f), p.card));
            NoCollider(Cube("Edge", card, new Vector3(0f, 0f, 0.03f), new Vector3(0.8f, 1.15f, 0.03f), p.edge));
            NoCollider(Cube("Suit", card, new Vector3(0f, 0f, -0.03f), new Vector3(0.25f, 0.25f, 0.02f), suit));
            card.gameObject.AddComponent<DreamFloat>().SetUp(0.1f, 0.8f, 0f);
        }

        // ------------------------------------------------------------------ Pasillos

        /// <summary>
        /// Pasillo del sueño a lo largo de X: naipes en fila como suelo, bordes invisibles con velo, marcos con haz en
        /// los dos extremos y capas de fondo con paralaje (naipes, nubes y una luna de oro viejo). El suelo queda libre:
        /// los naipes de pie van detrás del borde del fondo, solo como decorado (sin colisión), para no cortar el paso
        /// al entrar desde una sala.
        /// </summary>
        private static GameObject CreateCorridor(string name, Palette p, float length, int seed, float[] backdropCards)
        {
            var rng = new Random(seed);
            float half = length * 0.5f, depth = CorridorWidth * 0.5f;
            var root = new GameObject(name);
            var corridor = root.AddComponent<CorridorController>();

            int slabs = Mathf.CeilToInt(length / 4f);
            float slab = length / slabs;
            for (int i = 0; i < slabs; i++)
            {
                float x = -half + slab * (i + 0.5f);
                Cube($"Floor_{i}", root.transform, new Vector3(x, -0.15f, 0f), new Vector3(slab - 0.06f, 0.3f, CorridorWidth),
                     i % 2 == 0 ? p.card : p.plane).isStatic = true;
            }
            NoCollider(Cube("Floor_Rim", root.transform, new Vector3(0f, -0.33f, 0f), new Vector3(length + 0.4f, 0.12f, CorridorWidth + 0.4f), p.rim));
            NoCollider(Cube("Floor_Edge", root.transform, new Vector3(0f, -0.48f, 0f), new Vector3(length + 0.7f, 0.2f, CorridorWidth + 0.7f), p.edge));

            var boundary = new GameObject("Boundary").transform;
            boundary.SetParent(root.transform, false);
            Blocker("Edge_Back", boundary, new Vector3(0f, BoundaryHeight * 0.5f, depth + 0.25f), new Vector3(length, BoundaryHeight, 0.5f));
            Blocker("Edge_Front", boundary, new Vector3(0f, BoundaryHeight * 0.5f, -depth - 0.25f), new Vector3(length, BoundaryHeight, 0.5f));
            Blocker("Edge_Start", boundary, new Vector3(-half - 0.25f, BoundaryHeight * 0.5f, 0f), new Vector3(0.5f, BoundaryHeight, CorridorWidth));
            Blocker("Edge_End", boundary, new Vector3(half + 0.25f, BoundaryHeight * 0.5f, 0f), new Vector3(0.5f, BoundaryHeight, CorridorWidth));
            var veils = new List<Renderer>
            {
                Veil("Veil_Back", boundary, new Vector3(0f, 0f, depth), true, length, p),
                Veil("Veil_Front", boundary, new Vector3(0f, 0f, -depth), true, length, p),
            };
            root.AddComponent<BoundaryHint>().SetUp(veils.ToArray(), new Color(Lavanda.r, Lavanda.g, Lavanda.b, 0.45f), 2.2f);

            CreateCorridorExit(root.transform, CorridorEnd.Start, -half, p);
            CreateCorridorExit(root.transform, CorridorEnd.End, half, p);

            // Naipes de pie detrás del borde del fondo: decorado, sin colisión. El suelo del pasillo queda libre.
            for (int i = 0; i < backdropCards.Length; i++)
            {
                var card = new GameObject($"StandingCard_{i}").transform;
                card.SetParent(root.transform, false);
                card.localPosition = new Vector3(backdropCards[i], 1.6f, depth + 1.2f + Range(rng, 0f, 0.8f));
                card.localRotation = Quaternion.Euler(0f, Range(rng, -20f, 20f), Range(rng, -6f, 6f));
                NoCollider(Cube("Face", card, Vector3.zero, new Vector3(3.2f, 3.2f, 0.12f), p.card));
                NoCollider(Cube("Edge", card, new Vector3(0f, 0f, 0.08f), new Vector3(3.35f, 3.35f, 0.05f), p.edge));
                NoCollider(Cube("Suit", card, new Vector3(0f, 0f, -0.08f), new Vector3(0.8f, 0.8f, 0.02f), i % 2 == 0 ? p.gold : p.special));
            }

            var background = new GameObject("Background").transform;
            background.SetParent(root.transform, false);
            ParallaxCards(background, p, rng, "Layer_Near", depth + 2.5f, 0.25f, length * 1.4f, 7, 1.2f, 2.2f);
            ParallaxClouds(background, p, rng, "Layer_Mid", depth + 8f, 0.5f, length * 1.8f);
            var far = ParallaxLayerRoot(background, "Layer_Far", depth + 18f, 0.75f);
            NoCollider(Cylinder("Moon", far, new Vector3(length * 0.15f, 9f, 0f), new Vector3(7f, 0.1f, 7f), p.rim))
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            CreateMotes(root.transform, p, new Vector3(length, 3f, CorridorWidth));
            AddCorridorFog(root.transform, length, depth);
            CorridorCloudSea(root.transform, p, rng, length, depth);

            var start = Anchor("StartSpawn", root.transform, new Vector3(-half + 2.5f, 0f, 0f));
            var end = Anchor("EndSpawn", root.transform, new Vector3(half - 2.5f, 0f, 0f));
            var encounter = Anchor("EncounterAnchor", root.transform, new Vector3(Mathf.Min(4f, half - 6f), 0f, 0f));
            var focus = Anchor("CameraFocus", root.transform, Vector3.zero);
            corridor.SetUp(length, start, end, encounter, focus);

            return SavePrefab(root, $"{RoomsFolder}/{name}.prefab");
        }

        // ------------------------------------------------------------------ Niebla (Art/VFX/Niebla)

        /// <summary>
        /// Niebla de las islas: el prefab VFX_Niebla anidado (tres capas tumbadas), escalado al tamaño de la celda.
        /// Si al prefab le falta FogLayers, se lo añade antes, para que sus capas no se muevan todas igual.
        /// </summary>
        private static void AddRoomFog(Transform room)
        {
            var prefab = FogPrefab();
            if (prefab == null) return;

            var fog = (GameObject)PrefabUtility.InstantiatePrefab(prefab, room);
            fog.transform.localPosition = Vector3.zero;
            fog.transform.localRotation = Quaternion.identity;

            // Las capas del prefab están tumbadas (rotación X = 90): su escala X/Y cubre el X/Z de la sala.
            var layer = prefab.transform.childCount > 0 ? prefab.transform.GetChild(0).localScale : Vector3.one;
            fog.transform.localScale = new Vector3(Cell.x * FogCoverage / Mathf.Max(0.01f, layer.x), 1f,
                                                   Cell.y * FogCoverage / Mathf.Max(0.01f, layer.y));
        }

        /// <summary>
        /// Niebla de los pasillos: capas de pie, porque la cámara del pasillo va casi lateral (5°) y una capa tumbada
        /// apenas se vería. Una baja delante del suelo, otra justo detrás del borde del fondo y otra entre los naipes
        /// cercanos y las nubes.
        /// </summary>
        private static void AddCorridorFog(Transform corridor, float length, float depth)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(FogCorridorMaterialPath);
            if (material == null)
            {
                Debug.LogWarning($"[TutorialDreamBuilder] Falta {FogCorridorMaterialPath}: los pasillos se crean sin niebla.");
                return;
            }

            var fog = new GameObject("VFX_Niebla_Pasillo");
            fog.transform.SetParent(corridor, false);
            const float c = FogCoverage;
            Quad("Fog_Front", fog.transform, new Vector3(0f, 0.4f, -depth - 0.4f), Quaternion.identity, new Vector3(length * 1.2f * c, 1.6f * c, 1f), material);
            Quad("Fog_Near", fog.transform, new Vector3(0f, 1.2f, depth + 1.6f), Quaternion.identity, new Vector3(length * 1.2f * c, 3.5f * c, 1f), material);
            Quad("Fog_Far", fog.transform, new Vector3(0f, 2.5f, depth + 5f), Quaternion.identity, new Vector3(length * 1.6f * c, 6f * c, 1f), material);
            fog.AddComponent<FogLayers>().SetUp(new[]
            {
                new FogLayers.Layer(-0.7f, 1.4f, 0.5f), // delante: fina y suave, para no tapar al jugador
                new FogLayers.Layer(1f, 1f, 1f),
                new FogLayers.Layer(0.5f, 0.6f, 0.9f),
            });
        }

        /// <summary>El prefab de niebla, con FogLayers en la raíz (se añade si falta). Null si no existe.</summary>
        private static GameObject FogPrefab()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FogPrefabPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[TutorialDreamBuilder] Falta {FogPrefabPath}: las salas se crean sin niebla.");
                return null;
            }
            if (prefab.GetComponent<FogLayers>() != null) return prefab;

            var contents = PrefabUtility.LoadPrefabContents(FogPrefabPath);
            contents.AddComponent<FogLayers>();
            PrefabUtility.SaveAsPrefabAsset(contents, FogPrefabPath);
            PrefabUtility.UnloadPrefabContents(contents);
            return AssetDatabase.LoadAssetAtPath<GameObject>(FogPrefabPath);
        }

        private static void CreateCorridorExit(Transform root, CorridorEnd end, float x, Palette p)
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

            var frame = DoorFrame(go.transform, alongX: false, p);
            frame.transform.localPosition = new Vector3(-inward * 0.4f, 0f, 0f);
        }

        private static Transform ParallaxLayerRoot(Transform parent, string name, float z, float factor)
        {
            var layer = new GameObject(name);
            layer.transform.SetParent(parent, false);
            layer.transform.localPosition = new Vector3(0f, 0f, z);
            layer.AddComponent<ParallaxLayer>().SetUp(factor);
            return layer.transform;
        }

        private static void ParallaxCards(Transform parent, Palette p, Random rng, string name, float z, float factor, float width,
                                          int count, float minSize, float maxSize)
        {
            var layer = ParallaxLayerRoot(parent, name, z, factor);
            for (int i = 0; i < count; i++)
            {
                var card = new GameObject($"Card_{i}").transform;
                card.SetParent(layer, false);
                card.localPosition = new Vector3(-width * 0.5f + width * (i + 0.5f) / count + Range(rng, -1f, 1f), Range(rng, 1f, 5f), Range(rng, -1f, 1f));
                card.localRotation = Quaternion.Euler(0f, Range(rng, -30f, 30f), Range(rng, -35f, 35f));
                float s = Range(rng, minSize, maxSize);
                NoCollider(Cube("Face", card, Vector3.zero, new Vector3(s, s * 1.5f, 0.05f), p.card));
                NoCollider(Cube("Edge", card, new Vector3(0f, 0f, 0.04f), new Vector3(s + 0.1f, s * 1.5f + 0.1f, 0.03f), p.edge));
                card.gameObject.AddComponent<DreamFloat>().SetUp(Range(rng, 0.1f, 0.3f), Range(rng, 0.3f, 0.7f), 0f);
            }
        }

        /// <summary>Capa de nubes del fondo del pasillo: las coloca DreamCloudField según los ajustes de nubes.</summary>
        private static void ParallaxClouds(Transform parent, Palette p, Random rng, string name, float z, float factor, float width)
        {
            var layer = ParallaxLayerRoot(parent, name, z, factor);
            layer.gameObject.AddComponent<DreamCloudField>()
                 .SetUp(p.cloudSettings, DreamCloudField.Kind.CorridorBackground, new Vector2(width, 0f), CorridorPitch, rng.Next());
        }

        /// <summary>
        /// Mar de nubes bajo el pasillo: con la cámara casi lateral se veía el vacío infinito bajo el puente. Las tres
        /// filas de nubes las coloca DreamCloudField según los ajustes de nubes; aquí va, detrás de ellas, una franja de
        /// bruma que rellena los huecos entre nubes. Sin paralaje: están a la altura del puente, delante de él.
        /// </summary>
        private static void CorridorCloudSea(Transform corridor, Palette p, Random rng, float length, float depth)
        {
            var sea = new GameObject("CloudSea").transform;
            sea.SetParent(corridor, false);
            float span = length + 24f; // más que el pasillo: con el zoom de la rueda se ve más a los lados

            // Bruma: degradado que empieza transparente justo bajo el puente y se vuelve opaco hacia abajo.
            const float hazeTop = -0.8f, hazeHeight = 16f;
            Quad("Haze", sea, new Vector3(0f, hazeTop - hazeHeight * 0.5f, -depth - 1.5f), Quaternion.Euler(CorridorPitch, 0f, 0f),
                 new Vector3(span, hazeHeight, 1f), p.cloudSea);

            // Primer plano con paralaje (el factor lo pone DreamCloudField desde los ajustes de nubes).
            sea.gameObject.AddComponent<ParallaxLayer>().SetUp(0f);
            sea.gameObject.AddComponent<DreamCloudField>()
               .SetUp(p.cloudSettings, DreamCloudField.Kind.CorridorSea, new Vector2(length, depth), CorridorPitch, rng.Next());
        }

        /// <summary>
        /// Ajustes de nubes compartidos (cuántas hay en salas y pasillos, tamaños y colores). Si el asset ya existe solo
        /// se actualizan los materiales: lo que se haya ajustado en el inspector se respeta.
        /// </summary>
        private static DreamCloudSettings CloudSettings(Material[] materials, Material[] blurred, Material haze)
        {
            var settings = AssetDatabase.LoadAssetAtPath<DreamCloudSettings>(CloudSettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<DreamCloudSettings>();
                // Colores de la paleta del sueño (Design System §3.7). Las texturas son grises (≈ 0,8): van claros y
                // algo por encima de 1 para que no queden apagadas.
                settings.roomColorA = Bright(Color.Lerp(AzulNoche, Lavanda, 0.45f), 1.1f);
                settings.roomColorB = Bright(Color.Lerp(AzulNoche, Lavanda, 0.8f), 1.1f);
                settings.lightColors = (Color[])CloudTints.Clone();
                AssetDatabase.CreateAsset(settings, CloudSettingsPath);
            }
            settings.materials = materials;
            settings.blurredMaterials = blurred;
            settings.frameMaterials = CloudMaterials(CloudFrameFolder, warnIfEmpty: false);
            settings.hazeMaterial = haze;
            EditorUtility.SetDirty(settings);
            return settings;
        }

        /// <summary>Duelo del primer pasillo (modo pasillos): rival, cortina lavanda que corta el paso y derrota repetible.</summary>
        private static GameObject CreateCorridorDuelContent(Palette p)
        {
            var root = new GameObject("Content_CorridorDuel_Dream");
            var area = root.AddComponent<BoxCollider>();
            area.isTrigger = true;
            area.center = Vector3.up;
            area.size = new Vector3(5f, 2f, CorridorWidth);

            // CorridorDuel coloca al rival del lado por el que llega el jugador (usa el valor absoluto de X).
            var rival = Rival(root.transform, p.red, new Vector3(1.3f, 0f, 1.4f), 1f);
            var barrier = Cube("Barrier", root.transform, new Vector3(0f, BoundaryHeight * 0.5f, 0f), new Vector3(0.25f, BoundaryHeight, CorridorWidth), p.barrier);
            barrier.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            var duel = root.AddComponent<CorridorDuel>();
            duel.SetUp(barrier, rival);
            duel.SetTexts(new LocalizedString("UI", "tutorial.duel1.text"), new LocalizedString("UI", "tutorial.duel.win"),
                          new LocalizedString("UI", "tutorial.duel.lose"), new LocalizedString("UI", "tutorial.duel.lost"));
            return SavePrefab(root, $"{ContentFolder}/Content_CorridorDuel_Dream.prefab");
        }

        // ------------------------------------------------------------------ Materiales y texturas

        private static Palette CreatePalette()
        {
            var beamTex = Texture("Beam", 64, 256, (u, v) =>
            {
                // Opaco abajo y transparente hacia arriba; bordes laterales suaves.
                float a = Mathf.Pow(1f - Mathf.SmoothStep(0f, 1f, v / 0.85f), 1.6f);
                a *= Mathf.SmoothStep(0f, 1f, u / 0.2f) * Mathf.SmoothStep(0f, 1f, (1f - u) / 0.2f);
                return new Color(1f, 1f, 1f, a);
            });
            var veilTex = Texture("Veil", 16, 128, (u, v) => new Color(1f, 1f, 1f, Mathf.Pow(1f - v, 1.3f)));
            var dotTex = Texture("Mote", 32, 32, (u, v) =>
            {
                float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
                return new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - d), 2f));
            });
            var skyTex = Texture("Sky", 4, 256, (u, v) =>
            {
                // Abajo un resplandor de oro viejo; luego lavanda, azul noche y noche arriba.
                if (v < 0.08f) return Color.Lerp(Color.Lerp(OroViejo, Lavanda, 0.5f), Lavanda, v / 0.08f);
                if (v < 0.4f) return Color.Lerp(Lavanda, AzulNoche, (v - 0.08f) / 0.32f);
                return Color.Lerp(AzulNoche, Noche, (v - 0.4f) / 0.6f);
            });

            var seaTex = Texture("CloudSea", 4, 128, (u, v) =>
            {
                // Transparente arriba (bajo el puente) y opaca a partir del 35 % de la altura hacia abajo.
                float a = 1f - Mathf.SmoothStep(0f, 1f, (v - 0.65f) / 0.35f);
                return new Color(1f, 1f, 1f, Mathf.Clamp01(a));
            });

            return new Palette
            {
                cloudSea = Transparent("CloudSea", "Universal Render Pipeline/Unlit", Color.Lerp(AzulNoche, Lavanda, 0.4f), seaTex, additive: false),
                card = Lit("Card", Crema, 0.25f),
                cardBack = Lit("CardBack", AzulNoche, 0.1f),
                rim = Lit("Rim", OroViejo, 0.45f),
                edge = Lit("Edge", Tinta, 0.1f),
                wood = Lit("Wood", Madera, 0.15f),
                gold = Lit("Gold", Oro, 0.55f),
                red = Lit("Red", Rojo, 0.2f),
                plane = Lit("Paper", Marfil, 0.1f),
                special = Lit("Special", Especial, 0.3f),
                navy = Lit("Navy", Color.Lerp(Marino, AzulRecreo, 0.3f), 0.2f),
                chickpea = Lit("Chickpea", Garbanzo, 0.3f),
                clouds = CloudMaterials(),
                beam = Transparent("Beam", "Universal Render Pipeline/Unlit", Color.white, beamTex, additive: true),
                veil = Transparent("Veil", "Universal Render Pipeline/Unlit", Lavanda, veilTex, additive: false),
                barrier = Transparent("Barrier", "Universal Render Pipeline/Unlit", new Color(Lavanda.r, Lavanda.g, Lavanda.b, 0.55f), null, additive: false),
                mote = Transparent("Mote", "Universal Render Pipeline/Particles/Unlit", Color.white, dotTex, additive: true),
                sky = Unlit("Sky", Color.white, skyTex),
            };
        }

        /// <summary>
        /// Un material Unlit transparente y blanco por cada PNG de Textures/Clouds (M_Dream_Cloud_01…). Antes deja la
        /// importación como pide la nube: transparencia limpia en los bordes, sin repetir y con mipmaps para que no
        /// parpadee de lejos. Con otra carpeta (las nubes del marco, Textures/CloudsFrame) hace lo mismo con sus PNG.
        /// </summary>
        private static Material[] CloudMaterials(string folder = CloudTexturesFolder, bool warnIfEmpty = true)
        {
            var materials = new List<Material>();
            if (!AssetDatabase.IsValidFolder(folder)) return materials.ToArray();
            var paths = AssetDatabase.FindAssets("t:Texture2D", new[] { folder })
                                     .Select(AssetDatabase.GUIDToAssetPath)
                                     .OrderBy(path => path, StringComparer.Ordinal);
            foreach (var path in paths)
            {
                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) continue;
                if (!importer.alphaIsTransparency || !importer.mipmapEnabled || importer.wrapMode != TextureWrapMode.Clamp ||
                    importer.textureType != TextureImporterType.Default)
                {
                    importer.textureType = TextureImporterType.Default;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = true;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.SaveAndReimport();
                }

                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (texture == null) continue;
                string name = Path.GetFileNameWithoutExtension(path).Replace("T_Dream_", "");
                materials.Add(Transparent(name, "Universal Render Pipeline/Unlit", Color.white, texture, additive: false));
            }

            if (materials.Count == 0 && warnIfEmpty)
                Debug.LogWarning($"[TutorialDreamBuilder] No hay PNG de nubes en {folder}: el sueño se crea sin nubes.");
            return materials.ToArray();
        }

        /// <summary>
        /// Nubes desenfocadas: una copia de cada PNG de Textures/Clouds en Textures/CloudsBlur importada a
        /// <see cref="CloudBlurSize"/> px. Estirada en un plano grande se ve borrosa, como algo lejano y fuera de foco
        /// (la cámara es ortográfica y no desenfoca por distancia). Un material por copia (M_Dream_CloudBlur_01…).
        /// </summary>
        private static Material[] BlurredCloudMaterials()
        {
            EnsureFolder(CloudBlurFolder);
            var materials = new List<Material>();
            var sources = AssetDatabase.FindAssets("t:Texture2D", new[] { CloudTexturesFolder })
                                       .Select(AssetDatabase.GUIDToAssetPath)
                                       .OrderBy(path => path, StringComparer.Ordinal);
            foreach (var source in sources)
            {
                string name = Path.GetFileNameWithoutExtension(source).Replace("T_Dream_Cloud", "T_Dream_CloudBlur");
                string path = $"{CloudBlurFolder}/{name}.png";
                if (AssetDatabase.LoadAssetAtPath<Texture2D>(path) == null && !AssetDatabase.CopyAsset(source, path)) continue;

                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) continue;
                if (importer.maxTextureSize != CloudBlurSize || !importer.alphaIsTransparency || !importer.mipmapEnabled ||
                    importer.wrapMode != TextureWrapMode.Clamp)
                {
                    importer.textureType = TextureImporterType.Default;
                    importer.maxTextureSize = CloudBlurSize;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = true;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.SaveAndReimport();
                }

                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (texture != null)
                    materials.Add(Transparent(name.Replace("T_Dream_", ""), "Universal Render Pipeline/Unlit", Color.white, texture, additive: false));
            }
            return materials.ToArray();
        }

        private static Material Lit(string name, Color color, float smoothness)
        {
            var material = LoadOrCreateMaterial(name, "Universal Render Pipeline/Lit", "Standard");
            SetColor(material, color);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material Unlit(string name, Color color, Texture2D texture)
        {
            var material = LoadOrCreateMaterial(name, "Universal Render Pipeline/Unlit", "Unlit/Texture");
            SetColor(material, color);
            SetTexture(material, texture);
            if (material.HasProperty("_Cull")) material.SetFloat("_Cull", (float)CullMode.Off);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Unlit transparente de URP (aditivo para la luz, mezcla normal para los velos), a dos caras y sin sombra.</summary>
        private static Material Transparent(string name, string shaderName, Color color, Texture2D texture, bool additive)
        {
            var material = LoadOrCreateMaterial(name, shaderName, "Unlit/Transparent");
            SetColor(material, color);
            SetTexture(material, texture);
            if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 1f);           // Transparent
            if (material.HasProperty("_Blend")) material.SetFloat("_Blend", additive ? 2f : 0f); // Additive / Alpha
            if (material.HasProperty("_SrcBlend")) material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (material.HasProperty("_DstBlend")) material.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            if (material.HasProperty("_SrcBlendAlpha")) material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            if (material.HasProperty("_DstBlendAlpha")) material.SetFloat("_DstBlendAlpha", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 0f);
            if (material.HasProperty("_Cull")) material.SetFloat("_Cull", (float)CullMode.Off);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.DisableKeyword("_ALPHATEST_ON");
            material.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material LoadOrCreateMaterial(string name, string shaderName, string fallbackShader)
        {
            string path = $"{MaterialsFolder}/M_Dream_{name}.mat";
            var shader = Shader.Find(shaderName) ?? Shader.Find(fallbackShader);
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else if (shader != null && material.shader != shader) material.shader = shader;
            return material;
        }

        private static void SetColor(Material material, Color color)
        {
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        }

        private static void SetTexture(Material material, Texture2D texture)
        {
            if (texture == null) return;
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
        }

        /// <summary>Textura generada (PNG en Textures/), con mezcla de transparencia, sin mipmaps y sin repetir.</summary>
        private static Texture2D Texture(string name, int width, int height, Func<float, float, Color> pixel)
        {
            string path = $"{TexturesFolder}/T_Dream_{name}.png";
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    texture.SetPixel(x, y, pixel(width > 1 ? x / (width - 1f) : 0f, height > 1 ? y / (height - 1f) : 0f));
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ------------------------------------------------------------------ Utilidades

        private static void SetCameraSideRenderers(RoomController room, Renderer harmless)
        {
            // La cámara del tutorial no oculta nada (no hay paredes): con un solo renderer opaco que ya hace sombra,
            // RoomController no vuelve a detectar piezas (las luces y los velos no deben proyectar sombra).
            var so = new SerializedObject(room);
            var list = so.FindProperty("cameraSideRenderers");
            list.arraySize = 1;
            list.GetArrayElementAtIndex(0).objectReferenceValue = harmless;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void InteractionArea(GameObject go, float radius)
        {
            var area = go.AddComponent<SphereCollider>();
            area.isTrigger = true;
            area.radius = radius;
            area.center = Vector3.up;
        }

        private static Vector3 OutsideRing(Random rng, Vector2 area, float minOut, float maxOut, float minY, float maxY)
        {
            // Un punto fuera del rectángulo de la isla, en una banda de [minOut, maxOut] metros.
            float angle = Range(rng, 0f, Mathf.PI * 2f);
            var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            float toEdge = Mathf.Min(Mathf.Abs(area.x * 0.5f / Mathf.Max(0.001f, Mathf.Abs(dir.x))),
                                     Mathf.Abs(area.y * 0.5f / Mathf.Max(0.001f, Mathf.Abs(dir.y))));
            float distance = toEdge + Range(rng, minOut, maxOut);
            return new Vector3(dir.x * distance, Range(rng, minY, maxY), dir.y * distance);
        }

        private static float Range(Random rng, float min, float max) => min + (float)rng.NextDouble() * (max - min);

        private static GameObject Cube(string name, Transform parent, Vector3 localPos, Vector3 size, Material material) =>
            Primitive(PrimitiveType.Cube, name, parent, localPos, size, material);

        private static GameObject Sphere(string name, Transform parent, Vector3 localPos, Vector3 size, Material material) =>
            NoCollider(Primitive(PrimitiveType.Sphere, name, parent, localPos, size, material));

        private static GameObject Cylinder(string name, Transform parent, Vector3 localPos, Vector3 size, Material material)
        {
            var go = Primitive(PrimitiveType.Cylinder, name, parent, localPos, size, material);
            // El cilindro trae CapsuleCollider: se cambia por uno de caja para que el jugador no resbale encima.
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.AddComponent<BoxCollider>();
            return go;
        }

        private static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 size, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        private static GameObject Quad(string name, Transform parent, Vector3 localPos, Quaternion rotation, Vector3 size, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = rotation;
            go.transform.localScale = size;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        private static GameObject NoCollider(GameObject go)
        {
            var collider = go.GetComponent<Collider>();
            if (collider != null) Object.DestroyImmediate(collider);
            return go;
        }

        /// <summary>Collider sólido sin malla: el borde invisible del sueño.</summary>
        private static void Blocker(string name, Transform parent, Vector3 localPos, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.AddComponent<BoxCollider>().size = size;
            go.isStatic = true;
        }

        private static Transform Anchor(string name, Transform parent, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
        }

        private static GameObject SavePrefab(GameObject root, string path)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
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

        private static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 0xFF);
    }
}
