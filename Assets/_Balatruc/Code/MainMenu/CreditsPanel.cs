using System;
using System.Collections.Generic;
using Balatruc.Presentation.Hud;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Localization;
using UnityEngine.UI;

namespace Balatruc.MainMenu
{
    /// <summary>
    /// Créditos del menú principal (se abren desde la persiana de la habitación). Título y una sección por entrada de
    /// <see cref="Sections"/>: cada una es un título («credits.team») y su texto («credits.team.body», una línea por
    /// persona o recurso), todo en la tabla UI. Para cambiar un nombre basta con editar la tabla; para añadir una
    /// sección, sus dos claves y una línea en Sections. Se cierra con «Cerrar» o Esc. Se crea por código, con el
    /// mismo aspecto que la pausa, hasta que haya diseño de UI.
    /// </summary>
    public sealed class CreditsPanel : MonoBehaviour
    {
        /// <summary>Secciones en orden: clave del título; el texto es la misma clave con «.body».</summary>
        public static readonly string[] Sections = { "credits.team", "credits.academic", "credits.thirdparty" };

        private static readonly Color Tinta = new Color32(0x03, 0x20, 0x27, 0xFF);
        private static readonly Color TintaSuave = new Color32(0x2E, 0x3B, 0x3F, 0xFF);
        private static readonly Color Crema = new Color32(0xFB, 0xEB, 0xC9, 0xFF);
        private static readonly Color Marfil = new Color32(0xFF, 0xF8, 0xEC, 0xFF);
        private static readonly Color Madera = new Color32(0x5A, 0x3E, 0x1D, 0xFF);

        private const float WindowWidth = 900f;

        private static CreditsPanel current;

        private readonly List<(LocalizedString text, LocalizedString.ChangeHandler handler)> bindings =
            new List<(LocalizedString, LocalizedString.ChangeHandler)>();
        private Action onClosed;
        private int openedFrame;

        public static bool IsOpen => current != null;

        /// <summary>Abre los créditos (si ya están abiertos, no hace nada). onClosed se llama al cerrarlos.</summary>
        public static void Open(Action onClosed)
        {
            if (current != null) return;
            EnsureEventSystem();

            var root = new GameObject("CreditsPanel", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = UiLayers.Dialog;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var panel = root.AddComponent<CreditsPanel>();
            panel.onClosed = onClosed;
            panel.openedFrame = Time.frameCount;
            panel.Build(root.transform);
            current = panel;
        }

        // Enter Play Mode sin domain reload: los estáticos sobreviven entre Play y Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => current = null;

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || Time.frameCount == openedFrame) return;
            if (keyboard.escapeKey.wasPressedThisFrame) Close();
        }

        private void OnDestroy()
        {
            foreach (var (text, handler) in bindings) text.StringChanged -= handler;
            bindings.Clear();
            if (current == this) current = null;
        }

        public void Close()
        {
            if (current == this) current = null;
            var closed = onClosed;
            onClosed = null;
            Destroy(gameObject);
            closed?.Invoke();
        }

        // ------------------------------------------------------------------ UI

        private void Build(Transform root)
        {
            var dimmer = CreateImage(root, "Dimmer", new Color(Tinta.r, Tinta.g, Tinta.b, 0.75f));
            var dimRect = (RectTransform)dimmer.transform;
            dimRect.anchorMin = Vector2.zero;
            dimRect.anchorMax = Vector2.one;
            dimRect.offsetMin = dimRect.offsetMax = Vector2.zero;

            // La ventana crece con el texto: columna con los títulos y los textos, centrada en pantalla.
            var window = CreateImage(dimmer.transform, "Window", Marfil);
            var windowRect = (RectTransform)window.transform;
            windowRect.sizeDelta = new Vector2(WindowWidth, 0f);
            AddOutline(window.gameObject, 4f);
            var column = window.gameObject.AddComponent<VerticalLayoutGroup>();
            column.padding = new RectOffset(60, 60, 40, 40);
            column.spacing = 8f;
            column.childAlignment = TextAnchor.UpperCenter;
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
            window.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            AddText(window.transform, "Title", "credits.title", 56, Tinta, FontStyle.Normal, 80f);
            foreach (string section in Sections)
            {
                AddSpace(window.transform, 12f);
                AddText(window.transform, section, section, 32, Madera, FontStyle.Bold, 0f);
                AddText(window.transform, section + ".body", section + ".body", 26, TintaSuave, FontStyle.Normal, 0f);
            }
            AddSpace(window.transform, 24f);
            AddCloseButton(window.transform);
        }

        private void AddText(Transform parent, string name, string key, int size, Color color, FontStyle style, float minHeight)
        {
            var text = CreateText(parent, name, size, color);
            text.fontStyle = style;
            text.lineSpacing = 1.15f;
            if (minHeight > 0f) text.gameObject.AddComponent<LayoutElement>().minHeight = minHeight;
            Bind(new LocalizedString("UI", key), value => text.text = value);
        }

        private static void AddSpace(Transform parent, float height)
        {
            var go = new GameObject("Space", typeof(RectTransform), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<LayoutElement>().minHeight = height;
        }

        private void AddCloseButton(Transform parent)
        {
            // Fila del ancho de la ventana con el botón centrado (la columna estira a sus hijos).
            var row = new GameObject("CloseRow", typeof(RectTransform), typeof(LayoutElement));
            row.transform.SetParent(parent, false);
            row.GetComponent<LayoutElement>().minHeight = 80f;

            var image = CreateImage(row.transform, "Close", Tinta);
            ((RectTransform)image.transform).sizeDelta = new Vector2(320f, 70f);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            colors.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
            button.colors = colors;
            button.onClick.AddListener(Close);

            var label = CreateText(image.transform, "Label", 32, Crema);
            var labelRect = (RectTransform)label.transform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
            Bind(new LocalizedString("UI", "ui.close"), value => label.text = value);
        }

        // StringChanged se dispara al suscribirse (si la tabla ya está cargada), al terminar de cargar y al cambiar de idioma.
        private void Bind(LocalizedString text, Action<string> apply)
        {
            LocalizedString.ChangeHandler handler = value => apply(value);
            bindings.Add((text, handler));
            text.StringChanged += handler;
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static Text CreateText(Transform parent, string name, int size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static void AddOutline(GameObject go, float size)
        {
            var outline = go.AddComponent<Outline>();
            outline.effectColor = Tinta;
            outline.effectDistance = new Vector2(size, -size);
        }

        // MainMenu sin Boot (abierta sola en el editor) no tiene EventSystem: sin él, el botón no responde.
        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            new GameObject("EventSystem (temporal)", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }
    }
}
