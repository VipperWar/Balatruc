using System;
using Balatruc.Presentation.Hud;
using Balatruc.Run;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.UI;

namespace Balatruc.Map
{
    /// <summary>
    /// HUD de la exploración (GDD 10.2 y 10.4):
    ///   · Arriba a la izquierda: «{semilla} - {piso}/{total}» (la semilla solo si se activa en Opciones)
    ///     y debajo el botón ESC (abre la pausa).
    ///   · Arriba en el centro: la brújula (CompassView), oculta por defecto.
    ///   · Abajo a la derecha: TAB (mazo de la expedición; aún no existe, avisa) y M (abre el mapa, MinimapView).
    /// Las teclas funcionan igual que los botones. Monta también el mapa y la brújula si la escena no los trae.
    /// La escala de la interfaz (GameplaySettings.HudScale) agranda cada grupo desde su esquina, sin moverlo.
    /// </summary>
    public sealed class ExplorationHud : MonoBehaviour
    {
        private static readonly Color Tinta = new Color32(0x03, 0x20, 0x27, 0xFF);
        private static readonly Color Crema = new Color32(0xFB, 0xEB, 0xC9, 0xFF);

        [SerializeField] private MapBuilder builder;
        [SerializeField] private MinimapView map;
        [SerializeField] private CompassView compass;

        [SerializeField] private Vector2 margin = new Vector2(24f, 20f);

        [Header("Textos (tabla UI)")]
        [SerializeField] private LocalizedString deckPending = new LocalizedString("UI", "hud.deck.pending");
        [SerializeField] private LocalizedString okLabel = new LocalizedString("UI", "ui.dialog.ok");
        [Tooltip("En el tutorial, en lugar de la semilla y el piso.")]
        [SerializeField] private LocalizedString tutorialLabel = new LocalizedString("UI", "tutorial.title");

        private Text info;
        private RectTransform topLeft;
        private RectTransform bottomRight;
        private int shownInfoKey = int.MinValue;
        private PauseMenu pause;

        /// <summary>Lo usa MapBuilder si la escena no trae HUD.</summary>
        public static ExplorationHud Ensure(MapBuilder mapBuilder)
        {
            var hud = FindFirstObjectByType<ExplorationHud>(FindObjectsInactive.Include);
            if (hud == null)
            {
                hud = mapBuilder.gameObject.AddComponent<ExplorationHud>();
                hud.builder = mapBuilder;
            }
            hud.EnsureParts();
            return hud;
        }

        private void EnsureParts()
        {
            if (builder == null) return;
            if (map == null) map = FindFirstObjectByType<MinimapView>(FindObjectsInactive.Include);
            if (map == null)
            {
                map = builder.gameObject.AddComponent<MinimapView>();
                map.SetUp(builder);
            }
            if (compass == null) compass = FindFirstObjectByType<CompassView>(FindObjectsInactive.Include);
            if (compass == null) compass = builder.gameObject.AddComponent<CompassView>();
            compass.SetUp(builder, map);
        }

        private void Start()
        {
            EnsureParts();
            Build();
            ApplyScale();
        }

        private void OnEnable() => GameplaySettings.Changed += ApplyScale;
        private void OnDisable() => GameplaySettings.Changed -= ApplyScale;

        private void ApplyScale()
        {
            var scale = Vector3.one * GameplaySettings.HudScale;
            if (topLeft != null) topLeft.localScale = scale;
            if (bottomRight != null) bottomRight.localScale = scale;
        }

        private void Update()
        {
            UpdateInfo();

            var keyboard = Keyboard.current;
            if (keyboard == null || !CanUseKeys()) return;
            if (keyboard.mKey.wasPressedThisFrame) ToggleMap();
            if (keyboard.tabKey.wasPressedThisFrame) OpenDeck();
        }

        // Ni en pausa, ni con un diálogo abierto, ni durante una partida de cartas.
        private bool CanUseKeys() =>
            Time.timeScale > 0f && !ConfirmDialog.IsOpen && !ConfirmDialog.ClosedThisFrame && !Balatruc.Combat.PartidaCartasLauncher.IsActive;

        // ------------------------------------------------------------------ Acciones

        private void OpenPause()
        {
            if (pause == null) pause = FindFirstObjectByType<PauseMenu>();
            if (map != null) map.Close();
            if (pause != null) pause.Open();
        }

        private void ToggleMap()
        {
            if (map != null) map.Toggle();
        }

        // Pendiente: el mazo de la expedición (GDD 10.4, Tab). De momento solo avisa.
        private void OpenDeck()
        {
            if (!CanUseKeys()) return;
            if (map != null) map.Close();
            var player = builder != null && builder.Navigator != null && builder.Navigator.Player != null
                ? builder.Navigator.Player.GetComponent<PlayerInteractor>()
                : null;
            if (player != null) player.LockControls(true);
            ConfirmDialog.Show(deckPending.GetLocalizedString(), okLabel.GetLocalizedString(),
                               onClosed: () => { if (player != null) player.LockControls(false); });
        }

