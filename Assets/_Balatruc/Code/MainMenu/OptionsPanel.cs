using System;
using System.Collections.Generic;
using Balatruc.Core.Map;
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
    /// Panel de opciones del menú principal (prefab UI_OptionsPanel):
    ///   · Jugabilidad del mapa: sala a sala o salas y pasillos. Se aplica a la siguiente run.
    ///   · Idioma: un botón por idioma disponible en Localization, con su nombre en ese idioma. Se aplica al momento.
    /// Todo se guarda en GameplaySettings. Si al prefab le faltan referencias, crea su UI por código
    /// (como el resto de paneles hasta que haya diseño); un prefab antiguo sin idioma se amplía solo.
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

        /// <summary>Se dispara al cerrar el panel.</summary>
        public event Action Closed;

        private readonly List<(LocalizedString text, LocalizedString.ChangeHandler handler)> bindings =
            new List<(LocalizedString, LocalizedString.ChangeHandler)>();
        private string roomsDescriptionValue = "";
        private string corridorsDescriptionValue = "";
        private readonly List<(Locale locale, Button button, Text label)> languageButtons = new List<(Locale, Button, Text)>();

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
            else if (languageRow == null) AddLanguageSection(); // prefab de antes del selector de idioma

            roomsButton.onClick.AddListener(() => GameplaySettings.MapLayout = MapLayoutMode.RoomToRoom);
            corridorsButton.onClick.AddListener(() => GameplaySettings.MapLayout = MapLayoutMode.RoomCorridorRoom);
            closeButton.onClick.AddListener(Close);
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

            GameplaySettings.Changed += Refresh;
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
            BuildLanguageButtons();
            Refresh();
        }

        private void OnDisable()
        {
            foreach (var (text, handler) in bindings) text.StringChanged -= handler;
            bindings.Clear();
            GameplaySettings.Changed -= Refresh;
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) Close();
        }

        public void Open()
        {
            EnsureEventSystem();
            gameObject.SetActive(true);
            Refresh();
        }

        public void Close()
        {
            if (!gameObject.activeSelf) return;
            gameObject.SetActive(false);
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
            canvas.sortingOrder = 100;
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

            AddLanguageSection();
        }

        /// <summary>
        /// Título y fila de botones de idioma, y coloca toda la ventana. También amplía un prefab antiguo
        /// (de antes del selector de idioma), por eso recoloca los elementos que ya existen.
        /// </summary>
        public void AddLanguageSection()
        {
            var window = (RectTransform)titleText.transform.parent;
            window.sizeDelta = new Vector2(900f, 760f);

            if (languageLabelText == null)
                languageLabelText = CreateText(window, "LanguageLabel", 30, Madera, Vector2.zero, new Vector2(820f, 50f));
            if (languageRow == null)
            {
                var row = new GameObject("LanguageRow", typeof(RectTransform));
                row.transform.SetParent(window, false);
                languageRow = (RectTransform)row.transform;
                languageRow.sizeDelta = new Vector2(820f, 70f);
            }

            Place(titleText, 305f);
            Place(mapLabelText, 220f);
            Place(roomsButton, 140f, -200f);
            Place(corridorsButton, 140f, 200f);
            Place(descriptionText, 25f);
            Place(noteText, -55f);
            Place(languageLabelText, -130f);
            Place(languageRow, -195f);
            Place(closeButton, -300f);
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
