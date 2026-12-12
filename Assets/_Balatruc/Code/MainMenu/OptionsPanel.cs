using System;
using System.Collections.Generic;
using System.Linq;
using Balatruc.Core.Map;
using Balatruc.Presentation.Hud;
using Balatruc.Run;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace Balatruc.MainMenu
{
    /// <summary>
    /// Panel de opciones (prefab UI_OptionsPanel), en el menú principal y en la pausa. Va por pestañas, cada una con
    /// scroll vertical por si crece:
    ///   · General: idioma (un botón por idioma, con su nombre en ese idioma) y ver el tutorial.
    ///   · Gráficos: modo de pantalla y resolución (con «¿Mantener?» y vuelta atrás a los 10 s), VSync, límite de FPS,
    ///     calidad y niebla (DisplayOptions).
    ///   · Jugabilidad: modo de mapa (sala a sala o salas y pasillos, para la siguiente run), brújula y semilla.
    ///   · Sonido: volumen general, de la música y de los efectos (MusicPlayer, ChibiFootsteps).
    ///   · Controles: zoom con la rueda del ratón y, debajo, todas las teclas del juego y para qué sirve cada una
    ///     (GameControls), con su tecla en el teclado y el ratón y en el mando. De momento solo se leen.
    ///   · Accesibilidad: escala de la interfaz, reducir animaciones, resaltar objetos interactuables y opacidad y
    ///     escala del mapa (M).
    /// Va por encima de todo el juego (UiLayers.Options), incluida la pausa y los fundidos; sus diálogos, por encima
    /// de él. Solo hay uno abierto a la vez y, mientras lo está, Esc solo lo cierra a él (o a su diálogo).
    /// Todo se guarda en GameplaySettings. Si al prefab le faltan referencias, crea su UI por código
    /// (como el resto de paneles hasta que haya diseño); un prefab antiguo sin idioma o sin minimapa se amplía solo.
    /// Se cierra con el botón o con Esc.
    /// </summary>
    public sealed class OptionsPanel : MonoBehaviour
    {
        // Design System §3.1 (paleta núcleo).
        private static readonly Color Tinta = new Color32(0x03, 0x20, 0x27, 0xFF);
        private static readonly Color TintaSuave = new Color32(0x2E, 0x3B, 0x3F, 0xFF);
        private static readonly Color Crema = new Color32(0xFB, 0xEB, 0xC9, 0xFF);
        private static readonly Color Marfil = new Color32(0xFF, 0xF8, 0xEC, 0xFF);
        private static readonly Color Oro = new Color32(0xF9, 0xAC, 0x13, 0xFF);
        private static readonly Color Madera = new Color32(0x5A, 0x3E, 0x1D, 0xFF);

        [Header("Referencias (se crean solas si faltan)")]
        [SerializeField] private Text titleText;
        [SerializeField] private Text mapLabelText;
        [SerializeField] private Button roomsButton;
        [SerializeField] private Text roomsText;
        [SerializeField] private Button corridorsButton;
        [SerializeField] private Text corridorsText;
        [SerializeField] private Text descriptionText;
        [SerializeField] private Text noteText;
        [SerializeField] private Button closeButton;
        [SerializeField] private Text closeText;
        [SerializeField] private Text languageLabelText;
        [Tooltip("Contenedor de los botones de idioma: se rellenan al abrir, uno por idioma disponible.")]
        [SerializeField] private RectTransform languageRow;
        [SerializeField] private Text minimapLabelText;
        [SerializeField] private Slider opacitySlider;
        [SerializeField] private Text opacityLabelText;
        [SerializeField] private Text opacityValueText;
        [SerializeField] private Slider scaleSlider;
        [SerializeField] private Text scaleLabelText;
        [SerializeField] private Text scaleValueText;
        [SerializeField] private Text seedLabelText;
        [SerializeField] private Button seedToggleButton;
        [SerializeField] private Text seedToggleText;
        [SerializeField] private Text compassLabelText;
        [SerializeField] private Button compassToggleButton;
        [SerializeField] private Text compassToggleText;
        [SerializeField] private Slider hudScaleSlider;
        [SerializeField] private Text hudScaleLabelText;
        [SerializeField] private Text hudScaleValueText;
        [SerializeField] private Text tutorialLabelText;
        [SerializeField] private Button tutorialToggleButton;
        [SerializeField] private Text tutorialToggleText;
        [SerializeField] private Text zoomLabelText;
        [SerializeField] private Button zoomToggleButton;
        [SerializeField] private Text zoomToggleText;

        [Header("Pestañas (se crean solas si faltan)")]
        [Tooltip("Una página por pestaña, en orden: General, Jugabilidad, Sonido, Controles, Accesibilidad.")]
        [SerializeField] private RectTransform[] pages;
        [SerializeField] private Button[] tabButtons;
        [SerializeField] private Text[] tabTexts;
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private Text soundEmptyText;

        [Header("Gráficos y accesibilidad (se crean solas si faltan)")]
        [SerializeField] private SelectorRow windowModeRow = new SelectorRow();
        [SerializeField] private SelectorRow resolutionRow = new SelectorRow();
        [SerializeField] private ToggleRow vsyncRow = new ToggleRow();
        [SerializeField] private SelectorRow fpsRow = new SelectorRow();
        [SerializeField] private SelectorRow qualityRow = new SelectorRow();
        [SerializeField] private Text qualityNoteText;
        [SerializeField] private ToggleRow fogRow = new ToggleRow();
        [SerializeField] private SliderRow fogDensityRow = new SliderRow();
        [SerializeField] private ToggleRow reduceMotionRow = new ToggleRow();
        [SerializeField] private ToggleRow highlightRow = new ToggleRow();
        [Tooltip("Depuración: ganar los duelos sin jugar. Solo se ve en el editor y en builds de desarrollo.")]
        [SerializeField] private ToggleRow debugAutoWinRow = new ToggleRow();
        [SerializeField] private Text itemsLabelText;
        [SerializeField] private ToggleRow passiveItemsRow = new ToggleRow();
        [SerializeField] private SliderRow passiveOpacityRow = new SliderRow();

        [Header("Sonido (se crean solas si faltan)")]
        [SerializeField] private SliderRow masterVolumeRow = new SliderRow();
        [SerializeField] private SliderRow musicVolumeRow = new SliderRow();
        [SerializeField] private SliderRow sfxVolumeRow = new SliderRow();

        /// <summary>Fila «etiqueta · ‹ valor ›».</summary>
        [Serializable]
        private sealed class SelectorRow
        {
            public Text label;
            public Button prev;
            public Text value;
            public Button next;
            public bool IsMissing => label == null || prev == null || value == null || next == null;
        }

        /// <summary>Fila «etiqueta · botón Sí/No».</summary>
        [Serializable]
        private sealed class ToggleRow
        {
            public Text label;
            public Button button;
            public Text value;
            public bool IsMissing => label == null || button == null || value == null;
        }

        /// <summary>Fila «etiqueta · deslizador · valor».</summary>
        [Serializable]
        private sealed class SliderRow
        {
            public Text label;
            public Slider slider;
            public Text value;
            public bool IsMissing => label == null || slider == null || value == null;
        }

        [Header("Textos (tabla UI)")]
        [SerializeField] private LocalizedString title = new LocalizedString("UI", "menu.item.options");
        [SerializeField] private LocalizedString mapLabel = new LocalizedString("UI", "options.map.label");
        [SerializeField] private LocalizedString roomsLabel = new LocalizedString("UI", "options.map.rooms");
        [SerializeField] private LocalizedString corridorsLabel = new LocalizedString("UI", "options.map.corridors");
        [SerializeField] private LocalizedString roomsDescription = new LocalizedString("UI", "options.map.rooms.desc");
        [SerializeField] private LocalizedString corridorsDescription = new LocalizedString("UI", "options.map.corridors.desc");
        [SerializeField] private LocalizedString note = new LocalizedString("UI", "options.map.note");
        [SerializeField] private LocalizedString closeLabel = new LocalizedString("UI", "ui.close");
        [SerializeField] private LocalizedString languageLabel = new LocalizedString("UI", "options.language.label");
        [SerializeField] private LocalizedString minimapLabel = new LocalizedString("UI", "options.minimap.label");
        [SerializeField] private LocalizedString opacityLabel = new LocalizedString("UI", "options.minimap.opacity");
        [SerializeField] private LocalizedString scaleLabel = new LocalizedString("UI", "options.minimap.scale");
        [SerializeField] private LocalizedString seedLabel = new LocalizedString("UI", "options.minimap.seed");
        [SerializeField] private LocalizedString compassLabel = new LocalizedString("UI", "options.compass");
        [SerializeField] private LocalizedString hudScaleLabel = new LocalizedString("UI", "options.hud.scale");
        [Tooltip("Sí = el tutorial se muestra al empezar la próxima expedición (Repetir tutorial).")]
        [SerializeField] private LocalizedString tutorialLabel = new LocalizedString("UI", "options.tutorial");
        [Tooltip("Sí = la rueda del ratón acerca y aleja la cámara de exploración.")]
        [SerializeField] private LocalizedString zoomLabel = new LocalizedString("UI", "options.zoom");
        [SerializeField] private LocalizedString emptyLabel = new LocalizedString("UI", "options.empty");
        [SerializeField] private LocalizedString yesLabel = new LocalizedString("UI", "ui.yes");
        [SerializeField] private LocalizedString noLabel = new LocalizedString("UI", "ui.no");

        /// <summary>Orden del Canvas: por encima de cualquier otra interfaz del juego (pausa 300, diálogos 400, fundido 500).</summary>
        public const int SortingOrder = UiLayers.Options;

        private enum Tab { General, Graphics, Gameplay, Sound, Controls, Accessibility }
        private const int TabCount = 6;

        // Claves de la tabla UI de cada pestaña, en el orden de Tab.
        private static readonly string[] TabKeys =
        {
            "options.tab.general", "options.tab.graphics", "options.tab.gameplay",
            "options.tab.sound", "options.tab.controls", "options.tab.accessibility",
        };

        // Nombres de los niveles de calidad estándar (Very Low … Ultra), en el orden de Project Settings > Quality.
        private const int StandardQualityLevels = 6;

        // Segundos para confirmar un cambio de pantalla antes de volver al anterior.
        private const float KeepScreenSeconds = 10f;

        // Última pestaña abierta (en esta sesión del juego).
        private static int currentTab;

        /// <summary>Se dispara al cerrar el panel.</summary>
        public event Action Closed;

        private readonly List<(LocalizedString text, LocalizedString.ChangeHandler handler)> bindings =
            new List<(LocalizedString, LocalizedString.ChangeHandler)>();
        private string roomsDescriptionValue = "";
        private string corridorsDescriptionValue = "";
        private string yesValue = "Sí";
        private string noValue = "No";
        private readonly List<(Locale locale, Button button, Text label)> languageButtons = new List<(Locale, Button, Text)>();

        // Pestaña Controles: títulos (clave de la tabla UI y su texto) y una fila por control de GameControls.
        private readonly List<(string key, Text text)> controlHeaders = new List<(string, Text)>();
        private readonly List<(GameControls.Control control, Text label, Text keyboard, Text gamepad)> controlRows =
            new List<(GameControls.Control, Text, Text, Text)>();

        // Textos de la tabla UI que no se editan en el inspector (se piden por clave en OnEnable).
        private readonly Dictionary<string, string> texts = new Dictionary<string, string>();
        private bool keepScreenPending;
        private Coroutine keepScreenRoutine;

        // Nombre de cada idioma en ese mismo idioma (lo habitual en un selector de idioma).
        private static readonly Dictionary<string, string> NativeNames = new Dictionary<string, string>
        {
            { "es", "Español" },
            { "en", "English" },
            { "ca-ES-valencia", "Valencià" },
        };

        /// <summary>Panel creado por código, para cuando MainMenuController no tiene prefab asignado.</summary>
        public static OptionsPanel CreateDefault()
        {
            var go = new GameObject("UI_OptionsPanel");
            return go.AddComponent<OptionsPanel>(); // Awake crea la UI
        }

        private void Awake()
        {
            if (titleText == null || roomsButton == null || corridorsButton == null || closeButton == null) BuildDefaultUI();
            else if (languageRow == null || opacitySlider == null || seedToggleButton == null || compassToggleButton == null || hudScaleSlider == null || tutorialToggleButton == null || zoomToggleButton == null) EnsureSections(); // prefab de antes del idioma o del minimapa
            Layout(); // reparte todo en pestañas (también un prefab de antes de las pestañas)
            if (TryGetComponent<Canvas>(out var canvas)) canvas.sortingOrder = SortingOrder;
            for (int i = 0; i < TabCount; i++)
            {
                int tab = i;
                tabButtons[i].onClick.AddListener(() => ShowTab(tab));
            }

            windowModeRow.prev.onClick.AddListener(() => ChangeWindowMode(-1));
            windowModeRow.next.onClick.AddListener(() => ChangeWindowMode(+1));
            resolutionRow.prev.onClick.AddListener(() => ChangeResolution(+1)); // la lista va de mayor a menor
            resolutionRow.next.onClick.AddListener(() => ChangeResolution(-1));
            vsyncRow.button.onClick.AddListener(() => DisplayOptions.VSync = !DisplayOptions.VSync);
            fpsRow.prev.onClick.AddListener(() => ChangeFpsCap(-1));
            fpsRow.next.onClick.AddListener(() => ChangeFpsCap(+1));
            qualityRow.prev.onClick.AddListener(() => ChangeQuality(-1));
            qualityRow.next.onClick.AddListener(() => ChangeQuality(+1));
            fogRow.button.onClick.AddListener(() => DisplayOptions.FogEnabled = !DisplayOptions.FogEnabled);
            fogDensityRow.slider.minValue = DisplayOptions.FogDensityMin;
            fogDensityRow.slider.maxValue = DisplayOptions.FogDensityMax;
            fogDensityRow.slider.onValueChanged.AddListener(v => DisplayOptions.FogDensity = v);
            reduceMotionRow.button.onClick.AddListener(() => GameplaySettings.ReduceMotion = !GameplaySettings.ReduceMotion);
            highlightRow.button.onClick.AddListener(() => GameplaySettings.HighlightInteractables = !GameplaySettings.HighlightInteractables);
            debugAutoWinRow.button.onClick.AddListener(() => GameplaySettings.DebugAutoWinDuels = !GameplaySettings.DebugAutoWinDuels);
            passiveItemsRow.button.onClick.AddListener(() => GameplaySettings.ShowPassiveItems = !GameplaySettings.ShowPassiveItems);
            passiveOpacityRow.slider.minValue = GameplaySettings.PassiveItemsOpacityMin;
            passiveOpacityRow.slider.maxValue = GameplaySettings.PassiveItemsOpacityMax;
            passiveOpacityRow.slider.onValueChanged.AddListener(v => GameplaySettings.PassiveItemsOpacity = v);
            SetUpVolume(masterVolumeRow, v => GameplaySettings.MasterVolume = v);
            SetUpVolume(musicVolumeRow, v => GameplaySettings.MusicVolume = v);
            SetUpVolume(sfxVolumeRow, v => GameplaySettings.SfxVolume = v);

            roomsButton.onClick.AddListener(() => GameplaySettings.MapLayout = MapLayoutMode.RoomToRoom);
            corridorsButton.onClick.AddListener(() => GameplaySettings.MapLayout = MapLayoutMode.RoomCorridorRoom);
            closeButton.onClick.AddListener(Close);

            opacitySlider.minValue = GameplaySettings.MinimapOpacityMin;
            opacitySlider.maxValue = GameplaySettings.MinimapOpacityMax;
            scaleSlider.minValue = GameplaySettings.MinimapScaleMin;
            scaleSlider.maxValue = GameplaySettings.MinimapScaleMax;
            opacitySlider.onValueChanged.AddListener(v => GameplaySettings.MinimapOpacity = v);
            scaleSlider.onValueChanged.AddListener(v => GameplaySettings.MinimapScale = v);
            seedToggleButton.onClick.AddListener(() => GameplaySettings.MinimapShowSeed = !GameplaySettings.MinimapShowSeed);
            compassToggleButton.onClick.AddListener(() => GameplaySettings.CompassVisible = !GameplaySettings.CompassVisible);
            hudScaleSlider.minValue = GameplaySettings.HudScaleMin;
            hudScaleSlider.maxValue = GameplaySettings.HudScaleMax;
            hudScaleSlider.onValueChanged.AddListener(v => GameplaySettings.HudScale = v);
            // Sí = verlo otra vez: el portátil lleva al tutorial en la próxima expedición nueva.
            tutorialToggleButton.onClick.AddListener(() => GameplaySettings.TutorialCompleted = !GameplaySettings.TutorialCompleted);
            zoomToggleButton.onClick.AddListener(() => GameplaySettings.WheelZoom = !GameplaySettings.WheelZoom);
        }

        private void OnEnable()
        {
            Bind(title, v => Set(titleText, v));
            Bind(mapLabel, v => Set(mapLabelText, v));
            Bind(roomsLabel, v => Set(roomsText, v));
            Bind(corridorsLabel, v => Set(corridorsText, v));
            Bind(roomsDescription, v => { roomsDescriptionValue = v; Refresh(); });
            Bind(corridorsDescription, v => { corridorsDescriptionValue = v; Refresh(); });
            Bind(note, v => Set(noteText, v));
            Bind(closeLabel, v => Set(closeText, v));
            Bind(languageLabel, v => Set(languageLabelText, v));
            Bind(minimapLabel, v => Set(minimapLabelText, v));
            Bind(opacityLabel, v => Set(opacityLabelText, v));
            Bind(scaleLabel, v => Set(scaleLabelText, v));
            Bind(seedLabel, v => Set(seedLabelText, v));
            Bind(compassLabel, v => Set(compassLabelText, v));
            Bind(hudScaleLabel, v => Set(hudScaleLabelText, v));
            Bind(tutorialLabel, v => Set(tutorialLabelText, v));
            Bind(zoomLabel, v => Set(zoomLabelText, v));
            for (int i = 0; i < TabCount; i++)
            {
                var label = tabTexts[i];
                BindKey(TabKeys[i], v => Set(label, v));
            }
            Bind(emptyLabel, v => Set(soundEmptyText, v));

            BindKey("options.gfx.window", v => Set(windowModeRow.label, v));
            BindKey("options.gfx.resolution", v => Set(resolutionRow.label, v));
            BindKey("options.gfx.vsync", v => Set(vsyncRow.label, v));
            BindKey("options.gfx.fps", v => Set(fpsRow.label, v));
            BindKey("options.gfx.quality", v => Set(qualityRow.label, v));
            BindKey("options.gfx.quality.note", v => Set(qualityNoteText, v));
            BindKey("options.gfx.fog", v => Set(fogRow.label, v));
            BindKey("options.gfx.fog.density", v => Set(fogDensityRow.label, v));
            BindKey("options.accessibility.motion", v => Set(reduceMotionRow.label, v));
            BindKey("options.accessibility.highlight", v => Set(highlightRow.label, v));
            BindKey("options.debug.autowin", v => Set(debugAutoWinRow.label, v));
            BindKey("options.items.label", v => Set(itemsLabelText, v));
            BindKey("options.items.passives", v => Set(passiveItemsRow.label, v));
            BindKey("options.items.opacity", v => Set(passiveOpacityRow.label, v));
            BindKey("options.sound.master", v => Set(masterVolumeRow.label, v));
            BindKey("options.sound.music", v => Set(musicVolumeRow.label, v));
            BindKey("options.sound.sfx", v => Set(sfxVolumeRow.label, v));
            // Valores que se pintan en Refresh.
            foreach (var key in new[] { "options.gfx.window.0", "options.gfx.window.1", "options.gfx.window.2",
                                        "options.gfx.fps.none", "options.gfx.fps.vsync",
                                        "options.gfx.keep", "options.gfx.keep.yes", "options.gfx.keep.no" })
                BindKey(key, null);
            for (int i = 0; i < StandardQualityLevels; i++) BindKey($"options.gfx.quality.{i}", null);
            foreach (string key in GameControls.TextKeys) BindKey(key, null);
            Bind(yesLabel, v => { yesValue = v; Refresh(); });
            Bind(noLabel, v => { noValue = v; Refresh(); });

            GameplaySettings.Changed += Refresh;
            DisplayOptions.Changed += Refresh;
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
            BuildLanguageButtons();
            Refresh();
        }

        private void OnDisable()
        {
            foreach (var (text, handler) in bindings) text.StringChanged -= handler;
            bindings.Clear();
            GameplaySettings.Changed -= Refresh;
            DisplayOptions.Changed -= Refresh;
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
            UiLayers.OptionsOpen = false;
        }

        private void OnDestroy()
        {
            if (gameObject.activeSelf) UiLayers.OptionsOpen = false;
        }

        private void Update()
        {
            // Con un diálogo de Opciones abierto (p. ej., «¿Mantener esta pantalla?»), Esc es para el diálogo.
            if (ConfirmDialog.IsOpen || ConfirmDialog.ClosedThisFrame) return;
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) Close();
        }

        /// <summary>Abre el panel. Si ya hay otro panel de Opciones abierto, no hace nada (solo uno a la vez).</summary>
        public void Open()
        {
            if (UiLayers.OptionsOpen && !gameObject.activeSelf) return;
            EnsureEventSystem();
            UiLayers.OptionsOpen = true;
            gameObject.SetActive(true);
            ShowTab(currentTab);
            Refresh();
        }

        public void Close()
        {
            if (!gameObject.activeSelf || keepScreenPending) return;
            gameObject.SetActive(false); // OnDisable libera UiLayers.OptionsOpen
            Closed?.Invoke();
        }

        // ------------------------------------------------------------------ Estado

        private void Refresh()
        {
            if (roomsButton == null) return;
            bool corridors = GameplaySettings.MapLayout == MapLayoutMode.RoomCorridorRoom;
            Paint(roomsButton, roomsText, selected: !corridors);
            Paint(corridorsButton, corridorsText, selected: corridors);
            Set(descriptionText, corridors ? corridorsDescriptionValue : roomsDescriptionValue);

            if (opacitySlider != null)
            {
                opacitySlider.SetValueWithoutNotify(GameplaySettings.MinimapOpacity);
                Set(opacityValueText, $"{Mathf.RoundToInt(GameplaySettings.MinimapOpacity * 100f)} %");
            }
            if (scaleSlider != null)
            {
                scaleSlider.SetValueWithoutNotify(GameplaySettings.MinimapScale);
                Set(scaleValueText, $"{GameplaySettings.MinimapScale:0.0}×");
            }

            if (seedToggleButton != null)
            {
                bool showSeed = GameplaySettings.MinimapShowSeed;
                Paint(seedToggleButton, seedToggleText, selected: showSeed);
                Set(seedToggleText, showSeed ? yesValue : noValue);
            }
            if (hudScaleSlider != null)
            {
                hudScaleSlider.SetValueWithoutNotify(GameplaySettings.HudScale);
                Set(hudScaleValueText, $"{GameplaySettings.HudScale:0.00}×");
            }
            if (compassToggleButton != null)
            {
                bool showCompass = GameplaySettings.CompassVisible;
                Paint(compassToggleButton, compassToggleText, selected: showCompass);
                Set(compassToggleText, showCompass ? yesValue : noValue);
            }

            if (tutorialToggleButton != null)
            {
                bool showTutorial = !GameplaySettings.TutorialCompleted;
                Paint(tutorialToggleButton, tutorialToggleText, selected: showTutorial);
                Set(tutorialToggleText, showTutorial ? yesValue : noValue);
            }

            if (zoomToggleButton != null)
            {
                bool zoom = GameplaySettings.WheelZoom;
                Paint(zoomToggleButton, zoomToggleText, selected: zoom);
                Set(zoomToggleText, zoom ? yesValue : noValue);
            }

            RefreshGraphics();
            if (!reduceMotionRow.IsMissing)
            {
                bool reduce = GameplaySettings.ReduceMotion;
                Paint(reduceMotionRow.button, reduceMotionRow.value, selected: reduce);
                Set(reduceMotionRow.value, reduce ? yesValue : noValue);
            }
            if (!highlightRow.IsMissing)
            {
                bool highlight = GameplaySettings.HighlightInteractables;
                Paint(highlightRow.button, highlightRow.value, selected: highlight);
                Set(highlightRow.value, highlight ? yesValue : noValue);
            }
            if (!debugAutoWinRow.IsMissing)
            {
                bool autoWin = GameplaySettings.DebugAutoWinDuels;
                Paint(debugAutoWinRow.button, debugAutoWinRow.value, selected: autoWin);
                Set(debugAutoWinRow.value, autoWin ? yesValue : noValue);
            }
            if (!passiveItemsRow.IsMissing && !passiveOpacityRow.IsMissing)
            {
                bool showPassives = GameplaySettings.ShowPassiveItems;
                Paint(passiveItemsRow.button, passiveItemsRow.value, selected: showPassives);
                Set(passiveItemsRow.value, showPassives ? yesValue : noValue);
                passiveOpacityRow.slider.interactable = showPassives; // sin pasivos en pantalla no hay nada que aclarar
                passiveOpacityRow.slider.SetValueWithoutNotify(GameplaySettings.PassiveItemsOpacity);
                Set(passiveOpacityRow.value, $"{Mathf.RoundToInt(GameplaySettings.PassiveItemsOpacity * 100f)} %");
            }
            RefreshVolume(masterVolumeRow, GameplaySettings.MasterVolume);
            RefreshVolume(musicVolumeRow, GameplaySettings.MusicVolume);
            RefreshVolume(sfxVolumeRow, GameplaySettings.SfxVolume);
            RefreshControls();

            if (tabButtons != null)
                for (int i = 0; i < tabButtons.Length; i++)
                    if (tabButtons[i] != null) Paint(tabButtons[i], tabTexts[i], selected: i == currentTab);

            var selected = LocalizationSettings.SelectedLocale;
            foreach (var (locale, button, label) in languageButtons)
                if (button != null) Paint(button, label, selected: locale == selected);
        }

        private void OnLocaleChanged(Locale _) => Refresh();

        // ------------------------------------------------------------------ Idioma

        /// <summary>Un botón por idioma disponible. Espera a que Localization termine de cargar.</summary>
        private void BuildLanguageButtons()
        {
            if (languageRow == null) return;
            var init = LocalizationSettings.InitializationOperation;
            if (!init.IsDone)
            {
                init.Completed += _ => { if (this != null && isActiveAndEnabled) BuildLanguageButtons(); };
                return;
            }

            foreach (Transform child in languageRow) Destroy(child.gameObject);
            languageButtons.Clear();

            var locales = LocalizationSettings.AvailableLocales.Locales;
            const float width = 240f, spacing = 20f;
            float start = -(locales.Count - 1) * (width + spacing) * 0.5f;
            for (int i = 0; i < locales.Count; i++)
            {
                var locale = locales[i];
                var button = CreateButton(languageRow, $"Language_{locale.Identifier.Code}", new Vector2(start + i * (width + spacing), 0f),
                                          new Vector2(width, 70f), Crema, Tinta, 28, out var label);
                label.text = NativeNames.TryGetValue(locale.Identifier.Code, out var name) ? name : locale.LocaleName;
                button.onClick.AddListener(() => GameplaySettings.SetLanguage(locale));
                languageButtons.Add((locale, button, label));
            }
            Refresh();
        }

        private static void Paint(Button button, Text label, bool selected)
        {
            if (button.targetGraphic != null) button.targetGraphic.color = selected ? Oro : Crema;
            if (label != null) label.fontStyle = selected ? FontStyle.Bold : FontStyle.Normal;
        }

        private void Bind(LocalizedString text, Action<string> apply)
        {
            if (text == null || text.IsEmpty) return;
            LocalizedString.ChangeHandler handler = value => apply(value);
            bindings.Add((text, handler));
            text.StringChanged += handler; // se dispara al suscribirse si la tabla ya está cargada
        }

        private static void Set(Text text, string value)
        {
            if (text != null) text.text = value;
        }

        /// <summary>Sin Boot (MainMenu abierto solo en el editor) no hay EventSystem y los botones no responden.</summary>
        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            Debug.LogWarning("[OptionsPanel] No hay EventSystem (¿MainMenu abierto sin Boot?). Se crea uno temporal.");
            new GameObject("EventSystem (temporal)", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        // ------------------------------------------------------------------ UI por defecto

        /// <summary>
        /// Crea Canvas, ventana, los dos botones de modo y el de cerrar. Lo usa la herramienta
        /// Balatruc > Menú > Crear prefab de opciones para que el prefab se pueda retocar a mano.
        /// </summary>
        [ContextMenu("Crear UI de opciones")]
        public void BuildDefaultUI()
        {
            var canvas = GetOrAdd<Canvas>(gameObject);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            var scaler = GetOrAdd<CanvasScaler>(gameObject);
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            GetOrAdd<GraphicRaycaster>(gameObject);

            // Fondo oscuro que tapa la habitación y recoge los clics.
            var dimmer = CreateImage(transform, "Dimmer", new Color(Tinta.r, Tinta.g, Tinta.b, 0.75f));
            Stretch((RectTransform)dimmer.transform);

            var window = CreateImage(dimmer.transform, "Window", Marfil);
            AddOutline(window.gameObject, 4f);

            titleText = CreateText(window.transform, "Title", 56, Tinta, Vector2.zero, new Vector2(820f, 80f));
            mapLabelText = CreateText(window.transform, "MapLabel", 30, Madera, Vector2.zero, new Vector2(820f, 50f));

            roomsButton = CreateButton(window.transform, "RoomsButton", Vector2.zero, new Vector2(360f, 90f), Crema, Tinta, 32, out roomsText);
            corridorsButton = CreateButton(window.transform, "CorridorsButton", Vector2.zero, new Vector2(360f, 90f), Crema, Tinta, 32, out corridorsText);

            descriptionText = CreateText(window.transform, "Description", 26, TintaSuave, Vector2.zero, new Vector2(780f, 110f));
            descriptionText.horizontalOverflow = HorizontalWrapMode.Wrap;
            noteText = CreateText(window.transform, "Note", 22, Madera, Vector2.zero, new Vector2(780f, 40f));
            noteText.fontStyle = FontStyle.Italic;

            closeButton = CreateButton(window.transform, "CloseButton", Vector2.zero, new Vector2(260f, 70f), Tinta, Crema, 30, out closeText);

            EnsureSections();
            Layout();
        }

        /// <summary>
        /// Crea las secciones que falten (idioma y minimapa) y coloca toda la ventana. También amplía un prefab
        /// antiguo, por eso recoloca los elementos que ya existen.
        /// </summary>
        public void EnsureSections()
        {
            var window = (RectTransform)titleText.transform.parent;
            window.sizeDelta = new Vector2(900f, 1080f);

            if (languageLabelText == null)
                languageLabelText = CreateText(window, "LanguageLabel", 30, Madera, Vector2.zero, new Vector2(820f, 50f));
            if (languageRow == null)
            {
                var row = new GameObject("LanguageRow", typeof(RectTransform));
                row.transform.SetParent(window, false);
                languageRow = (RectTransform)row.transform;
                languageRow.sizeDelta = new Vector2(820f, 70f);
            }

            if (minimapLabelText == null)
                minimapLabelText = CreateText(window, "MinimapLabel", 30, Madera, Vector2.zero, new Vector2(820f, 50f));
            if (opacitySlider == null)
                opacitySlider = CreateSliderRow(window, "Opacity", -125f, out opacityLabelText, out opacityValueText);
            if (scaleSlider == null)
                scaleSlider = CreateSliderRow(window, "Scale", -180f, out scaleLabelText, out scaleValueText);
            if (seedToggleButton == null)
                seedToggleButton = CreateToggleRow(window, "Seed", -240f, out seedLabelText, out seedToggleText);
            if (compassToggleButton == null)
                compassToggleButton = CreateToggleRow(window, "Compass", -300f, out compassLabelText, out compassToggleText);
            if (hudScaleSlider == null)
                hudScaleSlider = CreateSliderRow(window, "HudScale", -360f, out hudScaleLabelText, out hudScaleValueText);
            if (tutorialToggleButton == null)
                tutorialToggleButton = CreateToggleRow(window, "Tutorial", -395f, out tutorialLabelText, out tutorialToggleText);
            if (zoomToggleButton == null)
                zoomToggleButton = CreateToggleRow(window, "Zoom", -450f, out zoomLabelText, out zoomToggleText);

            Place(titleText, 480f);
            Place(mapLabelText, 375f);
            Place(roomsButton, 300f, -200f);
            Place(corridorsButton, 300f, 200f);
            Place(descriptionText, 200f);
            Place(noteText, 130f);
            Place(languageLabelText, 70f);
            Place(languageRow, 5f);
            Place(minimapLabelText, -70f);
            // Filas de deslizadores y Sí/No (recolocadas por si vienen de un prefab antiguo).
            PlaceRow(opacityLabelText, opacitySlider, opacityValueText, -120f);
            PlaceRow(scaleLabelText, scaleSlider, scaleValueText, -175f);
            PlaceRow(seedLabelText, seedToggleButton, null, -230f);
            PlaceRow(compassLabelText, compassToggleButton, null, -285f);
            PlaceRow(hudScaleLabelText, hudScaleSlider, hudScaleValueText, -340f);
            PlaceRow(tutorialLabelText, tutorialToggleButton, null, -395f);
            PlaceRow(zoomLabelText, zoomToggleButton, null, -450f);
            Place(closeButton, -500f);
        }

        // ------------------------------------------------------------------ Pestañas

        private const float LabelX = -280f, ToggleX = -90f, SliderX = 40f, ValueX = 330f;

        /// <summary>
        /// Coloca la ventana con pestañas: título, barra de pestañas, zona con scroll (una página por pestaña) y cerrar.
        /// Crea lo que falte y mete cada opción en su fila de su pestaña. Se puede repetir sin duplicar nada, así que
        /// también convierte un prefab de antes de las pestañas.
        /// </summary>
        private void Layout()
        {
            var window = (RectTransform)titleText.transform.parent;
            window.sizeDelta = new Vector2(1040f, 900f);
            Place(titleText, 390f);

            if (tabButtons == null || tabButtons.Length != TabCount || tabButtons.Any(b => b == null))
            {
                if (tabButtons != null) foreach (var old in tabButtons) if (old != null) Discard(old.gameObject);
                tabButtons = new Button[TabCount];
                tabTexts = new Text[TabCount];
                for (int i = 0; i < TabCount; i++)
                    tabButtons[i] = CreateButton(window, $"Tab_{(Tab)i}", Vector2.zero, new Vector2(158f, 60f), Crema, Tinta, 22, out tabTexts[i]);
            }
            for (int i = 0; i < TabCount; i++) Place(tabButtons[i], 305f, (i - 2.5f) * 166f);

            if (scroll == null) scroll = CreateScroll(window);
            var area = (RectTransform)scroll.transform;
            area.anchoredPosition = new Vector2(0f, -40f);
            area.sizeDelta = new Vector2(940f, 590f);

            if (pages == null || pages.Length != TabCount || pages.Any(p => p == null))
            {
                // Las filas viejas se recolocan abajo en las páginas nuevas; las páginas viejas sobran.
                var oldPages = pages;
                pages = new RectTransform[TabCount];
                for (int i = 0; i < TabCount; i++) pages[i] = CreatePage(scroll.viewport, ((Tab)i).ToString());
                pendingOldPages = oldPages;
            }

            EnsureGraphics(window);
            EnsureSound(window);

            if (soundEmptyText == null)
            {
                soundEmptyText = CreateText(window, "SoundEmpty", 26, Madera, Vector2.zero, new Vector2(820f, 60f));
                soundEmptyText.fontStyle = FontStyle.Italic;
            }

            // El orden de las llamadas es el orden en pantalla.
            Row(Tab.General, "LanguageLabel", 50f, (languageLabelText, 0f));
            Row(Tab.General, "Languages", 90f, (languageRow, 0f));
            Row(Tab.General, "Tutorial", 64f, (tutorialLabelText, LabelX), (tutorialToggleButton, ToggleX));

            Row(Tab.Graphics, "WindowMode", 64f, (windowModeRow.label, LabelX), (windowModeRow.prev, PrevX), (windowModeRow.value, SelectorValueX), (windowModeRow.next, NextX));
            Row(Tab.Graphics, "Resolution", 64f, (resolutionRow.label, LabelX), (resolutionRow.prev, PrevX), (resolutionRow.value, SelectorValueX), (resolutionRow.next, NextX));
            Row(Tab.Graphics, "VSync", 64f, (vsyncRow.label, LabelX), (vsyncRow.button, ToggleX));
            Row(Tab.Graphics, "FpsCap", 64f, (fpsRow.label, LabelX), (fpsRow.prev, PrevX), (fpsRow.value, SelectorValueX), (fpsRow.next, NextX));
            Row(Tab.Graphics, "Quality", 64f, (qualityRow.label, LabelX), (qualityRow.prev, PrevX), (qualityRow.value, SelectorValueX), (qualityRow.next, NextX));
            Row(Tab.Graphics, "QualityNote", 50f, (qualityNoteText, 0f));
            Row(Tab.Graphics, "Fog", 64f, (fogRow.label, LabelX), (fogRow.button, ToggleX));
            Row(Tab.Graphics, "FogDensity", 64f, (fogDensityRow.label, LabelX), (fogDensityRow.slider, SliderX), (fogDensityRow.value, ValueX));

            Row(Tab.Gameplay, "MapLabel", 50f, (mapLabelText, 0f));
            Row(Tab.Gameplay, "MapButtons", 104f, (roomsButton, -200f), (corridorsButton, 200f));
            Row(Tab.Gameplay, "Description", 120f, (descriptionText, 0f));
            Row(Tab.Gameplay, "Note", 50f, (noteText, 0f));
            Row(Tab.Gameplay, "Compass", 64f, (compassLabelText, LabelX), (compassToggleButton, ToggleX));
            Row(Tab.Gameplay, "Seed", 64f, (seedLabelText, LabelX), (seedToggleButton, ToggleX));
            Row(Tab.Gameplay, "DebugAutoWin", 64f, (debugAutoWinRow.label, LabelX), (debugAutoWinRow.button, ToggleX));
            // Solo en el editor y en builds de desarrollo: en una build normal la fila no se ve.
            GetRow(Tab.Gameplay, "DebugAutoWin", 64f).gameObject.SetActive(GameplaySettings.DebugToolsAvailable);

            Row(Tab.Sound, "MasterVolume", 64f, (masterVolumeRow.label, LabelX), (masterVolumeRow.slider, SliderX), (masterVolumeRow.value, ValueX));
            Row(Tab.Sound, "MusicVolume", 64f, (musicVolumeRow.label, LabelX), (musicVolumeRow.slider, SliderX), (musicVolumeRow.value, ValueX));
            Row(Tab.Sound, "SfxVolume", 64f, (sfxVolumeRow.label, LabelX), (sfxVolumeRow.slider, SliderX), (sfxVolumeRow.value, ValueX));
            soundEmptyText.gameObject.SetActive(false); // de cuando la pestaña estaba vacía (prefab antiguo)

            Row(Tab.Controls, "Zoom", 64f, (zoomLabelText, LabelX), (zoomToggleButton, ToggleX));
            LayoutControls();

            Row(Tab.Accessibility, "HudScale", 64f, (hudScaleLabelText, LabelX), (hudScaleSlider, SliderX), (hudScaleValueText, ValueX));
            Row(Tab.Accessibility, "ReduceMotion", 64f, (reduceMotionRow.label, LabelX), (reduceMotionRow.button, ToggleX));
            Row(Tab.Accessibility, "Highlight", 64f, (highlightRow.label, LabelX), (highlightRow.button, ToggleX));
            Row(Tab.Accessibility, "MinimapLabel", 50f, (minimapLabelText, 0f));
            Row(Tab.Accessibility, "Opacity", 64f, (opacityLabelText, LabelX), (opacitySlider, SliderX), (opacityValueText, ValueX));
            Row(Tab.Accessibility, "Scale", 64f, (scaleLabelText, LabelX), (scaleSlider, SliderX), (scaleValueText, ValueX));
            Row(Tab.Accessibility, "ItemsLabel", 50f, (itemsLabelText, 0f));
            Row(Tab.Accessibility, "PassiveItems", 64f, (passiveItemsRow.label, LabelX), (passiveItemsRow.button, ToggleX));
            Row(Tab.Accessibility, "PassiveOpacity", 64f, (passiveOpacityRow.label, LabelX), (passiveOpacityRow.slider, SliderX), (passiveOpacityRow.value, ValueX));

            Place(closeButton, -395f);

            if (pendingOldPages != null)
            {
                foreach (var old in pendingOldPages) if (old != null) Discard(old.gameObject);
                pendingOldPages = null;
            }
            ShowTab(currentTab);
        }

        private RectTransform[] pendingOldPages;

        private const float PrevX = -120f, SelectorValueX = 70f, NextX = 260f;

        /// <summary>Crea las filas de Gráficos, Reducir animaciones y Resaltar objetos que falten (también en un prefab antiguo).</summary>
        private void EnsureGraphics(RectTransform window)
        {
            if (windowModeRow.IsMissing) windowModeRow = CreateSelectorRow(window, "WindowMode");
            if (resolutionRow.IsMissing) resolutionRow = CreateSelectorRow(window, "Resolution");
            if (vsyncRow.IsMissing) vsyncRow = NewToggleRow(window, "VSync");
            if (fpsRow.IsMissing) fpsRow = CreateSelectorRow(window, "FpsCap");
            if (qualityRow.IsMissing) qualityRow = CreateSelectorRow(window, "Quality");
            if (qualityNoteText == null)
            {
                qualityNoteText = CreateText(window, "QualityNote", 22, Madera, Vector2.zero, new Vector2(820f, 40f));
                qualityNoteText.fontStyle = FontStyle.Italic;
            }
            if (fogRow.IsMissing) fogRow = NewToggleRow(window, "Fog");
            if (fogDensityRow.IsMissing)
            {
                var slider = CreateSliderRow(window, "FogDensity", 0f, out var label, out var value);
                fogDensityRow = new SliderRow { label = label, slider = slider, value = value };
            }
            if (reduceMotionRow.IsMissing) reduceMotionRow = NewToggleRow(window, "ReduceMotion");
            if (highlightRow.IsMissing) highlightRow = NewToggleRow(window, "Highlight");
            if (debugAutoWinRow.IsMissing) debugAutoWinRow = NewToggleRow(window, "DebugAutoWin");

            // Objetos del HUD (pasivos bajo el activo).
            if (itemsLabelText == null)
                itemsLabelText = CreateText(window, "ItemsLabel", 30, Madera, Vector2.zero, new Vector2(820f, 50f));
            if (passiveItemsRow.IsMissing) passiveItemsRow = NewToggleRow(window, "PassiveItems");
            if (passiveOpacityRow.IsMissing)
            {
                var slider = CreateSliderRow(window, "PassiveOpacity", 0f, out var label, out var value);
                passiveOpacityRow = new SliderRow { label = label, slider = slider, value = value };
            }
        }

        /// <summary>Crea las filas de volumen que falten (también en un prefab antiguo).</summary>
        private void EnsureSound(RectTransform window)
        {
            if (masterVolumeRow.IsMissing) masterVolumeRow = NewSliderRow(window, "MasterVolume");
            if (musicVolumeRow.IsMissing) musicVolumeRow = NewSliderRow(window, "MusicVolume");
            if (sfxVolumeRow.IsMissing) sfxVolumeRow = NewSliderRow(window, "SfxVolume");
        }

        private static SliderRow NewSliderRow(RectTransform window, string name)
        {
            var slider = CreateSliderRow(window, name, 0f, out var label, out var value);
            return new SliderRow { label = label, slider = slider, value = value };
        }

        // Deslizador de volumen de 0 a 100 %.
        private static void SetUpVolume(SliderRow row, Action<float> apply)
        {
            row.slider.minValue = 0f;
            row.slider.maxValue = 1f;
            row.slider.onValueChanged.AddListener(v => apply(v));
        }

        private void RefreshVolume(SliderRow row, float volume)
        {
            if (row.IsMissing) return;
            row.slider.SetValueWithoutNotify(volume);
            Set(row.value, $"{Mathf.RoundToInt(volume * 100f)} %");
        }

        private static ToggleRow NewToggleRow(RectTransform window, string name)
        {
            var button = CreateToggleRow(window, name, 0f, out var label, out var value);
            return new ToggleRow { label = label, button = button, value = value };
        }

        /// <summary>Fila «etiqueta · ‹ valor ›» para elegir entre varios valores.</summary>
        private static SelectorRow CreateSelectorRow(RectTransform window, string name)
        {
            var row = new SelectorRow();
            row.label = CreateText(window, $"{name}Label", 26, Tinta, Vector2.zero, new Vector2(220f, 40f));
            row.label.alignment = TextAnchor.MiddleRight;
            row.label.horizontalOverflow = HorizontalWrapMode.Overflow;
            row.prev = CreateButton(window, $"{name}Prev", Vector2.zero, new Vector2(56f, 50f), Crema, Tinta, 26, out var prevText);
            prevText.text = "‹";
            row.value = CreateText(window, $"{name}Value", 26, Tinta, Vector2.zero, new Vector2(300f, 40f));
            row.next = CreateButton(window, $"{name}Next", Vector2.zero, new Vector2(56f, 50f), Crema, Tinta, 26, out var nextText);
            nextText.text = "›";
            return row;
        }

        // En juego, Destroy; en el editor (al crear el prefab), DestroyImmediate.
        private static void Discard(GameObject go)
        {
            if (Application.isPlaying) Destroy(go);
            else DestroyImmediate(go);
        }

        // ------------------------------------------------------------------ Gráficos

        private void RefreshGraphics()
        {
            if (windowModeRow.IsMissing || resolutionRow.IsMissing || vsyncRow.IsMissing || fpsRow.IsMissing ||
                qualityRow.IsMissing || fogRow.IsMissing || fogDensityRow.IsMissing) return;

            Set(windowModeRow.value, Localized($"options.gfx.window.{(int)DisplayOptions.WindowMode}"));
            var size = DisplayOptions.Resolution;
            Set(resolutionRow.value, $"{size.x} × {size.y}");

            bool vsync = DisplayOptions.VSync;
            Paint(vsyncRow.button, vsyncRow.value, selected: vsync);
            Set(vsyncRow.value, vsync ? yesValue : noValue);

            // Con VSync manda el monitor: el límite no cuenta y no se puede cambiar.
            int cap = DisplayOptions.FpsCap;
            Set(fpsRow.value, vsync ? Localized("options.gfx.fps.vsync") : cap <= 0 ? Localized("options.gfx.fps.none") : cap.ToString());
            fpsRow.prev.interactable = fpsRow.next.interactable = !vsync;

            int level = DisplayOptions.QualityLevel;
            var names = QualitySettings.names;
            string quality = names.Length == StandardQualityLevels ? Localized($"options.gfx.quality.{level}") : "";
            Set(qualityRow.value, string.IsNullOrEmpty(quality) && level < names.Length ? names[level] : quality);

            bool fog = DisplayOptions.FogEnabled;
            Paint(fogRow.button, fogRow.value, selected: fog);
            Set(fogRow.value, fog ? yesValue : noValue);
            fogDensityRow.slider.interactable = fog;
            fogDensityRow.slider.SetValueWithoutNotify(DisplayOptions.FogDensity);
            Set(fogDensityRow.value, $"{DisplayOptions.FogDensity:0.00}×");
        }

        private void ChangeWindowMode(int step)
        {
            var state = DisplayOptions.CurrentScreen;
            state.mode = (WindowMode)(((int)state.mode + step + 3) % 3);
            ChangeScreen(state);
        }

        private void ChangeResolution(int step)
        {
            var list = DisplayOptions.AvailableResolutions();
            var state = DisplayOptions.CurrentScreen;
            int index = list.IndexOf(state.size);
            int next = Mathf.Clamp(index + step, 0, list.Count - 1);
            if (next == index) return;
            state.size = list[next];
            ChangeScreen(state);
        }

        /// <summary>
        /// Aplica un cambio de pantalla y pregunta si se mantiene. Si no se confirma en 10 s (o se pulsa «Revertir»
        /// o Esc), vuelve a la pantalla de antes: así una resolución que el monitor no admite no deja el juego a ciegas.
        /// </summary>
        private void ChangeScreen(DisplayOptions.ScreenState next)
        {
            if (keepScreenPending) return;
            var before = DisplayOptions.CurrentScreen;
            DisplayOptions.SetScreen(next);

            bool kept = false;
            keepScreenPending = true;
            ConfirmDialog.Ask(Localized("options.gfx.keep"), Localized("options.gfx.keep.yes"), Localized("options.gfx.keep.no"),
                onYes: () => kept = true,
                onClosed: () =>
                {
                    keepScreenPending = false;
                    if (keepScreenRoutine != null) StopCoroutine(keepScreenRoutine);
                    keepScreenRoutine = null;
                    if (!kept) DisplayOptions.SetScreen(before);
                });
            keepScreenRoutine = StartCoroutine(RevertScreenAfter(KeepScreenSeconds));
        }

        private System.Collections.IEnumerator RevertScreenAfter(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds); // también con el juego en pausa
            keepScreenRoutine = null;
            if (keepScreenPending) ConfirmDialog.CloseCurrent(); // como «Revertir»
        }

        private void ChangeFpsCap(int step)
        {
            var caps = DisplayOptions.FpsCaps;
            int index = Mathf.Max(0, Array.IndexOf(caps, DisplayOptions.FpsCap));
            DisplayOptions.FpsCap = caps[(index + step + caps.Length) % caps.Length];
        }

        private void ChangeQuality(int step)
        {
            int count = QualitySettings.names.Length;
            if (count == 0) return;
            DisplayOptions.QualityLevel = Mathf.Clamp(DisplayOptions.QualityLevel + step, 0, count - 1);
        }

        /// <summary>Texto de la tabla UI pedido por clave (vacío hasta que carga).</summary>
        private string Localized(string key) => texts.TryGetValue(key, out var value) ? value : "";

        /// <summary>Suscribe un texto de la tabla UI por clave; lo guarda para Localized() y, si se da, lo aplica.</summary>
        private void BindKey(string key, Action<string> apply)
        {
            var text = new LocalizedString("UI", key);
            Bind(text, value =>
            {
                texts[key] = value;
                apply?.Invoke(value);
                Refresh();
            });
        }

        /// <summary>Muestra una pestaña: su página pasa a ser el contenido del scroll, desde arriba.</summary>
        private void ShowTab(int index)
        {
            if (pages == null || pages.Length != TabCount) return;
            currentTab = Mathf.Clamp(index, 0, TabCount - 1);
            for (int i = 0; i < TabCount; i++)
                if (pages[i] != null) pages[i].gameObject.SetActive(i == currentTab);

            var page = pages[currentTab];
            scroll.content = page;
            LayoutRebuilder.ForceRebuildLayoutImmediate(page);
            scroll.verticalNormalizedPosition = 1f;
            if (Application.isPlaying) Refresh(); // en el editor (crear el prefab) solo se coloca
        }

        /// <summary>Fila de una pestaña (la crea si falta) con sus elementos centrados en vertical, cada uno en su X.</summary>
        private void Row(Tab tab, string name, float height, params (Component item, float x)[] items)
        {
            var row = GetRow(tab, name, height);
            foreach (var (item, x) in items)
            {
                if (item == null) continue;
                var rect = (RectTransform)item.transform;
                rect.SetParent(row, false);
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = new Vector2(x, 0f);
            }
        }

        /// <summary>La fila <paramref name="name"/> de una pestaña (la crea si falta), al final de la página y con su alto.</summary>
        private RectTransform GetRow(Tab tab, string name, float height)
        {
            var page = pages[(int)tab];
            var row = page.Find(name) as RectTransform;
            if (row == null)
            {
                var go = new GameObject(name, typeof(RectTransform));
                go.transform.SetParent(page, false);
                row = (RectTransform)go.transform;
            }
            row.SetAsLastSibling();
            var element = GetOrAdd<LayoutElement>(row.gameObject);
            element.minHeight = element.preferredHeight = height;
            return row;
        }

        // ------------------------------------------------------------------ Controles

        private const float ControlLabelX = -245f, ControlLabelWidth = 420f;
        private const float ControlKeyX = 100f, ControlKeyWidth = 250f;
        private const float ControlPadX = 345f, ControlPadWidth = 220f;

        /// <summary>
        /// Pestaña Controles: la lista de GameControls por secciones, con lo que hace cada control y su tecla en el
        /// teclado y el ratón y en el mando. Solo se lee (aún no se reasignan). Las filas se buscan por nombre, así
        /// que vale igual para un prefab que ya las traiga. Las de pruebas solo se ven en el editor y en development build.
        /// </summary>
        private void LayoutControls()
        {
            controlHeaders.Clear();
            controlRows.Clear();

            var note = RowText(GetRow(Tab.Controls, "ControlsNote", 44f), "Text", 22, Madera, 0f, 820f, TextAnchor.MiddleCenter);
            note.fontStyle = FontStyle.Italic;
            controlHeaders.Add(("controls.note", note));

            var columns = GetRow(Tab.Controls, "ControlsColumns", 36f);
            controlHeaders.Add(("controls.header.action", RowText(columns, "Action", 20, TintaSuave, ControlLabelX, ControlLabelWidth, TextAnchor.MiddleLeft)));
            controlHeaders.Add(("controls.header.keyboard", RowText(columns, "Keyboard", 20, TintaSuave, ControlKeyX, ControlKeyWidth, TextAnchor.MiddleCenter)));
            controlHeaders.Add(("controls.header.gamepad", RowText(columns, "Gamepad", 20, TintaSuave, ControlPadX, ControlPadWidth, TextAnchor.MiddleCenter)));

            GameControls.Section? section = null;
            foreach (var control in GameControls.All)
            {
                bool visible = control.Section != GameControls.Section.Debug || Debug.isDebugBuild;
                if (control.Section != section)
                {
                    section = control.Section;
                    var header = GetRow(Tab.Controls, $"Controls_{section}", 52f);
                    header.gameObject.SetActive(visible);
                    controlHeaders.Add((GameControls.SectionKey(control.Section),
                                        RowText(header, "Text", 28, Madera, 0f, 820f, TextAnchor.LowerCenter)));
                }

                var row = GetRow(Tab.Controls, $"Control_{control.Id}", 42f);
                row.gameObject.SetActive(visible);
                var label = RowText(row, "Action", 22, Tinta, ControlLabelX, ControlLabelWidth, TextAnchor.MiddleLeft);
                var keyboard = RowText(row, "Keyboard", 22, Tinta, ControlKeyX, ControlKeyWidth, TextAnchor.MiddleCenter);
                var gamepad = RowText(row, "Gamepad", 22, Tinta, ControlPadX, ControlPadWidth, TextAnchor.MiddleCenter);
                keyboard.fontStyle = gamepad.fontStyle = FontStyle.Bold;
                controlRows.Add((control, label, keyboard, gamepad));
            }
        }

        private void RefreshControls()
        {
            foreach (var (key, text) in controlHeaders) Set(text, Localized(key));
            foreach (var (control, label, keyboard, gamepad) in controlRows)
            {
                Set(label, Localized(control.LabelKey));
                Set(keyboard, GameControls.Describe(control, gamepad: false, Localized));
                Set(gamepad, GameControls.Describe(control, gamepad: true, Localized));
            }
        }

        /// <summary>Texto de una fila de Controles (lo crea si falta), en su X, con su ancho y su alineación.</summary>
        private static Text RowText(RectTransform row, string name, int size, Color color, float x, float width, TextAnchor alignment)
        {
            var existing = row.Find(name);
            var text = existing != null && existing.TryGetComponent<Text>(out var found)
                ? found
                : CreateText(row, name, size, color, Vector2.zero, new Vector2(width, 40f));
            var rect = (RectTransform)text.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x, 0f);
            rect.sizeDelta = new Vector2(width, 40f);
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.resizeTextForBestFit = true; // un texto largo (en otro idioma) se encoge en lugar de salirse
            text.resizeTextMinSize = 14;
            text.resizeTextMaxSize = size;
            return text;
        }

        /// <summary>Zona con scroll vertical: viewport con máscara y barra a la derecha (solo aparece si hace falta).</summary>
        private static ScrollRect CreateScroll(RectTransform window)
        {
            var go = new GameObject("Scroll", typeof(RectTransform));
            go.transform.SetParent(window, false);
            var scroll = go.AddComponent<ScrollRect>();

            // Transparente, pero recoge la rueda y el arrastre.
            var viewport = CreateImage(go.transform, "Viewport", new Color(1f, 1f, 1f, 0f));
            Stretch(viewport.rectTransform);
            viewport.rectTransform.offsetMax = new Vector2(-24f, 0f); // hueco para la barra
            viewport.gameObject.AddComponent<RectMask2D>();

            var bar = CreateImage(go.transform, "Scrollbar", Crema);
            var barRect = bar.rectTransform;
            barRect.anchorMin = new Vector2(1f, 0f);
            barRect.anchorMax = Vector2.one;
            barRect.pivot = new Vector2(1f, 0.5f);
            barRect.sizeDelta = new Vector2(14f, 0f);
            barRect.anchoredPosition = Vector2.zero;
            AddOutline(bar.gameObject, 2f);
            var slidingArea = new GameObject("Sliding Area", typeof(RectTransform));
            slidingArea.transform.SetParent(bar.transform, false);
            Stretch((RectTransform)slidingArea.transform);
            var handle = CreateImage(slidingArea.transform, "Handle", Oro);
            Stretch(handle.rectTransform);
            var scrollbar = bar.gameObject.AddComponent<Scrollbar>();
            scrollbar.handleRect = handle.rectTransform;
            scrollbar.targetGraphic = handle;
            scrollbar.direction = Scrollbar.Direction.BottomToTop;

            scroll.viewport = viewport.rectTransform;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            return scroll;
        }

        /// <summary>Página de una pestaña: filas en columna, pegadas arriba, que crece con su contenido.</summary>
        private static RectTransform CreatePage(RectTransform viewport, string name)
        {
            var go = new GameObject($"Page_{name}", typeof(RectTransform));
            go.transform.SetParent(viewport, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;

            var layout = go.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 10, 10);
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            go.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return rect;
        }

        /// <summary>Fila «etiqueta · botón Sí/No». Devuelve el botón.</summary>
        private static Button CreateToggleRow(RectTransform window, string name, float y, out Text label, out Text value)
        {
            label = CreateText(window, $"{name}Label", 26, Tinta, new Vector2(-280f, y), new Vector2(220f, 40f));
            label.alignment = TextAnchor.MiddleRight;
            label.horizontalOverflow = HorizontalWrapMode.Overflow; // textos largos crecen hacia la izquierda
            return CreateButton(window, $"{name}Toggle", new Vector2(-90f, y), new Vector2(120f, 50f), Crema, Tinta, 26, out value);
        }

        /// <summary>Fila «etiqueta · deslizador · valor». Devuelve el deslizador.</summary>
        private static Slider CreateSliderRow(RectTransform window, string name, float y, out Text label, out Text value)
        {
            label = CreateText(window, $"{name}Label", 26, Tinta, new Vector2(-280f, y), new Vector2(220f, 40f));
            label.alignment = TextAnchor.MiddleRight;
            label.horizontalOverflow = HorizontalWrapMode.Overflow; // textos largos crecen hacia la izquierda
            value = CreateText(window, $"{name}Value", 26, TintaSuave, new Vector2(330f, y), new Vector2(120f, 40f));
            value.alignment = TextAnchor.MiddleLeft;

            var root = new GameObject($"{name}Slider", typeof(RectTransform));
            root.transform.SetParent(window, false);
            var rect = (RectTransform)root.transform;
            rect.anchoredPosition = new Vector2(40f, y);
            rect.sizeDelta = new Vector2(380f, 24f);

            var track = CreateImage(root.transform, "Background", Crema);
            Stretch((RectTransform)track.transform);
            AddOutline(track.gameObject, 2f);

            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(root.transform, false);
            Stretch((RectTransform)fillArea.transform);
            var fill = CreateImage(fillArea.transform, "Fill", Oro);
            Stretch((RectTransform)fill.transform);

            var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(root.transform, false);
            Stretch((RectTransform)handleArea.transform);
            var handle = CreateImage(handleArea.transform, "Handle", Tinta);
            ((RectTransform)handle.transform).sizeDelta = new Vector2(18f, 0f);

            var slider = root.AddComponent<Slider>();
            slider.fillRect = (RectTransform)fill.transform;
            slider.handleRect = (RectTransform)handle.transform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            return slider;
        }

        private static void PlaceRow(Text label, Component control, Text value, float y)
        {
            if (label != null) ((RectTransform)label.transform).anchoredPosition = new Vector2(-280f, y);
            if (control != null)
            {
                var rect = (RectTransform)control.transform;
                rect.anchoredPosition = new Vector2(control is Slider ? 40f : -90f, y);
            }
            if (value != null) ((RectTransform)value.transform).anchoredPosition = new Vector2(330f, y);
        }

        private static void Place(Component c, float y, float x = 0f)
        {
            if (c != null) ((RectTransform)c.transform).anchoredPosition = new Vector2(x, y);
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component =>
            go.TryGetComponent<T>(out var c) ? c : go.AddComponent<T>();

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void AddOutline(GameObject go, float size)
        {
            var outline = go.AddComponent<Outline>();
            outline.effectColor = Tinta;
            outline.effectDistance = new Vector2(size, -size);
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static Text CreateText(Transform parent, string name, int size, Color color, Vector2 position, Vector2 box)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchoredPosition = position;
            rect.sizeDelta = box;

            var text = go.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            return text;
        }

        private static Button CreateButton(Transform parent, string name, Vector2 position, Vector2 size,
                                           Color background, Color foreground, int fontSize, out Text label)
        {
            var image = CreateImage(parent, name, background);
            var rect = (RectTransform)image.transform;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            AddOutline(image.gameObject, 3f);

            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(0.92f, 0.92f, 0.92f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.selectedColor = Color.white;
            button.colors = colors;

            label = CreateText(image.transform, "Label", fontSize, foreground, Vector2.zero, size);
            return button;
        }
    }
}