        // ------------------------------------------------------------------ Semilla y piso

        private void UpdateInfo()
        {
            if (info == null) return;
            var run = RunManager.Instance != null ? RunManager.Instance.State : null;
            bool showSeed = GameplaySettings.MinimapShowSeed;
            if (run != null && run.tutorial)
            {
                // Sin caché: así sigue al idioma y a la carga de la tabla. Solo se reasigna si cambia.
                string label = tutorialLabel.GetLocalizedString();
                if (info.text != label) info.text = label;
                shownInfoKey = int.MinValue;
                return;
            }
            int key = run == null ? -1
                : unchecked((run.seed * 31 + run.floorIndex) * 31 + run.floorCount) * 2 + (showSeed ? 1 : 0);
            if (key == shownInfoKey) return;
            shownInfoKey = key;

            if (run == null) { info.text = ""; return; }
            string floor = $"{run.floorIndex + 1}/{run.floorCount}";
            info.text = showSeed ? $"{run.seed} - {floor}" : floor;
        }

        // ------------------------------------------------------------------ UI

        private void Build()
        {
            var canvasGo = new GameObject("ExplorationHud", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 60; // HUD: por debajo del mapa (250), la pausa (300), los diálogos (400) y el fundido (500)
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Cada esquina es un grupo con el pivote en la esquina: al escalar crece hacia dentro y no se mueve.
            topLeft = Group(canvasGo.transform, "TopLeft", new Vector2(0f, 1f), new Vector2(margin.x, -margin.y));
            bottomRight = Group(canvasGo.transform, "BottomRight", new Vector2(1f, 0f), new Vector2(-margin.x, margin.y));

            // Arriba a la izquierda: semilla y piso, y debajo ESC.
            info = NewText(topLeft, "Info", new Vector2(0f, 1f), Vector2.zero, new Vector2(500f, 36f), 28);
            info.alignment = TextAnchor.UpperLeft;
            KeyButton(topLeft, "Esc", "ESC", new Vector2(0f, 1f), new Vector2(0f, -44f), new Vector2(76f, 44f), OpenPause);

            // Abajo a la derecha: TAB encima de M.
            KeyButton(bottomRight, "Tab", "TAB", new Vector2(1f, 0f), new Vector2(0f, 54f), new Vector2(86f, 44f), OpenDeck);
            KeyButton(bottomRight, "Map", "M", new Vector2(1f, 0f), Vector2.zero, new Vector2(86f, 44f), ToggleMap);
        }

        private static RectTransform Group(Transform parent, string name, Vector2 corner, Vector2 position)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = corner;
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(500f, 120f);
            return rect;
        }

        /// <summary>Tecla dibujada como botón: borde crema, fondo tinta, esquinas rectas.</summary>
        private static void KeyButton(Transform parent, string name, string key, Vector2 corner, Vector2 position, Vector2 size, Action onClick)
        {
            var go = new GameObject($"Key {name}", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = corner;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var border = go.GetComponent<Image>();
            border.color = Crema;

            var inner = new GameObject("Background", typeof(RectTransform), typeof(Image));
            inner.transform.SetParent(go.transform, false);
            var innerRect = (RectTransform)inner.transform;
            innerRect.anchorMin = Vector2.zero;
            innerRect.anchorMax = Vector2.one;
            innerRect.offsetMin = new Vector2(3f, 3f);
            innerRect.offsetMax = new Vector2(-3f, -3f);
            var background = inner.GetComponent<Image>();
            background.color = new Color(Tinta.r, Tinta.g, Tinta.b, 0.85f);
            background.raycastTarget = false;

            var button = go.GetComponent<Button>();
            button.targetGraphic = border;
            button.onClick.AddListener(() => onClick());

            var label = NewText(go.transform, "Label", new Vector2(0.5f, 0.5f), Vector2.zero, size, 22);
            label.alignment = TextAnchor.MiddleCenter;
            label.text = key;
        }

        private static Text NewText(Transform parent, string name, Vector2 corner, Vector2 position, Vector2 size, int fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Outline));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = corner;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var text = go.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold;
            text.color = Crema;
            text.raycastTarget = false;
            var outline = go.GetComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.7f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            return text;
        }

        /// <summary>Lo usan las herramientas de editor al preparar la escena.</summary>
        public void SetUp(MapBuilder mapBuilder, MinimapView mapView, CompassView compassView)
        {
            builder = mapBuilder;
            map = mapView;
            compass = compassView;
        }
    }
}
