using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Balatruc.Presentation.Hud
{
    /// <summary>
    /// Diálogo modal sencillo: mensaje con dos botones (Ask), uno (Show) o varios (Choose). Recibe los textos ya localizados.
    /// Ratón, o teclado: E / Intro = primera opción, Esc = no / cancelar. Se crea por código; más adelante, prefab de UI.
    /// </summary>
    public sealed class ConfirmDialog : MonoBehaviour
    {
        private static ConfirmDialog current;

        private Action onYes;
        private Action onClosed;
        private Action<int> onChosen;
        private int cancelIndex = -1;
        private int openedFrame;

        private static int closedFrame = -1;

        public static bool IsOpen => current != null;

        /// <summary>true durante el fotograma en que se cerró: la tecla que lo cerró no debe volver a abrir nada.</summary>
        public static bool ClosedThisFrame => closedFrame == Time.frameCount;

        public static void Ask(string message, string yes, string no, Action onYes, Action onClosed = null) =>
            Open(message, yes, no, onYes, onClosed);

        public static void Show(string message, string ok, Action onClosed = null) =>
            Open(message, ok, null, null, onClosed);

        /// <summary>
        /// Varias opciones en fila. onChosen recibe el índice pulsado. E / Intro = la primera; Esc = cancelIndex
        /// (o nada, si es -1). Pensado para 2–3 opciones.
        /// </summary>
        public static void Choose(string message, string[] options, Action<int> onChosen, int cancelIndex = -1)
        {
            Open(message, null, null, null, null);
            var dialog = current;
            dialog.onChosen = onChosen;
            dialog.cancelIndex = cancelIndex;

            var panel = dialog.transform.Find("Panel");
            var panelRect = (RectTransform)panel;
            panelRect.sizeDelta = new Vector2(Mathf.Max(820f, options.Length * 280f + 60f), panelRect.sizeDelta.y);
            float start = -(options.Length - 1) * 280f * 0.5f;
            for (int i = 0; i < options.Length; i++)
            {
                int index = i;
                dialog.Button(panel, options[i], start + i * 280f, () => dialog.Choose(index));
            }
        }

        /// <summary>Cierra el diálogo abierto como si se pulsara «no» (p. ej., al agotarse una cuenta atrás).</summary>
        public static void CloseCurrent()
        {
            if (current != null) current.Close(false);
        }

        // Enter Play Mode sin domain reload: los estáticos sobreviven entre Play y Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            current = null;
            closedFrame = -1;
        }

        /// <summary>Alto mínimo del panel; con mensajes largos crece (el texto ocupa el 65 % superior).</summary>
        private const float MinPanelHeight = 320f;

        private static void Open(string message, string yes, string no, Action onYes, Action onClosed)
        {
            if (current != null) current.Close(false);

            var canvasGo = new GameObject("ConfirmDialog", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // Por encima de Opciones si se abre desde ella (Opciones va por encima de todo lo demás).
            canvas.sortingOrder = UiLayers.OptionsOpen ? UiLayers.OptionsDialog : UiLayers.Dialog;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Fondo oscuro que bloquea los clics al juego.
            var shade = Rect("Shade", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            shade.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);

            var panel = Rect("Panel", canvasGo.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 320f));
            panel.gameObject.AddComponent<Image>().color = new Color(0.12f, 0.12f, 0.14f, 0.97f);

            var text = Rect("Message", panel, new Vector2(0f, 0.35f), Vector2.one, new Vector2(40f, 0f), new Vector2(-40f, -30f));
            var tmp = text.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = message;
            tmp.fontSize = 34f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;

            // Textos largos (tutorial): el panel crece en alto en vez de cortar el mensaje (Design System §4.3).
            float textHeight = tmp.GetPreferredValues(message ?? "", 740f, 0f).y;
            panel.sizeDelta = new Vector2(panel.sizeDelta.x, Mathf.Max(MinPanelHeight, textHeight / 0.65f + 50f));

            var dialog = canvasGo.AddComponent<ConfirmDialog>();
            dialog.onYes = onYes;
            dialog.onClosed = onClosed;
            dialog.openedFrame = Time.frameCount;

            bool twoButtons = !string.IsNullOrEmpty(no);
            if (yes != null) dialog.Button(panel, yes, twoButtons ? -150f : 0f, () => dialog.Close(true));
            if (twoButtons) dialog.Button(panel, no, 150f, () => dialog.Close(false));

            current = dialog;
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || Time.frameCount == openedFrame) return; // la misma E que lo abrió no lo confirma

            if (onChosen != null)
            {
                if (keyboard.eKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame) Choose(0);
                else if (keyboard.escapeKey.wasPressedThisFrame && cancelIndex >= 0) Choose(cancelIndex);
                return;
            }

            if (keyboard.eKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame) Close(true);
            else if (keyboard.escapeKey.wasPressedThisFrame) Close(false);
        }

        private void Choose(int index)
        {
            var chosen = onChosen;
            onChosen = null;
            Close(false);
            chosen?.Invoke(index);
        }

        private void Close(bool accepted)
        {
            if (current == this) current = null;
            closedFrame = Time.frameCount;
            Destroy(gameObject);
            if (accepted) onYes?.Invoke();
            onClosed?.Invoke();
        }

        private void Button(Transform parent, string label, float x, Action onClick)
        {
            var rect = Rect(label, parent, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(x, 40f), new Vector2(240f, 70f));
            rect.pivot = new Vector2(0.5f, 0f);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(0.25f, 0.25f, 0.3f, 1f);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => onClick());

            var text = Rect("Text", rect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var tmp = text.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = 30f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.raycastTarget = false;
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            if (anchorMin == anchorMax)
            {
                rect.anchoredPosition = pos;
                rect.sizeDelta = size;
            }
            else
            {
                rect.offsetMin = pos;
                rect.offsetMax = size;
            }
            return rect;
        }
    }
}
