using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Balatruc.Presentation.Hud
{
    /// <summary>
    /// Aviso de interacción abajo en el centro: «[E] Bajar al siguiente piso».
    /// Se crea por código; cuando haya diseño del HUD se puede sustituir por un prefab con el mismo componente.
    /// </summary>
    public sealed class InteractionPromptView : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI label;
        [SerializeField] private GameObject root;

        private string shownKey;
        private string shownText;

        public static InteractionPromptView Create()
        {
            var canvasGo = new GameObject("InteractionPrompt", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 300;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var box = new GameObject("Box", typeof(RectTransform), typeof(Image));
            box.transform.SetParent(canvasGo.transform, false);
            var boxRect = (RectTransform)box.transform;
            boxRect.anchorMin = boxRect.anchorMax = boxRect.pivot = new Vector2(0.5f, 0f);
            boxRect.anchoredPosition = new Vector2(0f, 80f);
            boxRect.sizeDelta = new Vector2(640f, 64f);
            var boxImage = box.GetComponent<Image>();
            boxImage.color = new Color(0f, 0f, 0f, 0.6f);
            boxImage.raycastTarget = false;

            var textGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(box.transform, false);
            var textRect = (RectTransform)textGo.transform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = textRect.offsetMax = Vector2.zero;
            var text = textGo.GetComponent<TextMeshProUGUI>();
            text.alignment = TextAlignmentOptions.Center;
            text.fontSize = 32f;
            text.color = Color.white;
            text.raycastTarget = false;

            var view = canvasGo.AddComponent<InteractionPromptView>();
            view.label = text;
            view.root = box;
            box.SetActive(false);
            return view;
        }

        public void Show(string key, string text)
        {
            if (!root.activeSelf) root.SetActive(true);
            if (key == shownKey && text == shownText) return; // no recomponer el texto en cada fotograma
            shownKey = key;
            shownText = text;
            label.text = $"<b>[{key}]</b>  {text}";
        }

        public void Hide()
        {
            if (root.activeSelf) root.SetActive(false);
        }
    }
}
