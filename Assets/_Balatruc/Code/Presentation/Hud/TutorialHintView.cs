using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Balatruc.Presentation.Hud
{
    /// <summary>
    /// Aviso del tutorial: una banda corta encima del aviso de interacción (GDD 8.4: explicación corta junto a lo que
    /// hay que hacer). Panel tinta con texto crema y filete oro (Design System §8.4). Aparece y desaparece con un
    /// fundido corto. Se crea por código, como el resto del HUD provisional.
    /// </summary>
    public sealed class TutorialHintView : MonoBehaviour
    {
        private static readonly Color Tinta = new Color32(0x03, 0x20, 0x27, 0xEB);   // tinta al 92 %
        private static readonly Color Crema = new Color32(0xFB, 0xEB, 0xC9, 0xFF);
        private static readonly Color Oro = new Color32(0xF9, 0xAC, 0x13, 0xFF);

        private const float FadeSpeed = 6f;

        private CanvasGroup group;
        private TextMeshProUGUI label;
        private RectTransform box;
        private float targetAlpha;

        public static TutorialHintView Create()
        {
            var go = new GameObject("TutorialHint", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 250; // por encima del HUD, por debajo de la pausa (300) y del diálogo (400)
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var view = go.AddComponent<TutorialHintView>();
            view.group = go.GetComponent<CanvasGroup>();
            view.group.alpha = 0f;
            view.group.blocksRaycasts = false;
            view.group.interactable = false;

            var boxGo = new GameObject("Box", typeof(RectTransform), typeof(Image));
            boxGo.transform.SetParent(go.transform, false);
            view.box = (RectTransform)boxGo.transform;
            view.box.anchorMin = view.box.anchorMax = view.box.pivot = new Vector2(0.5f, 0f);
            view.box.anchoredPosition = new Vector2(0f, 170f); // encima del aviso de interacción (80)
            view.box.sizeDelta = new Vector2(900f, 90f);
            var image = boxGo.GetComponent<Image>();
            image.color = Tinta;
            image.raycastTarget = false;

            var line = new GameObject("Filete", typeof(RectTransform), typeof(Image));
            line.transform.SetParent(boxGo.transform, false);
            var lineRect = (RectTransform)line.transform;
            lineRect.anchorMin = new Vector2(0f, 1f);
            lineRect.anchorMax = Vector2.one;
            lineRect.pivot = new Vector2(0.5f, 1f);
            lineRect.sizeDelta = new Vector2(0f, 3f);
            var lineImage = line.GetComponent<Image>();
            lineImage.color = Oro;
            lineImage.raycastTarget = false;

            var textGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(boxGo.transform, false);
            var textRect = (RectTransform)textGo.transform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(32f, 14f);
            textRect.offsetMax = new Vector2(-32f, -14f);
            view.label = textGo.GetComponent<TextMeshProUGUI>();
            view.label.fontSize = 28f;
            view.label.color = Crema;
            view.label.alignment = TextAlignmentOptions.Center;
            view.label.raycastTarget = false;
            return view;
        }

        /// <summary>Muestra el aviso. Vacío o null lo oculta.</summary>
        public void Show(string text)
        {
            if (string.IsNullOrEmpty(text)) { Hide(); return; }
            label.text = text;
            // La banda crece si el texto ocupa más de una línea (no se corta información).
            float height = label.GetPreferredValues(text, box.sizeDelta.x - 64f, 0f).y + 28f;
            box.sizeDelta = new Vector2(box.sizeDelta.x, Mathf.Max(90f, height));
            targetAlpha = 1f;
        }

        public void Hide() => targetAlpha = 0f;

        private void Update()
        {
            group.alpha = Mathf.MoveTowards(group.alpha, targetAlpha, FadeSpeed * Time.unscaledDeltaTime);
        }
    }
}
