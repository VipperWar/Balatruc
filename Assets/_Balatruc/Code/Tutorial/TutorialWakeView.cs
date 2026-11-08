using System;
using System.Collections;
using TMPro;
using Balatruc.Presentation.Hud;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Balatruc.Tutorial
{
    /// <summary>
    /// Fin del sueño (GDD 6.1 y 8.4): la pantalla se llena de la luz del amanecer y aparece la carta de la abuela
    /// con el mazo real. Un botón (o E / Intro) cierra y empieza la expedición. Se crea por código.
    /// Colores del Design System: amanecer oro → crema, carta en marfil con contorno tinta y nombre en oro.
    /// </summary>
    public sealed class TutorialWakeView : MonoBehaviour
    {
        private static readonly Color Tinta = new Color32(0x03, 0x20, 0x27, 0xFF);
        private static readonly Color Crema = new Color32(0xFB, 0xEB, 0xC9, 0xFF);
        private static readonly Color Marfil = new Color32(0xFF, 0xF8, 0xEC, 0xFF);
        private static readonly Color Oro = new Color32(0xF9, 0xAC, 0x13, 0xFF);
        private static readonly Color Naranja = new Color32(0xEF, 0x7D, 0x1A, 0xFF);
        private static readonly Color TintaSuave = new Color32(0x2E, 0x3B, 0x3F, 0xFF);

        private CanvasGroup dawn;
        private CanvasGroup letter;
        private Action onDone;
        private bool done;
        private bool inSequence;

        /// <summary>Amanecer, carta y botón. onDone se llama una sola vez al cerrar la carta.</summary>
        public static TutorialWakeView Play(string title, string letterText, string buttonLabel, Action onDone)
        {
            if (EventSystem.current == null)
                new GameObject("EventSystem (temporal)", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var go = new GameObject("TutorialWake", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 450; // por encima del diálogo; por debajo del fundido de sala (500)
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var view = go.AddComponent<TutorialWakeView>();
            UiLayers.BeginSequence(); // ni pausa ni Opciones durante el despertar
            view.inSequence = true;
            view.onDone = onDone;
            view.Build(title, letterText, buttonLabel);
            view.StartCoroutine(view.Run());
            return view;
        }

        private void OnDestroy() => EndSequence();

        private void EndSequence()
        {
            if (!inSequence) return;
            inSequence = false;
            UiLayers.EndSequence();
        }

        private void Build(string title, string letterText, string buttonLabel)
        {
            // Amanecer: degradado vertical oro (abajo) → crema (arriba) con dos bandas.
            var dawnGo = Rect("Dawn", transform, Vector2.zero, Vector2.one);
            dawn = dawnGo.gameObject.AddComponent<CanvasGroup>();
            dawn.alpha = 0f;
            Band(dawnGo, 0f, 0.35f, Naranja);
            Band(dawnGo, 0.35f, 0.7f, Oro);
            Band(dawnGo, 0.7f, 1f, Crema);

            // Carta de la abuela, como un naipe: marfil, contorno tinta y sombra dura.
            var letterRoot = Rect("Letter", transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            letter = letterRoot.gameObject.AddComponent<CanvasGroup>();
            letter.alpha = 0f;
            letter.interactable = false;
            letter.blocksRaycasts = false;

            var shadow = Rect("Shadow", letterRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            shadow.anchoredPosition = new Vector2(8f, -12f);
            shadow.sizeDelta = new Vector2(900f, 560f);
            shadow.gameObject.AddComponent<Image>().color = Tinta;

            var card = Rect("Card", letterRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            card.sizeDelta = new Vector2(900f, 560f);
            card.gameObject.AddComponent<Image>().color = Marfil;
            var outline = card.gameObject.AddComponent<Outline>();
            outline.effectColor = Tinta;
            outline.effectDistance = new Vector2(4f, -4f);

            var titleText = Text(card, "Title", title, 52f, Tinta, FontStyles.Bold);
            titleText.rectTransform.anchorMin = new Vector2(0f, 1f);
            titleText.rectTransform.anchorMax = Vector2.one;
            titleText.rectTransform.pivot = new Vector2(0.5f, 1f);
            titleText.rectTransform.sizeDelta = new Vector2(-80f, 90f);
            titleText.rectTransform.anchoredPosition = new Vector2(0f, -30f);

            var bodyText = Text(card, "Body", letterText, 32f, TintaSuave, FontStyles.Italic);
            bodyText.rectTransform.anchorMin = Vector2.zero;
            bodyText.rectTransform.anchorMax = Vector2.one;
            bodyText.rectTransform.offsetMin = new Vector2(60f, 140f);
            bodyText.rectTransform.offsetMax = new Vector2(-60f, -130f);

            var button = Rect("Start", card, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
            button.pivot = new Vector2(0.5f, 0f);
            button.anchoredPosition = new Vector2(0f, 40f);
            button.sizeDelta = new Vector2(460f, 80f);
            var buttonImage = button.gameObject.AddComponent<Image>();
            buttonImage.color = Oro;
            var buttonOutline = button.gameObject.AddComponent<Outline>();
            buttonOutline.effectColor = Tinta;
            buttonOutline.effectDistance = new Vector2(3f, -3f);
            var uiButton = button.gameObject.AddComponent<Button>();
            uiButton.targetGraphic = buttonImage;
            uiButton.onClick.AddListener(Finish);
            var label = Text(button, "Label", buttonLabel, 32f, Tinta, FontStyles.Bold);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.sizeDelta = Vector2.zero;
        }

        private IEnumerator Run()
        {
            yield return Fade(dawn, 1f, 1.6f);
            yield return Fade(letter, 1f, 0.6f);
            letter.interactable = true;
            letter.blocksRaycasts = true;
        }

        private void Update()
        {
            if (done || letter == null || !letter.interactable) return;
            var keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.eKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame)) Finish();
        }

        private void Finish()
        {
            if (done) return;
            done = true;
            EndSequence();
            letter.interactable = false;
            onDone?.Invoke();
        }

        private static IEnumerator Fade(CanvasGroup group, float target, float duration)
        {
            float start = group.alpha, t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t / duration));
                yield return null;
            }
            group.alpha = target;
        }

        private static void Band(RectTransform parent, float from, float to, Color color)
        {
            var band = Rect("Band", parent, new Vector2(0f, from), new Vector2(1f, to));
            var image = band.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = true; // tapa el juego
        }

        private static TextMeshProUGUI Text(Transform parent, string name, string value, float size, Color color, FontStyles style)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.fontStyle = style;
            text.alignment = TextAlignmentOptions.Center;
            text.enableAutoSizing = true; // la carta no corta el texto en ningún idioma
            text.fontSizeMin = 20f;
            text.fontSizeMax = size;
            text.raycastTarget = false;
            return text;
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }
    }
}
