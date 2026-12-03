using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace CraftCards
{
    public enum HandLayoutType
    {
        Arc,
        Linear
    }

    /// <summary>
    /// Manages the positioning and rotation of cards within a container.
    /// </summary>
    public class HandManager : MonoBehaviour
    {
        #region Configuration

        [Header("Layout Settings")]
        public HandLayoutType layoutType = HandLayoutType.Arc;

        [Header("Arc Layout")]
        [SerializeField] protected float _arcAngle = 35f;
        [SerializeField] protected float _radius = 1500f;
        [SerializeField] protected Vector3 _centerOffset = new Vector3(0, -1500, 0);

        [Header("Linear Layout")]
        [SerializeField] protected float _linearSpacing = 300f;
        [SerializeField] protected Vector3 _linearOffset = Vector3.zero;

        [Header("Events")]
        [Tooltip("Fired when the hand becomes empty.")]
        public UnityEvent OnHandEmpty;

        [Tooltip("Fired whenever the card count changes. Int = new count.")]
        public UnityEvent<int> OnCardCountChanged;

        #endregion

        #region Public Properties
        public bool IsAnyCardDragging { get; set; } = false;
        public int CardCount => _cards.Count;
        public IReadOnlyList<CardInteraction> Cards => _cards;
        public float ArcAngle
        {
            get => _arcAngle;
            set => _arcAngle = value;
        }
        public float Radius
        {
            get => _radius;
            set => _radius = value;
        }
        public Vector3 CenterOffset
        {
            get => _centerOffset;
            set => _centerOffset = value;
        }
        #endregion

        #region Internal State

        private List<CardInteraction> _cards = new List<CardInteraction>();
        private CardInteraction _currentHoveredCard;

        private readonly List<CardInteraction> _activeCardsCache =
            new List<CardInteraction>();

        #endregion

        // ---------------------------------------------------------------
        // UNITY LIFECYCLE
        // ---------------------------------------------------------------

        /// <summary>
        /// Called by Unity every frame.
        /// If you override this method in a subclass, you must call base.Update()
        /// to ensure layout logic continues to run.
        /// </summary>
        protected virtual void Update()
        {
            CalculateLayout();
        }

        // ---------------------------------------------------------------
        // CARD REGISTRY
        // ---------------------------------------------------------------

        public void RegisterCard(CardInteraction card)
        {
            if (_cards.Contains(card)) return;

            _cards.Add(card);
            card.transform.SetParent(transform, true);
            card.transform.localScale = Vector3.one;

            Vector3 p = card.transform.localPosition;
            p.z = 0;
            card.transform.localPosition = p;

            OnCardCountChanged?.Invoke(_cards.Count);
        }

        public void RemoveCard(CardInteraction card)
        {
            if (!_cards.Contains(card)) return;

            if (card != null && card.IsDragging)
                IsAnyCardDragging = false;

            if (_currentHoveredCard == card)
                _currentHoveredCard = null;

            _cards.Remove(card);
            OnCardCountChanged?.Invoke(_cards.Count);

            if (_cards.Count == 0)
                OnHandEmpty?.Invoke();
        }

        /// <summary>
        /// Removes and destroys all cards in the hand.
        /// Excludes non-card children from destruction.
        /// </summary>
        public void ClearHand()
        {
            for (int i = _cards.Count - 1; i >= 0; i--)
            {
                var card = _cards[i];
                if (card != null)
                {
                    card.gameObject.SetActive(false);
                    card.transform.SetParent(null, false);
                    if (Application.isPlaying)
                        Destroy(card.gameObject);
                    else
                        DestroyImmediate(card.gameObject);
                }
            }

            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i);
                if (child != null && child.GetComponent<CardInteraction>() != null)
                {
                    child.gameObject.SetActive(false);
                    child.SetParent(null, false);
                    if (Application.isPlaying)
                        Destroy(child.gameObject);
                    else
                        DestroyImmediate(child.gameObject);
                }
            }

            _cards.Clear();
            _currentHoveredCard = null;
            IsAnyCardDragging = false;

            OnCardCountChanged?.Invoke(0);
            OnHandEmpty?.Invoke();
        }

        // ---------------------------------------------------------------
        // INPUT HANDLERS
        // ---------------------------------------------------------------

        public void RequestHover(CardInteraction card)
        {
            if (IsAnyCardDragging) return;
            if (_currentHoveredCard == card) return;

            if (_currentHoveredCard != null)
                _currentHoveredCard.ResetVisualState();

            _currentHoveredCard = card;
            _currentHoveredCard.SetHoverState(true);
        }

        public void RequestUnhover(CardInteraction card)
        {
            if (_currentHoveredCard == card)
            {
                card.SetHoverState(false);
                _currentHoveredCard = null;
            }
        }

        // ---------------------------------------------------------------
        // LAYOUT MATH
        // ---------------------------------------------------------------

        /// <summary>
        /// Synchronizes child cards and recalculates the hand layout immediately.
        /// </summary>
        public void ForceUpdateLayout(bool snapImmediately = false)
        {
            for (int i = 0; i < transform.childCount; i++)
            {
                var child = transform.GetChild(i);
                if (child == null || !child.gameObject.activeSelf) continue;

                var childCard = child.GetComponent<CardInteraction>();
                if (childCard != null && !_cards.Contains(childCard))
                {
                    _cards.Add(childCard);
                }
            }

            CalculateLayout();

            if (snapImmediately)
            {
                for (int i = 0; i < _activeCardsCache.Count; i++)
                {
                    var card = _activeCardsCache[i];
                    if (card != null)
                    {
                        card.SnapToHandTarget();
                    }
                }
            }
        }

        private void CalculateLayout()
        {
            for (int i = _cards.Count - 1; i >= 0; i--)
            {
                if (_cards[i] == null) _cards.RemoveAt(i);
            }

            _activeCardsCache.Clear();

            for (int i = 0; i < _cards.Count; i++)
            {
                var card = _cards[i];
                if (card.gameObject.activeSelf && !card.IsDragging)
                    _activeCardsCache.Add(card);
            }

            int count = _activeCardsCache.Count;
            if (count == 0) return;

            if (layoutType == HandLayoutType.Arc)
                CalculateArcLayout(_activeCardsCache, count);
            else
                CalculateLinearLayout(_activeCardsCache, count);
        }

        private void CalculateArcLayout(List<CardInteraction> cards, int count)
        {
            float angleStep = _arcAngle / (count > 1 ? count - 1 : 1);
            float currentAngle = count == 1 ? 0f : _arcAngle / 2f;

            for (int i = 0; i < count; i++)
            {
                float radians = (currentAngle + 90f) * Mathf.Deg2Rad;

                Vector3 localPoint = new Vector3(
                    Mathf.Cos(radians) * _radius,
                    Mathf.Sin(radians) * _radius,
                    0f) + _centerOffset;

                cards[i].TargetHandPosition =
                    transform.TransformPoint(localPoint);

                cards[i].TargetHandRotation =
                    transform.rotation * Quaternion.Euler(0, 0, currentAngle);

                currentAngle -= angleStep;
            }
        }

        private void CalculateLinearLayout(List<CardInteraction> cards, int count)
        {
            float totalWidth = (count - 1) * _linearSpacing;
            float startX = -totalWidth / 2f;

            for (int i = 0; i < count; i++)
            {
                Vector3 localPoint = new Vector3(
                    startX + (i * _linearSpacing),
                    0f, 0f) + _linearOffset;

                cards[i].TargetHandPosition =
                    transform.TransformPoint(localPoint);

                cards[i].TargetHandRotation = transform.rotation;
            }
        }

        // ---------------------------------------------------------------
        // GIZMOS
        // ---------------------------------------------------------------

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;

            if (layoutType == HandLayoutType.Arc)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(_centerOffset, 20f);
                Gizmos.color = new Color(0, 1, 0, 0.1f);
                Gizmos.DrawWireSphere(_centerOffset, _radius);
            }
            else
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawWireCube(_linearOffset, new Vector3(500, 100, 0));
            }
        }
#endif
    }
}