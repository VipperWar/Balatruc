using System;
using System.Collections;
using Balatruc.Presentation.Audio;
using Balatruc.Presentation.Hud;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Balatruc.Rewards
{
    /// <summary>
    /// Sobre interactivo de recompensa inspirado en <c>CraftCards.Demo.BoosterPack</c> (arrastre de la pestaña superior
    /// con resistencia, temblor de tensión al acercarse al umbral de rasgado, destello y desvanecimiento) adaptado
    /// al Design System de Balatruc, con soporte de clic directo además de arrastre y visualización opcional del palo.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class RewardBoosterPackView : MonoBehaviour,
        IBeginDragHandler,
        IDragHandler,
        IEndDragHandler,
        IPointerEnterHandler,
        IPointerExitHandler,
        IPointerClickHandler
    {
        public static readonly Vector2 ReferenceSize = new Vector2(260f, 384f);

        private static readonly Color Tinta = new Color32(0x03, 0x20, 0x27, 0xFF);
        private static readonly Color Crema = new Color32(0xFB, 0xEB, 0xC9, 0xFF);
        private static readonly Color Marfil = new Color32(0xFF, 0xF8, 0xEC, 0xFF);
        private static readonly Color Oro = new Color32(0xF9, 0xAC, 0x13, 0xFF);

        private RectTransform _topPart;
        private RectTransform _bodyPart;
        private Image _hoverGlow;
        private CanvasGroup _canvasGroup;

        private RewardPackOffer _offer;
        private Action<RewardBoosterPackView> _onOpened;
        private Action<RewardBoosterPackView> _onDragStarted;

        private float _ripThreshold = 110f;
        private float _shakeIntensity = 7f;

        private Vector2 _startDragPos;
        private Vector2 _topStartPos;
        private Vector2 _bodyStartPos;
        private Vector3 _baseScale = Vector3.one;
        private Vector2 _baseAnchoredPos;
        private bool _isDragging;
        private bool _isHovered;
        private bool _isOpened;
        private bool _isLocked;
        private bool _isRippingAnimation;
        private bool _hasMovedDuringPointer;

        public RewardPackOffer Offer => _offer;
        public RectTransform RectTransform => transform as RectTransform;
        public bool IsOpened => _isOpened;

        private void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
        }

        private void Update()
        {
            if (_isOpened || _isRippingAnimation) return;

            float targetScaleMul = (!_isLocked && (_isHovered || _isDragging)) ? 1.07f : 1f;
            Vector3 desiredScale = _baseScale * targetScaleMul;
            transform.localScale = Vector3.Lerp(transform.localScale, desiredScale, Time.unscaledDeltaTime * 14f);

            if (_hoverGlow != null)
            {
                Color c = _hoverGlow.color;
                float targetAlpha = (!_isLocked && (_isHovered || _isDragging)) ? 0.95f : 0f;
                c.a = Mathf.Lerp(c.a, targetAlpha, Time.unscaledDeltaTime * 14f);
                _hoverGlow.color = c;
            }
        }

        public void SetLocked(bool locked)
        {
            _isLocked = locked;
            if (_canvasGroup != null)
            {
                _canvasGroup.blocksRaycasts = !locked && !_isOpened;
            }
            if (locked)
            {
                _isHovered = false;
                _isDragging = false;
            }
        }

        public void SetBaseTransform(Vector2 anchoredPosition, float scale)
        {
            _baseAnchoredPos = anchoredPosition;
            _baseScale = new Vector3(scale, scale, 1f);
            if (RectTransform != null)
            {
                RectTransform.anchoredPosition = anchoredPosition;
                RectTransform.localScale = _baseScale;
            }
        }

        public Coroutine FadeOut(float duration = 0.25f)
        {
            return StartCoroutine(FadeOutRoutine(duration));
        }

        // ------------------------------------------------------------------ Interacción (Arrastre + Clic)

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_isOpened || _isLocked || _isRippingAnimation) return;
            _isHovered = true;
            SfxPlayer.PlayDealCard(pitch: 1.18f, pitchJitter: 0.03f);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _isHovered = false;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_isOpened || _isLocked || _isRippingAnimation) return;
            if (eventData.button != PointerEventData.InputButton.Left) return;

            _isDragging = true;
            _hasMovedDuringPointer = false;
            _startDragPos = eventData.position;
            _onDragStarted?.Invoke(this);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_isOpened || _isLocked || !_isDragging || _isRippingAnimation) return;

            Vector2 currentPos = eventData.position;
            Vector2 delta = currentPos - _startDragPos;
            float distance = delta.magnitude;

            if (distance > 12f) _hasMovedDuringPointer = true;

            Vector2 direction = distance > 0.001f ? delta / distance : Vector2.up;

            // 1. Mover la pestaña superior con sensación de resistencia (igual que CraftCards.Demo.BoosterPack)
            if (_topPart != null)
            {
                float visualOffset = Mathf.Clamp(distance, 0f, _ripThreshold + 24f);
                _topPart.anchoredPosition = _topStartPos + direction * visualOffset;
                float tilt = Mathf.Clamp(-delta.x * 0.14f, -18f, 18f);
                _topPart.localRotation = Quaternion.Euler(0f, 0f, tilt);
            }

            // 2. Temblor de tensión en el cuerpo del sobre
            if (_bodyPart != null)
            {
                float progress = Mathf.Clamp01(distance / _ripThreshold);
                float shake = progress * _shakeIntensity;
                _bodyPart.anchoredPosition = _bodyStartPos + new Vector2(
                    UnityEngine.Random.Range(-shake, shake),
                    UnityEngine.Random.Range(-shake, shake));
            }

            // 3. Umbral de rasgado superado -> abrir sobre
            if (distance >= _ripThreshold)
            {
                TriggerRipImmediate(direction);
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            _isDragging = false;
            if (!_isOpened && !_isRippingAnimation)
            {
                ResetParts();
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_isOpened || _isLocked || _isRippingAnimation) return;
            if (eventData.button != PointerEventData.InputButton.Left) return;
            if (_hasMovedDuringPointer) return;

            // Clic directo: reproduce animación rápida de sacudida + rasgado automático de la pestaña
            StartCoroutine(AutoRipRoutine());
        }

        private void TriggerRipImmediate(Vector2 ripDirection)
        {
            if (_isOpened || _isRippingAnimation) return;
            _isOpened = true;
            _isDragging = false;
            if (_canvasGroup != null) _canvasGroup.blocksRaycasts = false;

            StartCoroutine(FlyOffTopAndFadeRoutine(ripDirection));
            _onOpened?.Invoke(this);
        }

        private IEnumerator AutoRipRoutine()
        {
            _isRippingAnimation = true;
            _isHovered = false;
            if (_canvasGroup != null) _canvasGroup.blocksRaycasts = false;

            // Breve sacudida de tensión antes de rasgar
            float tensionDuration = 0.16f;
            float elapsed = 0f;
            while (elapsed < tensionDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / tensionDuration);
                float shake = t * _shakeIntensity * 1.15f;
                if (_bodyPart != null)
                {
                    _bodyPart.anchoredPosition = _bodyStartPos + new Vector2(
                        UnityEngine.Random.Range(-shake, shake),
                        UnityEngine.Random.Range(-shake, shake));
                }
                if (_topPart != null)
                {
                    _topPart.anchoredPosition = _topStartPos + new Vector2(t * 28f, t * 22f);
                    _topPart.localRotation = Quaternion.Euler(0f, 0f, -t * 10f);
                }
                yield return null;
            }

            _isOpened = true;
            _isRippingAnimation = false;
            StartCoroutine(FlyOffTopAndFadeRoutine(new Vector2(0.75f, 0.66f).normalized));
            _onOpened?.Invoke(this);
        }

        private IEnumerator FlyOffTopAndFadeRoutine(Vector2 ripDir)
        {
            if (ripDir.sqrMagnitude < 0.01f) ripDir = new Vector2(0.5f, 0.85f).normalized;

            Vector2 topOrigin = _topPart != null ? _topPart.anchoredPosition : _topStartPos;
            Vector2 topTarget = topOrigin + ripDir * 240f + new Vector2(0f, 80f);
            float startZ = _topPart != null ? _topPart.localEulerAngles.z : 0f;
            if (startZ > 180f) startZ -= 360f;
            float targetZ = startZ + (ripDir.x >= 0f ? -35f : 35f);

            float duration = 0.34f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);

                if (_topPart != null)
                {
                    _topPart.anchoredPosition = Vector2.LerpUnclamped(topOrigin, topTarget, eased);
                    _topPart.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(startZ, targetZ, eased));
                }

                if (_bodyPart != null)
                {
                    _bodyPart.anchoredPosition = Vector2.Lerp(_bodyPart.anchoredPosition, _bodyStartPos, eased);
                }

                if (_canvasGroup != null)
                {
                    _canvasGroup.alpha = Mathf.Lerp(1f, 0f, Mathf.Clamp01((t - 0.15f) / 0.85f));
                }

                transform.localScale = Vector3.Lerp(_baseScale * 1.07f, _baseScale * 1.18f, eased);
                yield return null;
            }

            if (_canvasGroup != null) _canvasGroup.alpha = 0f;
            gameObject.SetActive(false);
        }

        private IEnumerator FadeOutRoutine(float duration)
        {
            if (_canvasGroup == null) yield break;
            _canvasGroup.blocksRaycasts = false;
            float startAlpha = _canvasGroup.alpha;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                _canvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, t);
                transform.localScale = Vector3.Lerp(transform.localScale, _baseScale * 0.9f, t);
                yield return null;
            }
            _canvasGroup.alpha = 0f;
            gameObject.SetActive(false);
        }

        private void ResetParts()
        {
            if (_topPart != null)
            {
                _topPart.anchoredPosition = _topStartPos;
                _topPart.localRotation = Quaternion.identity;
            }
            if (_bodyPart != null)
            {
                _bodyPart.anchoredPosition = _bodyStartPos;
            }
        }

        // ------------------------------------------------------------------ Fábrica visual (Design System Balatruc)

        public static RewardBoosterPackView Create(
            Transform parent,
            RewardPackOffer offer,
            int index,
            Action<RewardBoosterPackView> onOpened,
            Action<RewardBoosterPackView> onDragStarted = null)
        {
            var rootGo = new GameObject($"Sobre_{index + 1}_{offer.DisplayLabel}",
                typeof(RectTransform),
                typeof(CanvasGroup),
                typeof(RewardBoosterPackView));
            rootGo.transform.SetParent(parent, false);

            var rootRect = (RectTransform)rootGo.transform;
            rootRect.anchorMin = new Vector2(0.5f, 0.5f);
            rootRect.anchorMax = new Vector2(0.5f, 0.5f);
            rootRect.pivot = new Vector2(0.5f, 0.5f);
            rootRect.sizeDelta = ReferenceSize;

            var view = rootGo.GetComponent<RewardBoosterPackView>();
            view._offer = offer;
            view._onOpened = onOpened;
            view._onDragStarted = onDragStarted;

            Color accent = offer.AccentColor;
            Color bodyBg = Color.Lerp(Tinta, accent, 0.36f);
            bodyBg.a = 1f;
            Color foilColor = Color.Lerp(accent, Crema, 0.24f);
            foilColor.a = 1f;

            // Resplandor exterior en hover (filete oro 4px)
            var glowGo = CreateUiImage(rootRect, "Hover_Glow", RoundedSprite.Frame(18, 5), Oro, raycast: false);
            var glowRect = (RectTransform)glowGo.transform;
            glowRect.anchorMin = Vector2.zero;
            glowRect.anchorMax = Vector2.one;
            glowRect.offsetMin = new Vector2(-8f, -8f);
            glowRect.offsetMax = new Vector2(8f, 8f);
            Color glowInit = Oro;
            glowInit.a = 0f;
            glowGo.color = glowInit;
            view._hoverGlow = glowGo;

            // Cuerpo principal del sobre (parte inferior + centro)
            var bodyGo = new GameObject("Part_Body", typeof(RectTransform));
            bodyGo.transform.SetParent(rootRect, false);
            var bodyRect = (RectTransform)bodyGo.transform;
            bodyRect.anchorMin = new Vector2(0.5f, 0.5f);
            bodyRect.anchorMax = new Vector2(0.5f, 0.5f);
            bodyRect.pivot = new Vector2(0.5f, 0.5f);
            bodyRect.sizeDelta = new Vector2(ReferenceSize.x, ReferenceSize.y - 54f);
            bodyRect.anchoredPosition = new Vector2(0f, -27f);

            // Sombra dura estilo naipe (Design System §5)
            var shadowImg = CreateUiImage(bodyRect, "Shadow", RoundedSprite.Fill(14), new Color(Tinta.r, Tinta.g, Tinta.b, 0.72f), raycast: false);
            var shadowRect = (RectTransform)shadowImg.transform;
            shadowRect.anchorMin = Vector2.zero;
            shadowRect.anchorMax = Vector2.one;
            shadowRect.offsetMin = new Vector2(7f, -10f);
            shadowRect.offsetMax = new Vector2(7f, -10f);

            // Fondo del cuerpo (recibe raycast)
            var bodyBgImg = CreateUiImage(bodyRect, "Fondo", RoundedSprite.Fill(14), bodyBg, raycast: true);
            Stretch(bodyBgImg.rectTransform);

            // Borde tinta exterior
            var bodyBorder = CreateUiImage(bodyRect, "Borde_Tinta", RoundedSprite.Frame(14, 4), Tinta, raycast: false);
            Stretch(bodyBorder.rectTransform);

            // Filete interior con color del palo
            var innerTrim = CreateUiImage(bodyRect, "Filete_Palo", RoundedSprite.Frame(10, 3), foilColor, raycast: false);
            Stretch(innerTrim.rectTransform, 10f, 10f, 10f, 10f);

            // Banda sellada inferior del sobre
            var bottomSeal = CreateUiImage(bodyRect, "Sello_Inferior", RoundedSprite.Fill(6), new Color(foilColor.r, foilColor.g, foilColor.b, 0.25f), raycast: false);
            var sealRect = bottomSeal.rectTransform;
            sealRect.anchorMin = new Vector2(0f, 0f);
            sealRect.anchorMax = new Vector2(1f, 0f);
            sealRect.pivot = new Vector2(0.5f, 0f);
            sealRect.offsetMin = new Vector2(14f, 14f);
            sealRect.offsetMax = new Vector2(-14f, 44f);

            // Medallón central crema (donde va el icono del palo o el '?' misterioso)
            var medallionBg = CreateUiImage(bodyRect, "Medallon", RoundedSprite.Fill(18), Crema, raycast: false);
            var medRect = medallionBg.rectTransform;
            medRect.anchorMin = new Vector2(0.5f, 0.5f);
            medRect.anchorMax = new Vector2(0.5f, 0.5f);
            medRect.pivot = new Vector2(0.5f, 0.5f);
            medRect.sizeDelta = new Vector2(146f, 146f);
            medRect.anchoredPosition = new Vector2(0f, 44f);

            var medallionFrame = CreateUiImage(medRect, "Medallon_Borde", RoundedSprite.Frame(18, 4), Tinta, raycast: false);
            Stretch(medallionFrame.rectTransform);

            var medallionAccent = CreateUiImage(medRect, "Medallon_Acento", RoundedSprite.Frame(14, 3), accent, raycast: false);
            Stretch(medallionAccent.rectTransform, 6f, 6f, 6f, 6f);

            if (offer.ShowSuit && offer.EmblemSprite != null)
            {
                var iconGo = new GameObject("Icono_Palo", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                iconGo.transform.SetParent(medRect, false);
                var iconRect = (RectTransform)iconGo.transform;
                Stretch(iconRect, 22f, 22f, 22f, 22f);
                var iconImg = iconGo.GetComponent<Image>();
                iconImg.sprite = offer.EmblemSprite;
                iconImg.preserveAspect = true;
                iconImg.color = Color.white;
                iconImg.raycastTarget = false;
            }
            else
            {
                var qText = CreateLabel(medRect, "Texto_Misterio", offer.ShowSuit ? "★" : "?", 74f, FontStyles.Bold, Tinta);
                Stretch(qText.rectTransform);
            }

            // Etiqueta del palo / sobre
            string titleText = offer.ShowSuit
                ? offer.DisplayLabel.ToUpperInvariant()
                : "MISTERIOSO";
            var titleLabel = CreateLabel(bodyRect, "Nombre_Palo", titleText, 26f, FontStyles.Bold, Crema);
            var titleRect = titleLabel.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 0.5f);
            titleRect.anchorMax = new Vector2(1f, 0.5f);
            titleRect.pivot = new Vector2(0.5f, 0.5f);
            titleRect.offsetMin = new Vector2(18f, -74f);
            titleRect.offsetMax = new Vector2(-18f, -34f);
            titleLabel.enableAutoSizing = true;
            titleLabel.fontSizeMin = 17f;
            titleLabel.fontSizeMax = 26f;

            // Chip de número de cartas (e.g. "3 cartas")
            int cardCount = offer.Cards != null ? offer.Cards.Count : 0;
            string countStr = cardCount == 1 ? "1 carta" : $"{cardCount} cartas";
            var chipBg = CreateUiImage(bodyRect, "Chip_Cantidad", RoundedSprite.Fill(10), Marfil, raycast: false);
            var chipRect = chipBg.rectTransform;
            chipRect.anchorMin = new Vector2(0.5f, 0f);
            chipRect.anchorMax = new Vector2(0.5f, 0f);
            chipRect.pivot = new Vector2(0.5f, 0f);
            chipRect.sizeDelta = new Vector2(146f, 34f);
            chipRect.anchoredPosition = new Vector2(0f, 52f);

            var chipFrame = CreateUiImage(chipRect, "Chip_Borde", RoundedSprite.Frame(10, 2), Tinta, raycast: false);
            Stretch(chipFrame.rectTransform);

            var chipLabel = CreateLabel(chipRect, "Chip_Texto", countStr, 18f, FontStyles.Bold, Tinta);
            Stretch(chipLabel.rectTransform);

            // Indicación sutil en la banda inferior
            var hintLabel = CreateLabel(sealRect, "Hint_Abrir", "Arrastra o pulsa", 15f, FontStyles.Italic, Crema);
            Stretch(hintLabel.rectTransform);

            // Pestaña superior rasgable (Part_Top)
            var topGo = new GameObject("Part_Top", typeof(RectTransform));
            topGo.transform.SetParent(rootRect, false);
            var topRect = (RectTransform)topGo.transform;
            topRect.anchorMin = new Vector2(0.5f, 0.5f);
            topRect.anchorMax = new Vector2(0.5f, 0.5f);
            topRect.pivot = new Vector2(0.5f, 0.5f);
            topRect.sizeDelta = new Vector2(ReferenceSize.x, 58f);
            topRect.anchoredPosition = new Vector2(0f, ReferenceSize.y * 0.5f - 29f);

            var topFill = CreateUiImage(topRect, "Top_Fondo", RoundedSprite.Fill(10), foilColor, raycast: true);
            Stretch(topFill.rectTransform);

            var topBorder = CreateUiImage(topRect, "Top_Borde", RoundedSprite.Frame(10, 4), Tinta, raycast: false);
            Stretch(topBorder.rectTransform);

            // Línea de rasgado inferior en la pestaña
            var tearText = CreateLabel(topRect, "Top_Texto", "▲  RASGAR SOBRE  ▲", 16f, FontStyles.Bold, Tinta);
            Stretch(tearText.rectTransform, 8f, 8f, 6f, 6f);

            view._bodyPart = bodyRect;
            view._topPart = topRect;
            view._bodyStartPos = bodyRect.anchoredPosition;
            view._topStartPos = topRect.anchoredPosition;

            return view;
        }

        private static Image CreateUiImage(Transform parent, string name, Sprite sprite, Color color, bool raycast)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        private static TextMeshProUGUI CreateLabel(Transform parent, string name, string text, float size, FontStyles style, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.raycastTarget = false;
            if (TMP_Settings.defaultFontAsset != null) tmp.font = TMP_Settings.defaultFontAsset;
            return tmp;
        }

        private static void Stretch(RectTransform rt, float left = 0f, float right = 0f, float top = 0f, float bottom = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            rt.pivot = new Vector2(0.5f, 0.5f);
        }
    }
}
