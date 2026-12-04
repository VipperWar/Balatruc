using System;
using CraftCards;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Balatruc.Deck
{
    /// <summary>
    /// Identidad interactiva de cada carta mostrada en <c>GestionMazo</c> (baraja activa, colección o carta seleccionada).
    /// Recibe clics para iniciar/confirmar/cancelar intercambios, reproduce un ligero temblor cuando es un destino válido
    /// y gestiona el levantamiento al pasar el ratón en cartas de colección (que no llevan <see cref="Canvas"/> propio
    /// para recortarse limpiamente con <c>RectMask2D</c>).
    /// </summary>
    public sealed class DeckCardSlotView : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        private const float TrembleAngleDegrees = 3.2f;
        private const float TrembleSpeed = 16.5f;
        private const float LocalHoverYOffset = 26f;
        private const float LocalHoverScale = 1.12f;
        private const float LocalHoverSpeed = 14f;

        public CardData Data { get; private set; }
        public bool IsKing { get; private set; }
        public bool IsInCollection { get; private set; }
        public int SlotIndex { get; private set; }
        public bool IsShowcaseCard { get; private set; }

        public event Action<DeckCardSlotView> Clicked;

        private bool _isTrembling;
        private float _tremblePhase;
        private float _trembleTime;
        private CanvasGroup _canvasGroup;
        private CardInteraction _cardInteraction;
        private Transform _visualsTransform;
        private bool _isLocalHovering;

        public void Initialize(
            CardData data,
            bool isKing,
            bool isInCollection,
            int slotIndex,
            bool isShowcaseCard,
            Action<DeckCardSlotView> onClicked)
        {
            Data = data;
            IsKing = isKing;
            IsInCollection = isInCollection;
            SlotIndex = slotIndex;
            IsShowcaseCard = isShowcaseCard;
            Clicked = onClicked;
            _tremblePhase = (slotIndex * 1.37f) + (isKing ? 0.7f : 0f);
            _canvasGroup = GetComponent<CanvasGroup>();
            _cardInteraction = GetComponent<CardInteraction>();
            _visualsTransform = transform.Find("Visuals");
            _isLocalHovering = false;
            if (_cardInteraction != null)
            {
                _cardInteraction.TargetHandRotation = Quaternion.identity;
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_cardInteraction != null || _isInteractionBlocked || _isMovedOut) return;
            _isLocalHovering = true;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_cardInteraction != null) return;
            _isLocalHovering = false;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData != null && eventData.button != PointerEventData.InputButton.Left) return;
            Clicked?.Invoke(this);
        }

        /// <summary>Activa o desactiva el temblor suave para indicar que esta carta es un objetivo válido de intercambio.</summary>
        public void SetTrembling(bool active)
        {
            if (_isTrembling == active) return;
            _isTrembling = active;
            if (!active)
            {
                transform.localRotation = Quaternion.identity;
                if (_cardInteraction != null)
                {
                    _cardInteraction.TargetHandRotation = Quaternion.identity;
                }
            }
            else
            {
                _trembleTime = 0f;
            }
        }

        private bool _isMovedOut;
        private bool _isInteractionBlocked;

        /// <summary>Oculta temporalmente la carta en su hueco original mientras se muestra movida al lateral.</summary>
        public void SetMovedOut(bool movedOut)
        {
            _isMovedOut = movedOut;
            if (movedOut) ResetLocalHoverImmediate();
            ApplyCanvasGroupState();
        }

        /// <summary>Bloquea o restaura la interacción (clic/hover) cuando esta carta no es objetivo válido durante un intercambio.</summary>
        public void SetInteractionBlocked(bool blocked)
        {
            _isInteractionBlocked = blocked;
            if (blocked)
            {
                if (_cardInteraction != null && _cardInteraction.IsHovering)
                {
                    _cardInteraction.ResetVisualState();
                }
                ResetLocalHoverImmediate();
            }
            ApplyCanvasGroupState();
        }

        private void ResetLocalHoverImmediate()
        {
            _isLocalHovering = false;
            if (_cardInteraction == null && _visualsTransform != null)
            {
                _visualsTransform.localPosition = Vector3.zero;
                _visualsTransform.localScale = Vector3.one;
            }
        }

        private void ApplyCanvasGroupState()
        {
            if (_canvasGroup == null) _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = _isMovedOut ? 0f : 1f;
                _canvasGroup.blocksRaycasts = !_isMovedOut && !_isInteractionBlocked;
            }
        }

        private void LateUpdate()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

            if (_cardInteraction == null && _visualsTransform != null)
            {
                Vector3 targetPos = _isLocalHovering ? Vector3.up * LocalHoverYOffset : Vector3.zero;
                Vector3 targetScale = _isLocalHovering ? Vector3.one * LocalHoverScale : Vector3.one;
                float t = 1f - Mathf.Exp(-LocalHoverSpeed * dt);
                _visualsTransform.localPosition = Vector3.Lerp(_visualsTransform.localPosition, targetPos, t);
                _visualsTransform.localScale = Vector3.Lerp(_visualsTransform.localScale, targetScale, t);
            }

            if (!_isTrembling) return;

            bool isHovering = _cardInteraction != null ? _cardInteraction.IsHovering : _isLocalHovering;
            if (isHovering)
            {
                if (_cardInteraction == null)
                {
                    float t = 1f - Mathf.Exp(-LocalHoverSpeed * dt);
                    transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.identity, t);
                }
                return;
            }

            _trembleTime += dt;
            float wave = Mathf.Sin(_trembleTime * TrembleSpeed + _tremblePhase) * 0.75f
                       + Mathf.Sin(_trembleTime * (TrembleSpeed * 1.63f) + _tremblePhase * 1.9f) * 0.25f;
            Quaternion rot = Quaternion.Euler(0f, 0f, wave * TrembleAngleDegrees);

            if (_cardInteraction != null)
            {
                _cardInteraction.TargetHandRotation = rot;
            }

            transform.localRotation = rot;
        }
    }
}
