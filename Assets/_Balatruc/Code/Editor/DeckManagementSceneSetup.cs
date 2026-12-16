using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Balatruc.Combat;
using Balatruc.Deck;
using Balatruc.MainMenu;
using CraftCards;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Balatruc.EditorTools
{
    /// <summary>
    /// Balatruc > Mazo > Montar escena GestionMazo y enlazar MainMenu:
    ///   1. Crea la escena 2D <c>Assets/_Balatruc/Scenes/GestionMazo.unity</c>:
    ///      - Panel izquierdo azul oscuro (mismo color que Zona_Juego de PartidaCartas) con los 2 reyes activos uno encima del otro.
    ///      - Panel derecho verde (mismo color que el panel lateral de reyes de PartidaCartas) con todas las demás cartas del mazo a la vez.
    ///      - Botón «Salir» en la esquina inferior izquierda.
    ///      - Todas las cartas configuradas con hover pasivo (se levantan al pasar el ratón, sin clic ni arrastre).
    ///   2. Añade <c>GestionMazo.unity</c> a Build Settings si no estaba.
    ///   3. En <c>MainMenu.unity</c>, enlaza el On Click del objeto «Crear mazo» (<c>menu.item.deck</c>) a
    ///      <see cref="MainMenuController.OpenDeck"/>.
    /// </summary>
    public static class DeckManagementSceneSetup
    {
        private const string ScenePath = "Assets/_Balatruc/Scenes/GestionMazo.unity";
        private const string MainMenuScenePath = "Assets/_Balatruc/Scenes/MainMenu.unity";
        private const string CardPrefabPath = "Assets/Ace Horizon Studios/CraftCards/Prefabs/Cards/Card_Template.prefab";
        private const string SpanishCardsFolder = "Assets/_Balatruc/Content/Cards/espanyola";
        private const string ReyEspadasPath = SpanishCardsFolder + "/Rey_Espadas.asset";
        private const string ReyOrosPath = SpanishCardsFolder + "/Rey_Oros.asset";
        private const string SuitLogosFolder = "Assets/_Balatruc/Art/Cards/Fondos/Palos";
        private const string LogoBastosPath = SuitLogosFolder + "/logo_bastos.png";
        private const string LogoOrosPath = SuitLogosFolder + "/logo_oros.png";
        private const string LogoCopasPath = SuitLogosFolder + "/logo_copas.png";
        private const string LogoEspadasPath = SuitLogosFolder + "/logo_espadas.png";
        private const string BackArrowIconPath = "Assets/_Balatruc/Art/UI/icono_flecha_izquierda.png";
        private const string DeckKey = "menu.item.deck";
        private const long DeckKeyId = 10005;

        // Mismo azul oscuro que Zona_Juego en PartidaCartas.unity
        private static readonly Color DarkBluePanelColor = new Color(0.054588795f, 0.07962082f, 0.15471691f, 1f);
        // Mismo verde que Panel_Lateral_ReyesYCompaneros (tapete.jpg) en PartidaCartas.unity
        private static readonly Color FeltGreenPanelColor = new Color32(17, 102, 79, 255);
        // Azul-gris claro para los paneles desplegables
        private static readonly Color DrawerBlueGrayColor = new Color32(0x9A, 0xB0, 0xC2, 0xFF);
        private static readonly Color DrawerBorderColor = new Color32(0x5A, 0x70, 0x84, 0xFF);
        // Marrón madera para los botones desplegables
        private static readonly Color WoodButtonColor = new Color32(0x7A, 0x4B, 0x2A, 0xFF);
        private static readonly Color WoodBorderColor = new Color32(0x3D, 0x22, 0x10, 0xFF);
        private static readonly Color Crema = new Color32(0xFB, 0xEB, 0xC9, 0xFF);
        private static readonly Color Tinta = new Color32(0x03, 0x20, 0x27, 0xFF);

        [MenuItem("Balatruc/Mazo/Montar escena GestionMazo y enlazar MainMenu")]
        public static void RunFromMenu()
        {
            string report = Run();
            Debug.Log("[DeckManagementSceneSetup]\n" + report);
        }

        [MenuItem("Balatruc/Mazo/Resetear mazo a baraja española y vaciar colección")]
        public static void ResetDeckAndCollectionMenu()
        {
            PlayerCardCollection.ResetToSpanishDeckAndClearCollection();
            Debug.Log($"[DeckManagementSceneSetup] Mazo reseteado a la baraja española y colección vaciada ({PlayerCardCollection.FilePath}).");
        }

        [MenuItem("Balatruc/Mazo/Añadir todas las cartas especiales a la colección")]
        public static void AddAllSpecialCardsToCollectionMenu()
        {
            CardDataCatalog catalog = CardDataCatalogUpdater.UpdateCatalog();
            PlayerCardCollection.Reload();

            var alreadyPresent = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            ParticipantDeckConfig activeDeck = PlayerCardCollection.GetActiveDeckConfig(catalog);
            if (activeDeck != null)
            {
                if (activeDeck.reyes != null)
                {
                    for (int i = 0; i < activeDeck.reyes.Count; i++)
                    {
                        string key = CardDataCatalog.GetCardKey(activeDeck.reyes[i]);
                        if (!string.IsNullOrEmpty(key)) alreadyPresent.Add(key);
                    }
                }

                if (activeDeck.cartas != null)
                {
                    for (int i = 0; i < activeDeck.cartas.Count; i++)
                    {
                        string key = CardDataCatalog.GetCardKey(activeDeck.cartas[i]);
                        if (!string.IsNullOrEmpty(key)) alreadyPresent.Add(key);
                    }
                }
            }

            IReadOnlyList<string> ownedIds = PlayerCardCollection.OwnedCardIds;
            for (int i = 0; i < ownedIds.Count; i++)
            {
                if (!string.IsNullOrEmpty(ownedIds[i])) alreadyPresent.Add(ownedIds[i]);
            }

            var toAdd = new List<CardData>();
            int kingsAdded = 0;
            int cardsAdded = 0;

            for (int i = 0; i < catalog.Cards.Count; i++)
            {
                CardData card = catalog.Cards[i];
                if (card == null) continue;

                string assetPath = AssetDatabase.GetAssetPath(card);
                if (!string.IsNullOrEmpty(assetPath) &&
                    assetPath.StartsWith(SpanishCardsFolder, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string key = CardDataCatalog.GetCardKey(card);
                if (string.IsNullOrEmpty(key) || alreadyPresent.Contains(key)) continue;

                alreadyPresent.Add(key);
                toAdd.Add(card);
                if (CardDataCatalog.IsKing(card)) kingsAdded++;
                else cardsAdded++;
            }

            int added = PlayerCardCollection.GiveCards(toAdd);
            Debug.Log($"[DeckManagementSceneSetup] Añadidas {added} cartas especiales a la colección " +
                      $"({kingsAdded} reyes, {cardsAdded} cartas jugables) en {PlayerCardCollection.FilePath}.");
        }

        public static string Run()
        {
            var log = new StringBuilder();
            CardDataCatalog catalog = CardDataCatalogUpdater.UpdateCatalog();
            log.AppendLine($"Catálogo actualizado: {catalog.Cards.Count} cartas registradas en {CardDataCatalogUpdater.CatalogPath}.");
            CreateDeckScene(log);
            EnsureInBuildSettings(log);
            WireMainMenu(log);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return log.ToString();
        }

        private static void CreateDeckScene(StringBuilder log)
        {
            GameObject cardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CardPrefabPath);
            if (cardPrefab == null)
            {
                log.AppendLine($"⚠ No encuentro el prefab de carta en {CardPrefabPath}.");
            }

            List<CardData> defaultKings = LoadDefaultKings(log);
            List<CardData> defaultDeckCards = LoadDefaultSpanishDeckCards(log);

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

                // 1. Main Camera (2D ortográfica, igual que PartidaCartas)
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                camGo.transform.position = new Vector3(0f, 0f, -10f);
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = 5f;
                cam.nearClipPlane = 0.3f;
                cam.farClipPlane = 1000f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = DarkBluePanelColor;
                camGo.AddComponent<AudioListener>();
                camGo.AddComponent<UniversalAdditionalCameraData>();

                // 2. Canvas 2D (ScreenSpaceCamera a 1920x1080, igual que Canvas_Partida)
                var canvasGo = new GameObject("Canvas_GestionMazo",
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

                // 3. Panel izquierdo azul oscuro (25% ancho) con los 2 reyes activos y su desplegable independiente
                var leftPanel = CreatePanel(
                    canvasGo.transform,
                    "Panel_Reyes_Activos",
                    new Vector2(0f, 0f),
                    new Vector2(0.25f, 1f),
                    DarkBluePanelColor);

                var kingsContainer = CreateContainer(
                    leftPanel,
                    "Contenedor_Reyes",
                    offsetMin: new Vector2(24f, 96f),
                    offsetMax: new Vector2(-24f, -96f));

                var kingsDrawer = CreateDrawerPanel(
                    leftPanel,
                    "Desplegable_Reyes",
                    offsetMin: new Vector2(18f, 0f),
                    offsetMax: new Vector2(-18f, -96f),
                    buttonSize: new Vector2(240f, 52f),
                    closedLabel: "Reyes",
                    openLabel: "Cerrar",
                    emptyMessage: "No tienes reyes guardados");

                // 4. Panel derecho verde (75% restante) con logos de palos en las 4 esquinas, cartas y su desplegable independiente
                var rightPanel = CreatePanel(
                    canvasGo.transform,
                    "Panel_Cartas_Mazo",
                    new Vector2(0.25f, 0f),
                    new Vector2(1f, 1f),
                    FeltGreenPanelColor);

                CreateCornerSuitLogos(rightPanel, log);

                var deckCardsContainer = CreateContainer(
                    rightPanel,
                    "Contenedor_Cartas_Mazo",
                    offsetMin: new Vector2(64f, 96f),
                    offsetMax: new Vector2(-64f, -58f));

                var deckCardsDrawer = CreateDrawerPanel(
                    rightPanel,
                    "Desplegable_Cartas",
                    offsetMin: new Vector2(28f, 0f),
                    offsetMax: new Vector2(-28f, -96f),
                    buttonSize: new Vector2(280f, 52f),
                    closedLabel: "Cartas",
                    openLabel: "Cerrar",
                    emptyMessage: "No tienes cartas guardadas");

                // 5. Capa de selección para intercambio (por encima de cartas y desplegables, debajo del botón de salida)
                CreateSelectionOverlay(
                    canvasGo.transform,
                    out RectTransform selectionLayer,
                    out GameObject leftDimmer,
                    out GameObject rightDimmer,
                    out RectTransform leftAnchor,
                    out RectTransform rightAnchor,
                    out TextMeshProUGUI cancelHint);

                // 6. Botón de salir (flecha izquierda) en la esquina superior izquierda (sortingOrder alto para quedar siempre encima)
                var salirBtn = CreateExitButton(canvasGo.transform, log);

                // 7. EventSystem con InputSystemUIInputModule
                var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                var inputModule = esGo.GetComponent<InputSystemUIInputModule>();
                inputModule.AssignDefaultActions();

                // 8. Controlador de la escena + previsualización inicial de cartas
                var managerGo = new GameObject("GestionMazoManager");
                var controller = managerGo.AddComponent<DeckManagementController>();
                controller.SetUp(
                    salirBtn,
                    kingsContainer,
                    deckCardsContainer,
                    kingsDrawer,
                    deckCardsDrawer,
                    selectionLayer,
                    leftDimmer,
                    rightDimmer,
                    leftAnchor,
                    rightAnchor,
                    cancelHint,
                    cardPrefab,
                    defaultKings,
                    defaultDeckCards);
                controller.RebuildDisplay();
                EditorUtility.SetDirty(controller);

                EditorSceneManager.MarkSceneDirty(scene);
                bool saved = reuseOpenScene
                    ? EditorSceneManager.SaveScene(scene)
                    : EditorSceneManager.SaveScene(scene, ScenePath);
                log.AppendLine(saved
                    ? $"Escena 2D creada y guardada en {ScenePath} ({defaultKings.Count} reyes activos, {defaultDeckCards.Count} cartas de mazo)."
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

        private static RectTransform CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);

            var rect = (RectTransform)go.transform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0.5f);

            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;

            return rect;
        }

        private static RectTransform CreateContainer(Transform parent, string name, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            rect.pivot = new Vector2(0.5f, 0.5f);
            return rect;
        }

        private static DeckDrawerPanel CreateDrawerPanel(
            RectTransform parent,
            string name,
            Vector2 offsetMin,
            Vector2 offsetMax,
            Vector2 buttonSize,
            string closedLabel,
            string openLabel,
            string emptyMessage)
        {
            var rootGo = new GameObject(name,
                typeof(RectTransform),
                typeof(Canvas),
                typeof(GraphicRaycaster),
                typeof(DeckDrawerPanel));
            rootGo.transform.SetParent(parent, false);

            // Canvas propio con sortingOrder superior a las cartas (5..30) e inferior a Salir (60).
            var drawerCanvas = rootGo.GetComponent<Canvas>();
            drawerCanvas.overrideSorting = true;
            drawerCanvas.sortingOrder = 45;

            var areaRect = (RectTransform)rootGo.transform;
            areaRect.anchorMin = Vector2.zero;
            areaRect.anchorMax = Vector2.one;
            areaRect.offsetMin = offsetMin;
            areaRect.offsetMax = offsetMax;
            areaRect.pivot = new Vector2(0.5f, 0.5f);

            // Cuerpo desplegable azul-gris claro que crece desde la base hacia arriba
            var bodyGo = new GameObject("Fondo_Desplegable",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(Outline));
            bodyGo.transform.SetParent(rootGo.transform, false);

            var bodyRect = (RectTransform)bodyGo.transform;
            bodyRect.anchorMin = new Vector2(0f, 0f);
            bodyRect.anchorMax = new Vector2(1f, 0f);
            bodyRect.pivot = new Vector2(0.5f, 0f);
            bodyRect.anchoredPosition = Vector2.zero;
            bodyRect.sizeDelta = new Vector2(0f, 0f);

            var bodyImg = bodyGo.GetComponent<Image>();
            bodyImg.color = DrawerBlueGrayColor;
            bodyImg.raycastTarget = true;

            var bodyOutline = bodyGo.GetComponent<Outline>();
            bodyOutline.effectColor = DrawerBorderColor;
            bodyOutline.effectDistance = new Vector2(3f, -3f);

            // ScrollView interior con Viewport (RectMask2D), Content desplazable y Scrollbar lateral
            var scrollGo = new GameObject("ScrollView", typeof(RectTransform), typeof(ScrollRect));
            scrollGo.transform.SetParent(bodyGo.transform, false);
            var scrollRectTransform = (RectTransform)scrollGo.transform;
            scrollRectTransform.anchorMin = Vector2.zero;
            scrollRectTransform.anchorMax = Vector2.one;
            scrollRectTransform.offsetMin = new Vector2(8f, 4f);
            scrollRectTransform.offsetMax = new Vector2(-8f, -4f);

            // Imagen transparente en Viewport para recoger la rueda del ratón incluso sobre huecos entre cartas
            var viewportGo = new GameObject("Viewport", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(RectMask2D));
            viewportGo.transform.SetParent(scrollGo.transform, false);
            var viewportRect = (RectTransform)viewportGo.transform;
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = Vector2.zero;
            viewportRect.offsetMax = Vector2.zero;
            viewportRect.pivot = new Vector2(0.5f, 1f);
            var viewportImg = viewportGo.GetComponent<Image>();
            viewportImg.color = new Color(1f, 1f, 1f, 0f);
            viewportImg.raycastTarget = true;

            var contentGo = new GameObject("Content", typeof(RectTransform));
            contentGo.transform.SetParent(viewportGo.transform, false);
            var contentRect = (RectTransform)contentGo.transform;
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = Vector2.zero;

            var scrollbar = CreateVerticalScrollbar(scrollGo.transform);

            var scroll = scrollGo.GetComponent<ScrollRect>();
            scroll.content = contentRect;
            scroll.viewport = viewportRect;
            scroll.horizontal = false;
            scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.inertia = true;
            scroll.decelerationRate = 0.135f;
            scroll.scrollSensitivity = 48f;
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            scroll.verticalScrollbarSpacing = 6f;

            // Mensaje cuando el jugador aún no tiene cartas de ese tipo
            var emptyGo = new GameObject("Texto_Vacio",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TextMeshProUGUI));
            emptyGo.transform.SetParent(viewportGo.transform, false);
            var emptyRect = (RectTransform)emptyGo.transform;
            emptyRect.anchorMin = Vector2.zero;
            emptyRect.anchorMax = Vector2.one;
            emptyRect.offsetMin = new Vector2(24f, 24f);
            emptyRect.offsetMax = new Vector2(-24f, -24f);

            Color emptyColor = new Color(Tinta.r, Tinta.g, Tinta.b, 0.7f);
            var emptyTmp = emptyGo.GetComponent<TextMeshProUGUI>();
            emptyTmp.text = emptyMessage;
            emptyTmp.fontSize = 26f;
            emptyTmp.fontStyle = FontStyles.Italic;
            emptyTmp.alignment = TextAlignmentOptions.Center;
            emptyTmp.color = emptyColor;
            emptyTmp.raycastTarget = false;
            if (TMP_Settings.defaultFontAsset != null) emptyTmp.font = TMP_Settings.defaultFontAsset;
            var emptySo = new SerializedObject(emptyTmp);
            emptySo.FindProperty("m_fontColor32").colorValue = emptyColor;
            emptySo.ApplyModifiedPropertiesWithoutUndo();

            // Botón marrón madera que acompaña el borde superior del panel al abrirse
            var btnGo = new GameObject("Boton_Desplegable",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(Button),
                typeof(Outline));
            btnGo.transform.SetParent(rootGo.transform, false);

            var btnRect = (RectTransform)btnGo.transform;
            btnRect.anchorMin = new Vector2(0.5f, 0f);
            btnRect.anchorMax = new Vector2(0.5f, 0f);
            btnRect.pivot = new Vector2(0.5f, 0f);
            btnRect.anchoredPosition = Vector2.zero;
            btnRect.sizeDelta = buttonSize;

            var btnImg = btnGo.GetComponent<Image>();
            btnImg.color = WoodButtonColor;

            var btnOutline = btnGo.GetComponent<Outline>();
            btnOutline.effectColor = WoodBorderColor;
            btnOutline.effectDistance = new Vector2(2f, -2f);

            var button = btnGo.GetComponent<Button>();
            button.targetGraphic = btnImg;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.16f, 1.12f, 1.08f, 1f);
            colors.pressedColor = new Color(0.8f, 0.76f, 0.72f, 1f);
            colors.selectedColor = Color.white;
            button.colors = colors;

            var textGo = new GameObject("Texto",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TextMeshProUGUI));
            textGo.transform.SetParent(btnGo.transform, false);

            var textRect = (RectTransform)textGo.transform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            var tmp = textGo.GetComponent<TextMeshProUGUI>();
            tmp.text = closedLabel;
            tmp.fontSize = 26f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Crema;
            tmp.raycastTarget = false;
            if (TMP_Settings.defaultFontAsset != null)
            {
                tmp.font = TMP_Settings.defaultFontAsset;
            }
            var tmpSo = new SerializedObject(tmp);
            tmpSo.FindProperty("m_fontColor32").colorValue = Crema;
            tmpSo.ApplyModifiedPropertiesWithoutUndo();

            var drawer = rootGo.GetComponent<DeckDrawerPanel>();
            drawer.SetUp(areaRect, bodyRect, btnRect, button, tmp, scroll, viewportRect, contentRect, emptyTmp, closedLabel, openLabel);
            EditorUtility.SetDirty(drawer);
            return drawer;
        }

        private static Scrollbar CreateVerticalScrollbar(Transform parent)
        {
            var sbGo = new GameObject("Scrollbar_Vertical",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(Scrollbar));
            sbGo.transform.SetParent(parent, false);

            var sbRect = (RectTransform)sbGo.transform;
            sbRect.anchorMin = new Vector2(1f, 0f);
            sbRect.anchorMax = new Vector2(1f, 1f);
            sbRect.pivot = new Vector2(1f, 0.5f);
            sbRect.anchoredPosition = Vector2.zero;
            sbRect.sizeDelta = new Vector2(12f, 0f);

            var trackImg = sbGo.GetComponent<Image>();
            trackImg.color = new Color(DrawerBorderColor.r, DrawerBorderColor.g, DrawerBorderColor.b, 0.35f);

            var slidingArea = new GameObject("SlidingArea", typeof(RectTransform));
            slidingArea.transform.SetParent(sbGo.transform, false);
            var areaRect = (RectTransform)slidingArea.transform;
            areaRect.anchorMin = Vector2.zero;
            areaRect.anchorMax = Vector2.one;
            areaRect.offsetMin = new Vector2(2f, 2f);
            areaRect.offsetMax = new Vector2(-2f, -2f);

            var handleGo = new GameObject("Handle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            handleGo.transform.SetParent(slidingArea.transform, false);
            var handleRect = (RectTransform)handleGo.transform;
            handleRect.anchorMin = Vector2.zero;
            handleRect.anchorMax = Vector2.one;
            handleRect.offsetMin = Vector2.zero;
            handleRect.offsetMax = Vector2.zero;

            var handleImg = handleGo.GetComponent<Image>();
            handleImg.color = WoodButtonColor;

            var sb = sbGo.GetComponent<Scrollbar>();
            sb.direction = Scrollbar.Direction.BottomToTop;
            sb.targetGraphic = handleImg;
            sb.handleRect = handleRect;
            return sb;
        }

        private static void CreateCornerSuitLogos(RectTransform rightPanel, StringBuilder log)
        {
            const float panelWidth = 1440f;
            const float panelHeight = 1080f;

            CreateCornerSuitLogo(rightPanel, "Logo_Bastos", LogoBastosPath,
                anchor: new Vector2(0f, 1f), anchoredPos: new Vector2(78f, -78f),
                boxSize: new Vector2(155f, 155f), panelWidth, panelHeight, log);

            CreateCornerSuitLogo(rightPanel, "Logo_Oros", LogoOrosPath,
                anchor: new Vector2(1f, 1f), anchoredPos: new Vector2(-82f, -82f),
                boxSize: new Vector2(128f, 128f), panelWidth, panelHeight, log);

            CreateCornerSuitLogo(rightPanel, "Logo_Copas", LogoCopasPath,
                anchor: new Vector2(0f, 0f), anchoredPos: new Vector2(82f, 82f),
                boxSize: new Vector2(138f, 138f), panelWidth, panelHeight, log);

            CreateCornerSuitLogo(rightPanel, "Logo_Espadas", LogoEspadasPath,
                anchor: new Vector2(1f, 0f), anchoredPos: new Vector2(-78f, 78f),
                boxSize: new Vector2(162f, 162f), panelWidth, panelHeight, log);
        }

        private static void CreateCornerSuitLogo(
            RectTransform parent,
            string name,
            string spritePath,
            Vector2 anchor,
            Vector2 anchoredPos,
            Vector2 boxSize,
            float panelWidth,
            float panelHeight,
            StringBuilder log)
        {
            Sprite sprite = LoadOrConfigureSprite(spritePath);
            if (sprite == null)
            {
                log.AppendLine($"⚠ No encuentro el sprite de palo en {spritePath}.");
                return;
            }

            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);

            var rect = (RectTransform)go.transform;
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = boxSize;

            // Posición del centro del logo respecto al centro del panel para orientar la parte inferior (-Y) hacia el centro.
            float px = (anchor.x - 0.5f) * panelWidth + anchoredPos.x;
            float py = (anchor.y - 0.5f) * panelHeight + anchoredPos.y;
            Vector2 toCenter = new Vector2(-px, -py);
            float zAngle = Mathf.Atan2(toCenter.x, -toCenter.y) * Mathf.Rad2Deg;
            rect.localRotation = Quaternion.Euler(0f, 0f, zAngle);

            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.color = Color.white;
            img.raycastTarget = false;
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

        private static List<CardData> LoadDefaultKings(StringBuilder log)
        {
            var kings = new List<CardData>(2);
            var reyEspadas = AssetDatabase.LoadAssetAtPath<CardData>(ReyEspadasPath);
            var reyOros = AssetDatabase.LoadAssetAtPath<CardData>(ReyOrosPath);

            if (reyEspadas != null) kings.Add(reyEspadas);
            else log.AppendLine($"⚠ No encuentro {ReyEspadasPath}.");

            if (reyOros != null) kings.Add(reyOros);
            else log.AppendLine($"⚠ No encuentro {ReyOrosPath}.");

            return kings;
        }

        private static List<CardData> LoadDefaultSpanishDeckCards(StringBuilder log)
        {
            string[] guids = AssetDatabase.FindAssets("t:CardData", new[] { SpanishCardsFolder });
            var cards = new List<CardData>();

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (string.IsNullOrEmpty(path)) continue;

                CardData data = AssetDatabase.LoadAssetAtPath<CardData>(path);
                if (data == null) continue;

                // Los reyes van aparte en la sección de reyes activos; aquí solo las 22 cartas jugables.
                if (data.name.StartsWith("Rey_", StringComparison.OrdinalIgnoreCase)) continue;
                cards.Add(data);
            }

            cards.Sort((a, b) => string.Compare(a.id, b.id, StringComparison.OrdinalIgnoreCase));
            if (cards.Count == 0)
            {
                log.AppendLine($"⚠ No se encontraron cartas españolas jugables en {SpanishCardsFolder}.");
            }
            return cards;
        }

        private static void CreateSelectionOverlay(
            Transform canvasParent,
            out RectTransform selectionLayer,
            out GameObject leftDimmer,
            out GameObject rightDimmer,
            out RectTransform leftAnchor,
            out RectTransform rightAnchor,
            out TextMeshProUGUI cancelHint)
        {
            var layerGo = new GameObject("Capa_Seleccion",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(GraphicRaycaster));
            layerGo.transform.SetParent(canvasParent, false);

            var layerCanvas = layerGo.GetComponent<Canvas>();
            layerCanvas.overrideSorting = true;
            layerCanvas.sortingOrder = 55;

            selectionLayer = (RectTransform)layerGo.transform;
            selectionLayer.anchorMin = Vector2.zero;
            selectionLayer.anchorMax = Vector2.one;
            selectionLayer.offsetMin = Vector2.zero;
            selectionLayer.offsetMax = Vector2.zero;

            Color dimmerColor = new Color(Tinta.r, Tinta.g, Tinta.b, 0.72f);

            var leftDimmerRect = CreatePanel(selectionLayer, "Dimmer_Izquierda", new Vector2(0f, 0f), new Vector2(0.25f, 1f), dimmerColor);
            leftDimmerRect.GetComponent<Image>().raycastTarget = true;
            leftDimmer = leftDimmerRect.gameObject;
            leftDimmer.SetActive(false);

            var rightDimmerRect = CreatePanel(selectionLayer, "Dimmer_Derecha", new Vector2(0.25f, 0f), new Vector2(1f, 1f), dimmerColor);
            rightDimmerRect.GetComponent<Image>().raycastTarget = true;
            rightDimmer = rightDimmerRect.gameObject;
            rightDimmer.SetActive(false);

            leftAnchor = CreateAnchorPoint(selectionLayer, "Ancla_Seleccion_Izquierda", new Vector2(0.125f, 0.5f), new Vector2(0f, 20f));
            rightAnchor = CreateAnchorPoint(selectionLayer, "Ancla_Seleccion_Derecha", new Vector2(0.625f, 0.5f), new Vector2(0f, 20f));

            var hintGo = new GameObject("Texto_Cancelar",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TextMeshProUGUI));
            hintGo.transform.SetParent(selectionLayer, false);

            var hintRect = (RectTransform)hintGo.transform;
            hintRect.anchorMin = new Vector2(0.5f, 0.5f);
            hintRect.anchorMax = new Vector2(0.5f, 0.5f);
            hintRect.pivot = new Vector2(0.5f, 0.5f);
            hintRect.sizeDelta = new Vector2(420f, 70f);

            cancelHint = hintGo.GetComponent<TextMeshProUGUI>();
            cancelHint.text = "Pulsa la carta para cancelar";
            cancelHint.fontSize = 24f;
            cancelHint.fontStyle = FontStyles.Bold;
            cancelHint.alignment = TextAlignmentOptions.Center;
            cancelHint.color = Crema;
            cancelHint.raycastTarget = false;
            if (TMP_Settings.defaultFontAsset != null) cancelHint.font = TMP_Settings.defaultFontAsset;
            var hintSo = new SerializedObject(cancelHint);
            hintSo.FindProperty("m_fontColor32").colorValue = Crema;
            hintSo.ApplyModifiedPropertiesWithoutUndo();
            hintGo.SetActive(false);
        }

        private static RectTransform CreateAnchorPoint(Transform parent, string name, Vector2 anchor, Vector2 anchoredPosition)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = Vector2.zero;
            return rect;
        }

        private static Button CreateExitButton(Transform parent, StringBuilder log)
        {
            var btnGo = new GameObject("Boton_Salir",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Canvas),
                typeof(GraphicRaycaster),
                typeof(Image),
                typeof(Button),
                typeof(Outline));
            btnGo.transform.SetParent(parent, false);

            var btnCanvas = btnGo.GetComponent<Canvas>();
            btnCanvas.overrideSorting = true;
            btnCanvas.sortingOrder = 60;

            var rect = (RectTransform)btnGo.transform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(24f, -24f);
            rect.sizeDelta = new Vector2(84f, 56f);

            var image = btnGo.GetComponent<Image>();
            image.color = Crema;

            var outline = btnGo.GetComponent<Outline>();
            outline.effectColor = Tinta;
            outline.effectDistance = new Vector2(2f, -2f);

            var button = btnGo.GetComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.98f, 0.92f, 1f);
            colors.pressedColor = new Color(0.85f, 0.78f, 0.65f, 1f);
            colors.selectedColor = Color.white;
            button.colors = colors;

            var iconGo = new GameObject("Icono_Flecha",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            iconGo.transform.SetParent(btnGo.transform, false);

            var iconRect = (RectTransform)iconGo.transform;
            iconRect.anchorMin = Vector2.zero;
            iconRect.anchorMax = Vector2.one;
            iconRect.offsetMin = new Vector2(14f, 10f);
            iconRect.offsetMax = new Vector2(-14f, -10f);

            Sprite arrowSprite = LoadOrConfigureSprite(BackArrowIconPath);
            if (arrowSprite == null)
            {
                log.AppendLine($"⚠ No encuentro el icono de flecha en {BackArrowIconPath}.");
            }

            var iconImg = iconGo.GetComponent<Image>();
            iconImg.sprite = arrowSprite;
            iconImg.preserveAspect = true;
            iconImg.color = Tinta;
            iconImg.raycastTarget = false;

            return button;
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

        private static void WireMainMenu(StringBuilder log)
        {
            var scene = SceneManager.GetSceneByPath(MainMenuScenePath);
            bool openedHere = !scene.isLoaded;
            if (openedHere) scene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Additive);

            try
            {
                var roots = scene.GetRootGameObjects();
                var controller = roots.SelectMany(r => r.GetComponentsInChildren<MainMenuController>(true)).FirstOrDefault();
                if (controller == null)
                {
                    log.AppendLine($"⚠ No encuentro MainMenuController en {MainMenuScenePath}.");
                    return;
                }

                var interactables = roots.SelectMany(r => r.GetComponentsInChildren<InteractableObject>(true)).ToList();
                var deckObj = interactables.FirstOrDefault(IsDeckObject);
                if (deckObj == null)
                {
                    log.AppendLine($"⚠ No encuentro el objeto «Crear mazo» ({DeckKey}) en {MainMenuScenePath}.");
                    return;
                }

                bool alreadyWired = Enumerable.Range(0, deckObj.onClick.GetPersistentEventCount()).Any(i =>
                    deckObj.onClick.GetPersistentTarget(i) == controller &&
                    deckObj.onClick.GetPersistentMethodName(i) == nameof(MainMenuController.OpenDeck));

                if (!alreadyWired)
                {
                    var action = (UnityAction)Delegate.CreateDelegate(typeof(UnityAction), controller, nameof(MainMenuController.OpenDeck));
                    UnityEventTools.AddVoidPersistentListener(deckObj.onClick, action);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(deckObj);
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                    log.AppendLine($"MainMenu: «{deckObj.name}» («{deckObj.DisplayName}») enlazado a MainMenuController.OpenDeck y escena guardada.");
                }
                else
                {
                    log.AppendLine($"MainMenu: «{deckObj.name}» ya estaba enlazado a MainMenuController.OpenDeck.");
                }
            }
            finally
            {
                if (openedHere) EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static bool IsDeckObject(InteractableObject obj)
        {
            var so = new SerializedObject(obj);
            var keyId = so.FindProperty("label.m_TableEntryReference.m_KeyId");
            var key = so.FindProperty("label.m_TableEntryReference.m_Key");
            var display = so.FindProperty("displayName");
            return (keyId != null && keyId.longValue == DeckKeyId)
                || (key != null && key.stringValue == DeckKey)
                || (display != null && string.Equals(display.stringValue, "Crear mazo", StringComparison.OrdinalIgnoreCase));
        }
    }
}
