using Balatruc.Core.Cards;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Balatruc.Deck
{
    /// <summary>
    /// Marca de una carta pintada con el Rotulador permanente: una franja del color del palo nuevo, con su nombre, sobre
    /// la parte baja de la carta (como un trazo de rotulador). La usan la gestión de mazo y la mano del duelo.
    /// Va dentro de «Visuals» para moverse e inclinarse con la carta.
    /// </summary>
    public sealed class PaintedSuitBadge : MonoBehaviour
    {
        private const string ObjectName = "Rotulador";

        /// <summary>Pone (o cambia) la marca del palo pintado en una carta; con null la quita.</summary>
        public static void Apply(GameObject card, Suit? paintedSuit)
        {
            if (card == null) return;
            Transform visuals = card.transform.Find("Visuals");
            Transform parent = visuals != null ? visuals : card.transform;

            var existing = parent.Find(ObjectName);
            if (!paintedSuit.HasValue)
            {
                if (existing != null) Destroy(existing.gameObject);
                return;
            }

            GameObject badge = existing != null ? existing.gameObject : Create(parent);
            Layout((RectTransform)badge.transform, parent);
            badge.transform.SetAsLastSibling();
            badge.GetComponent<Image>().color = ColorOf(paintedSuit.Value);
            badge.GetComponentInChildren<TextMeshProUGUI>().text = paintedSuit.Value.ShortLabel();
        }

        /// <summary>Color de cada palo (los 4 clásicos + los 4 palos especiales).</summary>
        public static Color ColorOf(Suit suit) => suit switch
        {
            Suit.Oros => new Color(0.95f, 0.72f, 0.12f, 0.95f),
            Suit.Copas => new Color(0.86f, 0.2f, 0.2f, 0.95f),
            Suit.Espadas => new Color(0.2f, 0.42f, 0.9f, 0.95f),
            Suit.Bastos => new Color(0.25f, 0.62f, 0.28f, 0.95f),
            Suit.Anime => new Color(0.54f, 0.36f, 0.77f, 0.95f),
            Suit.Deportes => new Color(0.94f, 0.49f, 0.10f, 0.95f),
            Suit.Criaturas => new Color(0.18f, 0.55f, 0.49f, 0.95f),
            Suit.JuegosMesa => new Color(0.75f, 0.22f, 0.42f, 0.95f),
            _ => new Color(0.25f, 0.62f, 0.28f, 0.95f),
        };

        // Tamaño y sitio a partir del dibujo de la carta tal como se ve (la ilustración a carta completa o, si no, el
        // fondo; 89 × 128 en el prefab de CraftCards y la gestión de mazo lo escala ×2): una franja en la parte baja.
        private static void Layout(RectTransform rect, Transform parent)
        {
            Vector2 size = new Vector2(89f, 128f);
            Vector2 center = Vector2.zero;
            RectTransform art = parent.Find("Illustration") as RectTransform;
            if (art == null || !art.gameObject.activeSelf) art = parent.Find("Background") as RectTransform;
            if (art != null)
            {
                size = Vector2.Scale(art.rect.size, art.localScale);
                center = art.anchoredPosition;
            }
            float height = size.y * 0.15f;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(size.x * 0.9f, height);
            rect.anchoredPosition = center + new Vector2(0f, -size.y * 0.5f + height * 0.5f + size.y * 0.1f);
            rect.localRotation = Quaternion.Euler(0f, 0f, 6f);
            rect.localScale = Vector3.one;
        }

        private static GameObject Create(Transform parent)
        {
            var go = new GameObject(ObjectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(PaintedSuitBadge));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            go.GetComponent<Image>().raycastTarget = false;

            var textGo = new GameObject("Palo", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            var textRect = (RectTransform)textGo.transform;
            textRect.SetParent(rect, false);
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(2f, 1f);
            textRect.offsetMax = new Vector2(-2f, -1f);
            var text = textGo.GetComponent<TextMeshProUGUI>();
            text.enableAutoSizing = true;
            text.fontSizeMin = 4f;
            text.fontSizeMax = 40f;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.raycastTarget = false;
            return go;
        }
    }
}
