using System;
using Balatruc.Presentation.Audio;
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

        public static void Ask(string message, string yes, string no, Action onYes, Action onClosed = null, bool dimBackground = true, float panelYOffset = 0f, int? sortingOrder = null) =>
            Open(message, yes, no, onYes, onClosed, dimBackground, panelYOffset, sortingOrder);

        public static void Show(string message, string ok, Action onClosed = null, bool dimBackground = true, float panelYOffset = 0f) =>
            Open(message, ok, null, null, onClosed, dimBackground, panelYOffset);

        /// <summary>
        /// Varias opciones en fila (o en dos filas si hay más de 4 opciones). onChosen recibe el índice pulsado.
        /// E / Intro = la primera; Esc = cancelIndex (o nada, si es -1).
        /// </summary>
        public static void Choose(string message, string[] options, Action<int> onChosen, int cancelIndex = -1, bool dimBackground = true, float panelYOffset = 0f)
        {
            Open(message, null, null, null, null, dimBackground, panelYOffset);
            var dialog = current;
            dialog.onChosen = onChosen;
            dialog.cancelIndex = cancelIndex;

            var panel = dialog.transform.Find("Panel");
            var panelRect = (RectTransform)panel;

            int rows = options.Length > 4 ? 2 : 1;
            int colsPerRow = rows == 1 ? options.Length : Mathf.CeilToInt(options.Length / 2f);
            float buttonWidth = colsPerRow <= 2 ? 320f : (colsPerRow == 3 ? 280f : 240f);
            float buttonHeight = rows == 1 ? 84f : 72f;
            float spacingX = 24f;
            float spacingY = 16f;
            float stepX = buttonWidth + spacingX;
            float panelWidth = Mathf.Max(820f, colsPerRow * stepX + 60f);

            float buttonsBlockHeight = rows * buttonHeight + (rows - 1) * spacingY + 60f;
            float panelHeight = Mathf.Max(MinPanelHeight, buttonsBlockHeight + 200f);
            var messageTmp = panel.Find("Message")?.GetComponent<TextMeshProUGUI>();
            if (messageTmp != null)
            {
                float msgAnchorBottom = Mathf.Clamp(buttonsBlockHeight / panelHeight, 0.38f, 0.56f);
                var msgRect = messageTmp.rectTransform;
                msgRect.anchorMin = new Vector2(0f, msgAnchorBottom);
                float textHeight = messageTmp.GetPreferredValues(message ?? "", panelWidth - 80f, 0f).y;
                float neededHeight = buttonsBlockHeight + textHeight + 70f;
                if (neededHeight > panelHeight)
                {
                    panelHeight = neededHeight;
                    msgRect.anchorMin = new Vector2(0f, Mathf.Clamp(buttonsBlockHeight / panelHeight, 0.34f, 0.58f));
                }
            }

            panelRect.sizeDelta = new Vector2(panelWidth, panelHeight);
            for (int row = 0; row < rows; row++)
            {
                int rowStartIdx = row * colsPerRow;
                int rowCount = Mathf.Min(colsPerRow, options.Length - rowStartIdx);
                if (rowCount <= 0) break;

                float startX = -(rowCount - 1) * stepX * 0.5f;
                float bottomY = 28f + (rows - 1 - row) * (buttonHeight + spacingY);
                for (int col = 0; col < rowCount; col++)
                {
                    int index = rowStartIdx + col;
                    dialog.Button(panel, options[index], startX + col * stepX, () => dialog.Choose(index), buttonWidth, buttonHeight, bottomY);
                }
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

        private static void Open(string message, string yes, string no, Action onYes, Action onClosed, bool dimBackground = true, float panelYOffset = 0f, int? sortingOrder = null)
        {
            if (current != null) current.Close(false);

            var canvasGo = new GameObject("ConfirmDialog", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // Por encima de Opciones si se abre desde ella (Opciones va por encima de todo lo demás).
            canvas.sortingOrder = sortingOrder ?? (UiLayers.OptionsOpen ? UiLayers.OptionsDialog : UiLayers.Dialog);
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            if (dimBackground)
            {
                // Fondo oscuro que bloquea los clics al juego.
                var shade = Rect("Shade", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                shade.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
            }

            var panel = Rect("Panel", canvasGo.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, panelYOffset), new Vector2(820f, 320f));
            var panelImage = panel.gameObject.AddComponent<Image>();
            panelImage.color = new Color(0.12f, 0.12f, 0.14f, 0.97f);
            if (!dimBackground)
            {
                var border = panel.gameObject.AddComponent<Outline>();
                border.effectColor = new Color(0.95f, 0.72f, 0.25f, 0.92f);
                border.effectDistance = new Vector2(3f, -3f);
            }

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
                if (keyboard.eKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame) { SfxPlayer.PlayButtonClick(); Choose(0); }
                else if (keyboard.escapeKey.wasPressedThisFrame && cancelIndex >= 0) { SfxPlayer.PlayButtonClick(); Choose(cancelIndex); }
                return;
            }

            if (keyboard.eKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame) { SfxPlayer.PlayButtonClick(); Close(true); }
            else if (keyboard.escapeKey.wasPressedThisFrame) { SfxPlayer.PlayButtonClick(); Close(false); }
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

        private void Button(Transform parent, string label, float x, Action onClick, float width = 240f, float height = 70f, float bottomY = 40f)
        {
            var rect = Rect(label, parent, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(x, bottomY), new Vector2(width, height));
            rect.pivot = new Vector2(0.5f, 0f);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(0.25f, 0.25f, 0.3f, 1f);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => { SfxPlayer.PlayButtonClick(); onClick(); });

            var text = Rect("Text", rect, Vector2.zero, Vector2.one, new Vector2(12f, 6f), new Vector2(-12f, -6f));
            var tmp = text.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = 28f;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 17f;
            tmp.fontSizeMax = 28f;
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
