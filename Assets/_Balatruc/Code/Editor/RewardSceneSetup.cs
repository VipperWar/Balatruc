using System;
using System.Linq;
using System.Text;
using Balatruc.Core.Cards;
using Balatruc.Deck;
using Balatruc.Presentation.Audio;
using Balatruc.Rewards;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Balatruc.EditorTools
{
    /// <summary>
    /// Balatruc > Recompensas > Montar escena Recompensa:
    ///   1. Actualiza <c>CardDataCatalog.asset</c>.
    ///   2. Asigna <c>Assets/_Balatruc/Audio/Music/recompensa.mp3</c> a <c>AudioLibrary.asset</c> (<c>rewardMusic</c>).
    ///   3. Crea y guarda la escena 2D <c>Assets/_Balatruc/Scenes/Recompensa.unity</c> con cámara ortográfica,
    ///      Canvas 1920x1080, cabecera de rondas, escenario central, flash de CraftCards, botones y <see cref="RewardSceneController"/>.
    ///   4. Añade <c>Recompensa.unity</c> a Build Settings si no estaba.
    /// </summary>
    public static class RewardSceneSetup
    {
        public const string ScenePath = "Assets/_Balatruc/Scenes/Recompensa.unity";
        private const string AudioLibraryPath = "Assets/_Balatruc/Resources/AudioLibrary.asset";
        private const string RewardMusicPath = "Assets/_Balatruc/Audio/Music/recompensa.mp3";
        private const string CardPrefabPath = "Assets/Ace Horizon Studios/CraftCards/Prefabs/Cards/Card_Template.prefab";
        private const string CardBackPath = "Assets/_Balatruc/Art/Cards/espanyola/reverso.png";
        private const string FlashOverlayPath = "Assets/Ace Horizon Studios/CraftCards/Art/Sprites/VFX/Flash_Overlay.png";

        private const string SuitLogosFolder = "Assets/_Balatruc/Art/Cards/Fondos/Palos";
        private const string LogoAnimePath = SuitLogosFolder + "/logo_anime.png";
        private const string LogoDeportesPath = SuitLogosFolder + "/logo_deportes.png";
        private const string LogoJuegosMesaPath = SuitLogosFolder + "/logo_juegos_mesa.png";
        private const string LogoCriaturasPath = SuitLogosFolder + "/logo_criaturas.png";

        // Paleta compartida con PartidaCartas, GestionMazo y DesignSystem_Balatruc.md
        private static readonly Color DarkBlueColor = new Color(0.054588795f, 0.07962082f, 0.15471691f, 1f);
        private static readonly Color FeltGreenColor = new Color32(17, 102, 79, 255);
        private static readonly Color Tinta = new Color32(0x03, 0x20, 0x27, 0xFF);
        private static readonly Color Crema = new Color32(0xFB, 0xEB, 0xC9, 0xFF);
        private static readonly Color Marfil = new Color32(0xFF, 0xF8, 0xEC, 0xFF);
        private static readonly Color Oro = new Color32(0xF9, 0xAC, 0x13, 0xFF);
        private static readonly Color Naranja = new Color32(0xEF, 0x7D, 0x1A, 0xFF);

        [MenuItem("Balatruc/Recompensas/Montar escena Recompensa")]
        public static void RunFromMenu()
        {
            string report = Run();
            Debug.Log("[RewardSceneSetup]\n" + report);
        }

        [MenuItem("Balatruc/Recompensas/Probar (Play)/3 Cartas aleatorias (1 ronda)", false, 50)]
        public static void TestCardChoiceInPlayMode()
        {
            if (!Application.isPlaying) { Debug.LogWarning("[RewardSceneSetup] Entra en Play Mode primero para lanzar la prueba."); return; }
            RewardSceneLauncher.Launch(RewardSetup.CreateCardChoice(cardsToOffer: 3, rounds: 1));
        }

        [MenuItem("Balatruc/Recompensas/Probar (Play)/3 Sobres con palo visible (3 cartas)", false, 51)]
        public static void TestBoosterSuitVisibleInPlayMode()
        {
            if (!Application.isPlaying) { Debug.LogWarning("[RewardSceneSetup] Entra en Play Mode primero para lanzar la prueba."); return; }
            RewardSceneLauncher.Launch(RewardSetup.CreateBoosterChoice(packsToOffer: 3, cardsPerPack: 3, showPackSuit: true, rounds: 1));
        }

        [MenuItem("Balatruc/Recompensas/Probar (Play)/3 Sobres misteriosos (2 rondas, Oros y Copas)", false, 52)]
        public static void TestBoosterMysteryTwoRoundsInPlayMode()
        {
            if (!Application.isPlaying) { Debug.LogWarning("[RewardSceneSetup] Entra en Play Mode primero para lanzar la prueba."); return; }
            RewardSceneLauncher.Launch(RewardSetup.CreateBoosterChoice(
                packsToOffer: 3,
                cardsPerPack: 3,
                showPackSuit: false,
                rounds: 2,
                allowedSuits: new[] { Suit.Oros, Suit.Copas }));
        }

        public static string Run()
        {
            var log = new StringBuilder();
            CardDataCatalog catalog = CardDataCatalogUpdater.UpdateCatalog();
            log.AppendLine($"Catálogo actualizado: {catalog.Cards.Count} cartas.");

            string tooltipReport = CardTooltipSetup.SetupAll();
            log.AppendLine(tooltipReport);

            WireRewardMusic(log);
            CreateRewardScene(log);
            EnsureInBuildSettings(log);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return log.ToString();
        }

        private static void WireRewardMusic(StringBuilder log)
        {
            AudioLibrary lib = AssetDatabase.LoadAssetAtPath<AudioLibrary>(AudioLibraryPath);
            if (lib == null)
            {
                log.AppendLine($"⚠ No encuentro {AudioLibraryPath}.");
                return;
            }

            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(RewardMusicPath);
            if (clip == null)
            {
                log.AppendLine($"⚠ No encuentro la música de recompensa en {RewardMusicPath}.");
                return;
            }

            lib.rewardMusic = clip;
            if (lib.rewardMusicVolume <= 0.01f) lib.rewardMusicVolume = 0.72f;
            EditorUtility.SetDirty(lib);
            log.AppendLine($"AudioLibrary: rewardMusic asignada a '{clip.name}' (vol {lib.rewardMusicVolume:0.00}).");
        }

        private static void CreateRewardScene(StringBuilder log)
        {
            GameObject cardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CardPrefabPath);
            if (cardPrefab == null) log.AppendLine($"⚠ No encuentro {CardPrefabPath}.");

            Sprite cardBack = LoadOrConfigureSprite(CardBackPath);
            if (cardBack == null) log.AppendLine($"⚠ No encuentro {CardBackPath}.");

            Sprite flashSprite = AssetDatabase.LoadAssetAtPath<Sprite>(FlashOverlayPath);
            if (flashSprite == null) log.AppendLine($"⚠ No encuentro {FlashOverlayPath}.");

            Scene previousActive = SceneManager.GetActiveScene();
            Scene existingOpen = SceneManager.GetSceneByPath(ScenePath);
            bool reuseOpenScene = existingOpen.IsValid() && existingOpen.isLoaded;
            Scene scene = reuseOpenScene
                ? existingOpen
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);

            try
            {
                SceneManager.SetActiveScene(scene);

                if (reuseOpenScene)
                {
                    foreach (GameObject root in scene.GetRootGameObjects())
                    {
                        UnityEngine.Object.DestroyImmediate(root);
                    }
                }

                // 1. Main Camera (2D ortográfica, igual que PartidaCartas y GestionMazo)
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                camGo.transform.position = new Vector3(0f, 0f, -10f);
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = 5f;
                cam.nearClipPlane = 0.3f;
                cam.farClipPlane = 1000f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = DarkBlueColor;
                camGo.AddComponent<AudioListener>();
                camGo.AddComponent<UniversalAdditionalCameraData>();

                // 2. Canvas 2D 1920x1080 ScreenSpaceCamera
                var canvasGo = new GameObject("Canvas_Recompensa",
                    typeof(RectTransform),
                    typeof(Canvas),
                    typeof(CanvasScaler),
                    typeof(GraphicRaycaster));
                var canvas = canvasGo.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 10f;
                canvas.additionalShaderChannels =
                    AdditionalCanvasShaderChannels.TexCoord1 |
                    AdditionalCanvasShaderChannels.Normal |
                    AdditionalCanvasShaderChannels.Tangent;

                var scaler = canvasGo.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;

                // 3. Fondo: marco azul oscuro exterior + tapete verde interior con ribete dorado y logos de palos
                var outerBg = CreatePanel(canvasGo.transform, "Fondo_Exterior", Vector2.zero, Vector2.one, DarkBlueColor);
                var feltPanel = CreateInsetPanel(outerBg, "Tapete_Central", 26f, 26f, 26f, 26f, FeltGreenColor);
                var feltOutline = feltPanel.gameObject.AddComponent<Outline>();
                feltOutline.effectColor = Oro;
                feltOutline.effectDistance = new Vector2(3f, -3f);

                CreateCornerSuitLogos(feltPanel, log);

                // 4. Cabecera superior (banda tinta + filete oro y naranja, Design System §8.6)
                var headerRect = CreateAnchoredPanel(
                    canvasGo.transform,
                    "Panel_Cabecera",
                    new Vector2(0f, 1f),
                    new Vector2(1f, 1f),
                    new Vector2(0.5f, 1f),
                    offsetMin: new Vector2(26f, -196f),
                    offsetMax: new Vector2(-26f, -26f),
                    color: new Color(Tinta.r, Tinta.g, Tinta.b, 0.94f));

                CreateStretchStrip(headerRect, "Filete_Superior_Oro", isTop: true, height: 4f, Oro);
                CreateStretchStrip(headerRect, "Filete_Inferior_Naranja", isTop: false, height: 4f, Naranja);

                var titleTmp = CreateText(
                    headerRect,
                    "Texto_Titulo",
                    "RECOMPENSA",
                    fontSize: 52f,
                    FontStyles.Bold,
                    Crema,
                    new Vector2(0f, 0.5f),
                    new Vector2(1f, 1f),
                    new Vector2(140f, 6f),
                    new Vector2(-140f, -14f));

                var subtitleTmp = CreateText(
                    headerRect,
                    "Texto_Subtitulo",
                    "Elige tu recompensa",
                    fontSize: 24f,
                    FontStyles.Normal,
                    Marfil,
                    new Vector2(0f, 0f),
                    new Vector2(1f, 0.5f),
                    new Vector2(140f, 14f),
                    new Vector2(-140f, -4f));

                // Insignia de ronda (arriba a la derecha dentro de la cabecera)
                CreateRoundBadge(headerRect, out GameObject roundBadgeGo, out TextMeshProUGUI roundBadgeTmp);

                // 5. Escenario central para cartas y sobres
                var stageGo = new GameObject("Contenedor_Escenario", typeof(RectTransform));
                stageGo.transform.SetParent(canvasGo.transform, false);
                var stageRect = (RectTransform)stageGo.transform;
                stageRect.anchorMin = Vector2.zero;
                stageRect.anchorMax = Vector2.one;
                stageRect.offsetMin = new Vector2(72f, 154f);
                stageRect.offsetMax = new Vector2(-72f, -214f);
                stageRect.pivot = new Vector2(0.5f, 0.5f);

                // 6. Barra inferior con botón principal, botón omitir y nota de tooltip
                var footerRect = CreateAnchoredPanel(
                    canvasGo.transform,
                    "Panel_Inferior",
                    new Vector2(0f, 0f),
                    new Vector2(1f, 0f),
                    new Vector2(0.5f, 0f),
                    offsetMin: new Vector2(26f, 26f),
                    offsetMax: new Vector2(-26f, 148f),
                    color: new Color(Tinta.r, Tinta.g, Tinta.b, 0.72f));

                CreateStretchStrip(footerRect, "Filete_Footer_Oro", isTop: true, height: 2f, new Color(Oro.r, Oro.g, Oro.b, 0.65f));

                CreateActionButton(
                    footerRect,
                    "Boton_Principal",
                    "Recoger cartas",
                    anchor: new Vector2(0.5f, 0.5f),
                    pivot: new Vector2(0.5f, 0.5f),
                    anchoredPos: new Vector2(0f, 4f),
                    size: new Vector2(340f, 62f),
                    bgColor: Oro,
                    borderColor: Tinta,
                    textColor: Tinta,
                    fontSize: 28f,
                    out Button primaryBtn,
                    out TextMeshProUGUI primaryBtnLabel);
                primaryBtn.gameObject.SetActive(false);

                var hintTmp = CreateText(
                    footerRect,
                    "Texto_Ayuda_Tooltip",
                    "Clic derecho o mantén el cursor sobre una carta para ver su efecto",
                    fontSize: 18f,
                    FontStyles.Italic,
                    new Color(Crema.r, Crema.g, Crema.b, 0.82f),
                    new Vector2(0f, 0f),
                    new Vector2(0.45f, 1f),
                    new Vector2(36f, 8f),
                    new Vector2(-12f, -8f));
                hintTmp.alignment = TextAlignmentOptions.MidlineLeft;

                // 7. Capa de destello (Flash_Overlay de CraftCards) encima de todo sin bloquear clics
                var flashGo = new GameObject("Flash_Overlay",
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Canvas),
                    typeof(Image));
                flashGo.transform.SetParent(canvasGo.transform, false);
                var flashCanvas = flashGo.GetComponent<Canvas>();
                flashCanvas.overrideSorting = true;
                flashCanvas.sortingOrder = 80;
                var flashRect = (RectTransform)flashGo.transform;
                flashRect.anchorMin = Vector2.zero;
                flashRect.anchorMax = Vector2.one;
                flashRect.offsetMin = Vector2.zero;
                flashRect.offsetMax = Vector2.zero;
                var flashImg = flashGo.GetComponent<Image>();
                flashImg.sprite = flashSprite;
                flashImg.color = new Color(1f, 0.97f, 0.85f, 0f);
                flashImg.raycastTarget = false;

                // 8. EventSystem con InputSystemUIInputModule
                var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                var inputModule = esGo.GetComponent<InputSystemUIInputModule>();
                inputModule.AssignDefaultActions();

                // 9. Controlador principal
                var managerGo = new GameObject("RecompensaManager");
                var controller = managerGo.AddComponent<RewardSceneController>();
                controller.SetUp(
                    titleTmp,
                    subtitleTmp,
                    roundBadgeGo,
                    roundBadgeTmp,
                    stageRect,
                    flashImg,
                    primaryBtn,
                    primaryBtnLabel,
                    cardPrefab,
                    cardBack);
                EditorUtility.SetDirty(controller);

                EditorSceneManager.MarkSceneDirty(scene);
                bool saved = reuseOpenScene
                    ? EditorSceneManager.SaveScene(scene)
                    : EditorSceneManager.SaveScene(scene, ScenePath);

                log.AppendLine(saved
                    ? $"Escena 2D creada y guardada en {ScenePath}."
                    : $"Error al guardar la escena en {ScenePath}.");
            }
            finally
            {
                if (!reuseOpenScene)
                {
                    if (previousActive.IsValid() && previousActive.isLoaded)
                    {
                        SceneManager.SetActiveScene(previousActive);
                    }
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        private static void CreateRoundBadge(Transform headerParent, out GameObject badgeGo, out TextMeshProUGUI badgeLabel)
        {
            badgeGo = new GameObject("Badge_Ronda",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(Outline));
            badgeGo.transform.SetParent(headerParent, false);

            var rect = (RectTransform)badgeGo.transform;
            rect.anchorMin = new Vector2(1f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.anchoredPosition = new Vector2(-36f, 0f);
            rect.sizeDelta = new Vector2(210f, 52f);

            var img = badgeGo.GetComponent<Image>();
            img.color = Oro;
            img.raycastTarget = false;

            var outline = badgeGo.GetComponent<Outline>();
            outline.effectColor = Tinta;
            outline.effectDistance = new Vector2(3f, -3f);

            badgeLabel = CreateText(
                badgeGo.transform,
                "Texto_Ronda",
                "RONDA 1 / 1",
                fontSize: 22f,
                FontStyles.Bold,
                Tinta,
                Vector2.zero,
                Vector2.one,
                new Vector2(8f, 4f),
                new Vector2(-8f, -4f));

            badgeGo.SetActive(false);
        }

        private static void CreateActionButton(
            Transform parent,
            string name,
            string labelText,
            Vector2 anchor,
            Vector2 pivot,
            Vector2 anchoredPos,
            Vector2 size,
            Color bgColor,
            Color borderColor,
            Color textColor,
            float fontSize,
            out Button button,
            out TextMeshProUGUI label)
        {
            var btnGo = new GameObject(name,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(Button),
                typeof(Outline));
            btnGo.transform.SetParent(parent, false);

            var rect = (RectTransform)btnGo.transform;
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;

            var img = btnGo.GetComponent<Image>();
            img.color = bgColor;

            var outline = btnGo.GetComponent<Outline>();
            outline.effectColor = borderColor;
            outline.effectDistance = new Vector2(3f, -3f);

            button = btnGo.GetComponent<Button>();
            button.targetGraphic = img;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.06f, 1.04f, 0.96f, 1f);
            colors.pressedColor = new Color(0.84f, 0.78f, 0.68f, 1f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.55f);
            button.colors = colors;

            label = CreateText(
                btnGo.transform,
                "Texto",
                labelText,
                fontSize,
                FontStyles.Bold,
                textColor,
                Vector2.zero,
                Vector2.one,
                new Vector2(12f, 4f),
                new Vector2(-12f, -4f));
        }

        private static void CreateCornerSuitLogos(Transform parent, StringBuilder log)
        {
            var container = new GameObject("Logos_Palos_Esquinas", typeof(RectTransform));
            container.transform.SetParent(parent, false);
            var rect = (RectTransform)container.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            PlaceCornerLogo(rect, "Logo_Anime_SupIzq", LoadOrConfigureSprite(LogoAnimePath), new Vector2(0f, 1f), new Vector2(56f, -210f), log);
            PlaceCornerLogo(rect, "Logo_Deportes_SupDer", LoadOrConfigureSprite(LogoDeportesPath), new Vector2(1f, 1f), new Vector2(-56f, -210f), log);
            PlaceCornerLogo(rect, "Logo_Criaturas_InfIzq", LoadOrConfigureSprite(LogoCriaturasPath), new Vector2(0f, 0f), new Vector2(56f, 152f), log);
            PlaceCornerLogo(rect, "Logo_JuegosMesa_InfDer", LoadOrConfigureSprite(LogoJuegosMesaPath), new Vector2(1f, 0f), new Vector2(-56f, 152f), log);
        }

        private static void PlaceCornerLogo(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 pos, StringBuilder log)
        {
            if (sprite == null)
            {
                log.AppendLine($"⚠ Falta sprite de palo para {name}.");
                return;
            }

            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);

            var rect = (RectTransform)go.transform;
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(68f, 68f);

            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.color = new Color(1f, 1f, 1f, 0.24f);
            img.raycastTarget = false;
        }

        private static RectTransform CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return rect;
        }

        private static RectTransform CreateInsetPanel(Transform parent, string name, float left, float right, float top, float bottom, Color color)
        {
            var rect = CreatePanel(parent, name, Vector2.zero, Vector2.one, color);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
            return rect;
        }

        private static RectTransform CreateAnchoredPanel(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 offsetMin,
            Vector2 offsetMax,
            Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return rect;
        }

        private static void CreateStretchStrip(Transform parent, string name, bool isTop, float height, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0f, isTop ? 1f : 0f);
            rect.anchorMax = new Vector2(1f, isTop ? 1f : 0f);
            rect.pivot = new Vector2(0.5f, isTop ? 1f : 0f);
            rect.offsetMin = new Vector2(0f, isTop ? -height : 0f);
            rect.offsetMax = new Vector2(0f, isTop ? 0f : height);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
        }

        private static TextMeshProUGUI CreateText(
            Transform parent,
            string name,
            string text,
            float fontSize,
            FontStyles style,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);

            var rect = (RectTransform)go.transform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            rect.pivot = new Vector2(0.5f, 0.5f);

            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.raycastTarget = false;
            if (TMP_Settings.defaultFontAsset != null) tmp.font = TMP_Settings.defaultFontAsset;

            var so = new SerializedObject(tmp);
            so.FindProperty("m_fontColor32").colorValue = color;
            so.ApplyModifiedPropertiesWithoutUndo();

            return tmp;
        }

        private static Sprite LoadOrConfigureSprite(string path)
        {
            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                bool changed = false;
                if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; changed = true; }
                if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; changed = true; }
                if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; changed = true; }
                if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }
                if (changed) importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void EnsureInBuildSettings(StringBuilder log)
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            int existingIndex = scenes.FindIndex(s => string.Equals(s.path, ScenePath, StringComparison.OrdinalIgnoreCase));
            if (existingIndex >= 0)
            {
                if (!scenes[existingIndex].enabled)
                {
                    scenes[existingIndex].enabled = true;
                    EditorBuildSettings.scenes = scenes.ToArray();
                    log.AppendLine($"Build Settings: habilitada {ScenePath}.");
                }
                else
                {
                    log.AppendLine($"Build Settings: {ScenePath} ya estaba incluida y habilitada.");
                }
                return;
            }

            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            log.AppendLine($"Build Settings: añadida {ScenePath}.");
        }
    }
}
