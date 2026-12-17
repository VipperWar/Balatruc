using System.Collections.Generic;
using System.Linq;
using Balatruc.Core.Cards;
using Balatruc.Core.Common;
using Balatruc.Data;
using Balatruc.Map;
using Balatruc.Presentation.Vfx;
using Balatruc.Tutorial;
using CraftCards;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Balatruc.EditorTools
{
    /// <summary>
    /// Monta el contenido que sustituye a los bloques de color del mapa y al final provisional del tutorial:
    ///   · Catálogo de personajes (RivalCatalog) con sus prefabs, y RivalModel en los duelos en lugar de los cubos.
    ///   · Sobres de cartas y su pool, a la venta en la tienda.
    ///   · Cofre del tesoro con su pool.
    ///   · Tutorial: los dos Reyes del pedestal, Trufa como acompañante y el rival del último duelo.
    /// Se puede repetir: los prefabs se rehacen y las pools, los sobres y el catálogo, si ya existen, se respetan.
    /// </summary>
    public static class GameContentSetup
    {
        private const string Root = "Assets/_Balatruc/";
        private const string ContentFolder = Root + "Prefabs/Rooms/Content/";
        private const string DreamFolder = Root + "Prefabs/Rooms/Dream/Content/";
        private const string RivalsFolder = Root + "Prefabs/Characters/Rivales";
        private const string RivalMaterials = Root + "Art/Characters/Rivales/Materials";
        private const string RivalController = Root + "Art/Characters/Rivales/Rival_Idle.controller";
        private const string CatalogPath = Root + "Content/Map/RivalCatalog.asset";
        private const string PacksFolder = Root + "Content/Packs";
        private const string PackPoolPath = Root + "Content/LootTables/Pool_Sobres.asset";
        private const string ChestPoolPath = Root + "Content/LootTables/Pool_CofreTesoro.asset";
        private const string ItemsFolder = Root + "Content/Items/";
        private const string ChestPrefab = Root + "Prefabs/Environment/Compartido/Cofres/ENV_Chest.prefab";
        private const string AnimationsFbx = Root + "Art/Characters/Chibi/chibi_unity.fbx";
        private const string GrandmaPortrait = Root + "Resources/DialoguePortraits/portrait_abuela.png";
        private const string TrufaPicture = Root + "Art/Items/companion-trufa.png";
        private const string Citizens = "Assets/Cookii Studio/3D Low-Poly Modular Chibi Everyday Citizens/";

        private const float CitizenScale = 0.45f; // miden 2,9 m; el niño, 1,3 m

        private static readonly string[] TutorialKings =
        {
            Root + "Content/Cards/Anime/KING_GOKU_INSTINCT.asset",
            Root + "Content/Cards/Deportistas/KING_MAGNUS_CARLSEN.asset"
        };

        [MenuItem("Balatruc/Contenido/Montar personajes, tienda, cofre y final del tutorial")]
        public static void Run()
        {
            SetUpMap();
            SetUpTutorial();
            Debug.Log("[GameContentSetup] Personajes, sobres, cofre y final del tutorial montados.");
        }

        public static void SetUpMap()
        {
            var catalog = EnsureRivals();
            ReplaceCube(ContentFolder + "Content_CorridorDuel.prefab", "Rival", catalog, RivalRole.Normal);
            ReplaceCube(ContentFolder + "Content_CorridorGuardian.prefab", "Rival", catalog, RivalRole.Guardian);
            ReplaceCube(ContentFolder + "Content_Combat.prefab", "Marker", catalog, RivalRole.Normal);
            ReplaceCube(ContentFolder + "Content_Guardian.prefab", "Marker", catalog, RivalRole.Guardian);
            ReplaceCube(ContentFolder + "Content_Boss.prefab", "Marker", catalog, RivalRole.Boss);
            SetUpShop();
            SetUpChest();
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------ Personajes

        /// <summary>Un personaje hecho con las piezas del pack de ciudadanos.</summary>
        private sealed class Look
        {
            public string id, hair;
            public RivalRole roles;
            public bool hoodie, skirt, cap, headphones;
            public Color top = Color.white, bottom = Color.white, hairColor = Color.white, accessory = Color.white;
            public float scale = 1f;
        }

        private static readonly Look[] Looks =
        {
            new Look { id = "cascos", hair = "2", roles = RivalRole.Normal, hoodie = true, headphones = true },
            new Look { id = "gorra", hair = "1", roles = RivalRole.Normal, cap = true, top = Hex(0xFFE08A), hairColor = Hex(0xFFC9A0), accessory = Hex(0xF9AC13) },
            new Look { id = "falda", hair = "2", roles = RivalRole.Normal, skirt = true, top = Hex(0xA9D6F5), bottom = Hex(0x9FB4E8), hairColor = Hex(0xFFB08A) },
            new Look { id = "sudadera", hair = "1", roles = RivalRole.Normal, hoodie = true, top = Hex(0x9FE0B0), bottom = Hex(0xE8C9A0) },
            new Look { id = "guardian", hair = "1", roles = RivalRole.Guardian, hoodie = true, cap = true, scale = 1.25f,
                       top = Hex(0xFF9A4D), bottom = Hex(0x8C8CA0), accessory = Hex(0xEF7D1A) },
            new Look { id = "campeon", hair = "2", roles = RivalRole.Boss, hoodie = true, cap = true, scale = 1.45f,
                       top = Hex(0x8A5BC4), bottom = Hex(0x4A4A66), hairColor = Hex(0x9A9AB0), accessory = Hex(0xF9AC13) },
        };

        private static RivalCatalog EnsureRivals()
        {
            foreach (var folder in new[] { RivalsFolder, RivalMaterials }) EnsureFolder(folder);
            var controller = IdleController();

            var made = new List<RivalCatalog.Entry>();
            foreach (var look in Looks)
                made.Add(new RivalCatalog.Entry { id = look.id, prefab = CreateRival(look, controller), roles = look.roles });

            var catalog = AssetDatabase.LoadAssetAtPath<RivalCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<RivalCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            // Lo añadido o cambiado a mano en el catálogo se conserva: solo se suman los que falten.
            var entries = catalog.Entries.ToList();
            foreach (var entry in made)
                if (entries.All(e => e.id != entry.id)) entries.Add(entry);
            catalog.SetEntries(entries);
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        private static AnimatorController IdleController()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(RivalController);
            if (controller != null) return controller;
            var idle = AssetDatabase.LoadAllAssetsAtPath(AnimationsFbx).OfType<AnimationClip>().First(c => c.name == "Idle");
            return AnimatorController.CreateAnimatorControllerAtPathWithClip(RivalController, idle);
        }

        private static GameObject CreateRival(Look look, AnimatorController controller)
        {
            var root = new GameObject("Rival_" + look.id);
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(Citizens + "Prefabs/Characters/PFB_Chibi_Base.prefab");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(source, root.transform);
            model.transform.localScale = Vector3.one * (CitizenScale * look.scale);

            void Part(string name, bool visible)
            {
                foreach (var r in model.GetComponentsInChildren<Renderer>(true))
                    if (r.name.Trim() == name) r.gameObject.SetActive(visible);
            }
            Part("ACC_Chibi_Hat", look.cap);
            Part("ACC_Chibi_Headphone", look.headphones);
            Part("CHR_Chibi_Hairstyle_1", look.hair == "1");
            Part("CHR_Chibi_Hairstyle_2", look.hair == "2");
            Part("CHR_Chibi_Hoodie", look.hoodie);
            Part("CHR_Chibi_Tshirt", !look.hoodie);
            Part("CHR_Chibi_Body_Arm", !look.hoodie); // la sudadera ya los tapa
            Part("CHR_Chibi_Shorts", !look.skirt);
            Part("CHR_Chibi_Skirt", look.skirt);

            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                var material = r.sharedMaterial;
                if (material == null) continue;
                switch (material.name)
                {
                    case "M_Top_Clothes": r.sharedMaterial = Tinted(material, look.id, look.top); break;
                    case "M_Bottom_Clothes": r.sharedMaterial = Tinted(material, look.id, look.bottom); break;
                    case "M_Hair": r.sharedMaterial = Tinted(material, look.id, look.hairColor); break;
                    // La piel del pack es casi blanca: con la luz del colegio se veía gris.
                    case "M_Body":
                    case "M_Face": r.sharedMaterial = Tinted(material, "piel", Hex(0xFFD9BC)); break;
                    case "M_Accesories": r.sharedMaterial = Tinted(material, look.id, look.accessory); break;
                }
            }

            var animator = model.GetComponentInChildren<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;

            // Que no se pueda atravesar.
            var body = root.AddComponent<CapsuleCollider>();
            body.radius = 0.28f * look.scale;
            body.height = 1.3f * look.scale;
            body.center = Vector3.up * (0.65f * look.scale);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{RivalsFolder}/{root.name}.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>Copia teñida del material del pack (el original no se toca). Blanco = el original.</summary>
        private static Material Tinted(Material original, string id, Color tint)
        {
            if (tint == Color.white) return original;
            string path = $"{RivalMaterials}/{original.name}_{id}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(original);
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", tint);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Quita la malla del cubo (o la cápsula) y pone en su sitio un RivalModel, con los pies en el suelo.</summary>
        private static void ReplaceCube(string path, string childName, RivalCatalog catalog, RivalRole role, string fixedId = "")
        {
            using (var scope = new PrefabUtility.EditPrefabContentsScope(path))
            {
                var rival = FindDeep(scope.prefabContentsRoot.transform, childName);
                if (rival == null) { Debug.LogError($"[GameContentSetup] {path} no tiene «{childName}»."); return; }
                ClearVisual(rival);
                var model = rival.GetComponent<RivalModel>();
                if (model == null) model = rival.gameObject.AddComponent<RivalModel>();
                model.SetUp(catalog, role, fixedId);
            }
        }

        private static void ClearVisual(Transform target)
        {
            foreach (var c in target.GetComponents<Component>())
                if (c is MeshRenderer || c is Collider) Object.DestroyImmediate(c);
            if (target.TryGetComponent(out MeshFilter filter)) Object.DestroyImmediate(filter);
            for (int i = target.childCount - 1; i >= 0; i--) Object.DestroyImmediate(target.GetChild(i).gameObject);
            var p = target.localPosition;
            target.localPosition = new Vector3(p.x, 0f, p.z);
            target.localScale = Vector3.one;
        }

        // ------------------------------------------------------------------ Tienda

        private static void SetUpShop()
        {
            EnsureFolder(PacksFolder);
            var packs = new List<LootDefinition>
            {
                Pack("anime", "Sobre de Anime", CardFamily.Anime, 12, "logo_anime"),
                Pack("deportes", "Sobre de Deportes", CardFamily.Deportes, 12, "logo_deportes"),
                Pack("criaturas", "Sobre de Criaturas", CardFamily.Criaturas, 12, "logo_criaturas"),
                Pack("juegos_mesa", "Sobre de Juegos de Mesa", CardFamily.JuegosMesa, 12, "logo_juegos_mesa"),
                Pack("misterioso", "Sobre misterioso", null, 20, null),
            };
            var pool = Pool(PackPoolPath, packs.Select(p => (p, 1f)));

            using (var scope = new PrefabUtility.EditPrefabContentsScope(ContentFolder + "Content_Shop.prefab"))
                scope.prefabContentsRoot.GetComponent<ShopStall>().SetUpPacks(pool);
        }

        private static BoosterPackDefinition Pack(string id, string displayName, CardFamily? family, int price, string logo)
        {
            string path = $"{PacksFolder}/Pack_{id}.asset";
            var pack = AssetDatabase.LoadAssetAtPath<BoosterPackDefinition>(path);
            if (pack != null) return pack;

            pack = ScriptableObject.CreateInstance<BoosterPackDefinition>();
            var data = new SerializedObject(pack);
            data.FindProperty("id").stringValue = $"sobre_{id}";
            data.FindProperty("displayName").stringValue = displayName;
            data.FindProperty("description").stringValue = family.HasValue ? "3 cartas: te quedas 1." : "3 cartas: te las quedas todas.";
            data.FindProperty("rarity").enumValueIndex = (int)(family.HasValue ? Rarity.Common : Rarity.Rare);
            data.FindProperty("basePrice").intValue = price;
            data.FindProperty("cardCount").intValue = 3;
            data.FindProperty("cardsToKeep").intValue = family.HasValue ? 1 : 0;
            data.FindProperty("showFamily").boolValue = family.HasValue;
            if (logo != null)
                data.FindProperty("icon").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>($"{Root}Art/Cards/Fondos/Palos/{logo}.png");
            if (family.HasValue)
            {
                var families = data.FindProperty("families");
                families.arraySize = 1;
                families.GetArrayElementAtIndex(0).enumValueIndex = (int)family.Value;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(pack, path);
            return pack;
        }

        /// <summary>La pool con ese contenido. Si ya existe no se toca: sus pesos se ajustan a mano.</summary>
        private static LootTable Pool(string path, IEnumerable<(LootDefinition loot, float weight)> contents)
        {
            var pool = AssetDatabase.LoadAssetAtPath<LootTable>(path);
            if (pool != null) return pool;
            pool = ScriptableObject.CreateInstance<LootTable>();
            var data = new SerializedObject(pool);
            var entries = data.FindProperty("entries");
            foreach (var (loot, weight) in contents)
            {
                if (loot == null) { Debug.LogError($"[GameContentSetup] Falta algo que iba en {path}."); continue; }
                entries.arraySize++;
                var entry = entries.GetArrayElementAtIndex(entries.arraySize - 1);
                entry.FindPropertyRelative("loot").objectReferenceValue = loot;
                entry.FindPropertyRelative("weight").floatValue = weight;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(pool, path);
            return pool;
        }

        // ------------------------------------------------------------------ Cofre

        private static void SetUpChest()
        {
            LootDefinition Item(string name) => AssetDatabase.LoadAssetAtPath<ItemDefinition>($"{ItemsFolder}Item_{name}.asset");
            LootDefinition PackAsset(string id) => AssetDatabase.LoadAssetAtPath<BoosterPackDefinition>($"{PacksFolder}/Pack_{id}.asset");
            // Sin la Llave: todavía no hay cerraduras donde gastarla.
            var pool = Pool(ChestPoolPath, new[]
            {
                (PackAsset("misterioso"), 3f),
                (Item("BolsaDeGarbanzos"), 1f),
                (Item("HuchaDeCerdito"), 1f),
                (Item("LentesDeLaVerdad"), 1f),
                (Item("RistraDePetardos"), 1f),
                (Item("RotuladorPermanente"), 1f),
                (Item("PauElDeLasSenas"), 1f),
                (Item("Trufa"), 1f),
            });

            using (var scope = new PrefabUtility.EditPrefabContentsScope(ContentFolder + "Content_Chest.prefab"))
            {
                var root = scope.prefabContentsRoot;
                foreach (var name in new[] { "Marker", "Chest", "Reward" })
                {
                    var old = root.transform.Find(name);
                    if (old != null) Object.DestroyImmediate(old.gameObject);
                }

                var chest = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ChestPrefab), root.transform);
                chest.name = "Chest";
                chest.transform.localScale = Vector3.one * 2.2f; // de 0,64 m a 1,4 m: se tiene que ver desde la cámara de la sala
                chest.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // el cierre, hacia la cámara
                var solid = chest.AddComponent<BoxCollider>();
                solid.center = new Vector3(0f, 0.18f, 0f);
                solid.size = new Vector3(0.64f, 0.36f, 0.41f);

                var picture = new GameObject("Reward", typeof(SpriteRenderer), typeof(Billboard));
                picture.transform.SetParent(root.transform, false);
                picture.transform.localPosition = new Vector3(0f, 0.7f, 0f);

                var area = root.GetComponent<SphereCollider>();
                if (area == null) area = root.AddComponent<SphereCollider>();
                area.isTrigger = true;
                area.radius = 2.5f;
                area.center = Vector3.up;

                var treasure = root.GetComponent<TreasureChest>();
                if (treasure == null) treasure = root.AddComponent<TreasureChest>();
                treasure.SetUp(pool, FindDeep(chest.transform, "Tapa_Cofre"), picture.GetComponent<SpriteRenderer>());
            }
        }

        // ------------------------------------------------------------------ Tutorial

        public static void SetUpTutorial()
        {
            var catalog = EnsureRivals();

            // Primer duelo: es la partida de la abuela, así que la rival es ella (su retrato, en un naipe).
            using (var scope = new PrefabUtility.EditPrefabContentsScope(DreamFolder + "Content_CorridorDuel_Dream.prefab"))
            {
                var rival = FindDeep(scope.prefabContentsRoot.transform, "Rival");
                ClearVisual(rival);
                var card = new GameObject("Abuela", typeof(Billboard)).transform;
                card.SetParent(rival, false);
                card.localPosition = Vector3.up * 1.25f;
                PictureCard(card, AssetDatabase.LoadAssetAtPath<Sprite>(GrandmaPortrait), new Vector2(1.5f, 1.5f));
            }

            // Corona: los dos Reyes, con su ilustración.
            using (var scope = new PrefabUtility.EditPrefabContentsScope(DreamFolder + "Content_Crown.prefab"))
            {
                var kings = TutorialKings.Select(AssetDatabase.LoadAssetAtPath<CardData>).ToArray();
                var cards = scope.prefabContentsRoot.GetComponentsInChildren<Transform>(true).Where(t => t.name == "KingCard")
                    .OrderBy(t => t.localPosition.x).ToArray();
                for (int i = 0; i < cards.Length && i < kings.Length; i++)
                {
                    for (int c = cards[i].childCount - 1; c >= 0; c--) Object.DestroyImmediate(cards[i].GetChild(c).gameObject);
                    cards[i].localPosition = new Vector3(i == 0 ? -1.35f : 1.35f, 0.35f, 0f);
                    PictureCard(cards[i], kings[i].illustration, new Vector2(1.2f, 1.75f));
                }
                scope.prefabContentsRoot.GetComponentInChildren<KingPedestal>(true).SetKings(kings);
            }

            // Último duelo: rival del catálogo y Trufa en lugar del avión de papel.
            string practice = DreamFolder + "Content_Practice.prefab";
            ReplaceCube(practice, "Rival", catalog, RivalRole.Boss, "campeon");
            using (var scope = new PrefabUtility.EditPrefabContentsScope(practice))
            {
                var root = scope.prefabContentsRoot.transform;
                var pickup = root.GetComponentInChildren<CompanionPickup>(true);
                pickup.name = "Trufa";
                foreach (var name in new[] { "Plane", "Visual" })
                {
                    var old = pickup.transform.Find(name);
                    if (old != null) Object.DestroyImmediate(old.gameObject);
                }

                // Visual se mueve hasta la mesa; el dibujo flota dentro.
                var visual = new GameObject("Visual").transform;
                visual.SetParent(pickup.transform, false);
                var picture = new GameObject("Picture", typeof(SpriteRenderer), typeof(Billboard), typeof(DreamFloat));
                picture.transform.SetParent(visual, false);
                picture.transform.localPosition = Vector3.up * 0.95f;
                picture.GetComponent<DreamFloat>().SetUp(0.08f, 1.4f, 0f);
                FitSprite(picture.GetComponent<SpriteRenderer>(), AssetDatabase.LoadAssetAtPath<Sprite>(TrufaPicture), new Vector2(1.7f, 1.7f));

                var point = root.Find("TrufaPoint");
                if (point == null)
                {
                    point = new GameObject("TrufaPoint").transform;
                    point.SetParent(root, false);
                }
                point.localPosition = new Vector3(0.1f, 0f, 2.6f); // a la izquierda de la mesa, del lado del jugador

                var glow = pickup.transform.Find("Glow");
                pickup.SetUp(visual.gameObject, AssetDatabase.LoadAssetAtPath<ItemDefinition>(ItemsFolder + "Item_Trufa.asset"),
                             point, glow != null ? glow.gameObject : null);
            }
            AssetDatabase.SaveAssets();
        }

        /// <summary>Naipe de pie con una ilustración delante y un borde detrás.</summary>
        private static void PictureCard(Transform card, Sprite sprite, Vector2 size)
        {
            var edge = GameObject.CreatePrimitive(PrimitiveType.Cube);
            edge.name = "Edge";
            Object.DestroyImmediate(edge.GetComponent<Collider>());
            edge.transform.SetParent(card, false);
            edge.GetComponent<Renderer>().sharedMaterial = EdgeMaterial();

            var picture = new GameObject("Picture", typeof(SpriteRenderer)).transform;
            picture.SetParent(card, false);
            picture.localPosition = new Vector3(0f, 0f, -0.03f);
            var fitted = FitSprite(picture.GetComponent<SpriteRenderer>(), sprite, size);
            edge.transform.localScale = new Vector3(fitted.x + 0.1f, fitted.y + 0.1f, 0.04f);
        }

        /// <summary>Escala el dibujo para que quepa en <paramref name="max"/> metros. Devuelve lo que ocupa.</summary>
        private static Vector2 FitSprite(SpriteRenderer renderer, Sprite sprite, Vector2 max)
        {
            renderer.sprite = sprite;
            if (sprite == null) { Debug.LogError("[GameContentSetup] Falta una ilustración."); return max; }
            Vector2 natural = sprite.bounds.size;
            float scale = Mathf.Min(max.x / natural.x, max.y / natural.y);
            renderer.transform.localScale = Vector3.one * scale;
            return natural * scale;
        }

        private static Material EdgeMaterial()
        {
            const string path = RivalMaterials + "/M_Naipe_Borde.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", Hex(0xC6A363));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        // ------------------------------------------------------------------ Auxiliares

        private static Transform FindDeep(Transform parent, string name) =>
            parent.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }

        private static Color Hex(int rgb) => new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
    }
}
