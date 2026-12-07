using CraftCards;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Balatruc.Presentation.Cards
{
    /// <summary>
    /// Disparador ligero añadido a cada carta visual (<c>Card_Template.prefab</c>):
    /// muestra <see cref="CardTooltipView"/> al mantener el cursor encima durante 2 segundos
    /// o de forma inmediata al hacer clic derecho sobre la carta.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CardTooltipTrigger : MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler,
        IPointerDownHandler,
        IBeginDragHandler
    {
        public const float HoverDelaySeconds = 2f;

        private CardRenderer _renderer;
        private CardInteraction _interaction;
        private CanvasGroup _canvasGroup;
        private RectTransform _visualAnchorRect;

        private bool _isPointerInside;
        private float _hoverElapsed;
        private bool _openedByHover;

        private void Awake()
        {
            CacheReferences();
        }

        private void OnDisable()
        {
            ResetStateAndHide();
        }

        private void OnDestroy()
        {
            ResetStateAndHide();
        }

        private void Update()
        {
            if (!_isPointerInside) return;

            if (!CanShowTooltip())
            {
                if (CardTooltipView.IsShowingFor(this))
                    CardTooltipView.Hide(this);
                _hoverElapsed = 0f;
                _openedByHover = false;
                return;
            }

            if (_openedByHover || CardTooltipView.IsShowingFor(this)) return;

            _hoverElapsed += Time.unscaledDeltaTime;
            if (_hoverElapsed >= HoverDelaySeconds)
            {
                _openedByHover = true;
                ShowNow();
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (eventData != null && eventData.dragging) return;
            _isPointerInside = true;
            _hoverElapsed = 0f;
            _openedByHover = false;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            ResetStateAndHide();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData == null) return;

            if (eventData.button == PointerEventData.InputButton.Right)
            {
                if (!CanShowTooltip()) return;

                if (CardTooltipView.IsShowingFor(this))
                {
                    CardTooltipView.Hide(this);
                    _hoverElapsed = 0f;
                    _openedByHover = false;
                }
                else
                {
                    _openedByHover = true;
                    ShowNow();
                }
            }
            else if (eventData.button == PointerEventData.InputButton.Left)
            {
                if (CardTooltipView.IsShowingFor(this))
                    CardTooltipView.Hide(this);
                _hoverElapsed = 0f;
            }
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData != null && eventData.button != PointerEventData.InputButton.Left) return;
            if (CardTooltipView.IsShowingFor(this))
                CardTooltipView.Hide(this);
            _hoverElapsed = 0f;
            _openedByHover = false;
        }

        private void ShowNow()
        {
            CacheReferences();
            if (_renderer == null || _renderer.Data == null) return;

            RectTransform anchor = ResolveAnchorRect();
            if (anchor == null) return;

            CardTooltipView.Show(this, _renderer.Data, anchor);
        }

        private bool CanShowTooltip()
        {
            CacheReferences();
            if (_renderer == null || _renderer.Data == null) return false;
            if (_canvasGroup != null && (!_canvasGroup.blocksRaycasts || _canvasGroup.alpha < 0.05f)) return false;
            if (_interaction != null && _interaction.IsDragging) return false;
            return true;
        }

        private void ResetStateAndHide()
        {
            _isPointerInside = false;
            _hoverElapsed = 0f;
            _openedByHover = false;
            CardTooltipView.Hide(this);
        }

        private void CacheReferences()
        {
            if (_renderer == null) _renderer = GetComponent<CardRenderer>();
            if (_interaction == null) _interaction = GetComponent<CardInteraction>();
            if (_canvasGroup == null) _canvasGroup = GetComponent<CanvasGroup>();
        }

        private RectTransform ResolveAnchorRect()
        {
            if (_visualAnchorRect != null) return _visualAnchorRect;

            Transform illustration = transform.Find("Visuals/Illustration");
            if (illustration is RectTransform artRect)
            {
                _visualAnchorRect = artRect;
                return _visualAnchorRect;
            }

            _visualAnchorRect = transform as RectTransform;
            return _visualAnchorRect;
        }
    }
}
