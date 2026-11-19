using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;

namespace CraftCards
{
    public class DropZone : MonoBehaviour, IDropHandler
    {
        public enum ZoneType
        {
            Board,
            Graveyard,
            Hand,
            Void
        }

        [Header("Zone Settings")]
        [SerializeField] protected ZoneType _type = ZoneType.Board;
        [SerializeField] protected bool _destroyOnDrop = false;

        [Header("Stack Settings")]
        [Tooltip("Maximum cards allowed. 0 = unlimited.")]
        [SerializeField] protected int _maxCards = 0;

        [Tooltip("Pixel offset per card to create a visible stack effect.")]
        [SerializeField] protected Vector2 _stackOffset = new Vector2(2f, -3f);

        [Tooltip("Rotation in degrees per card in the stack.")]
        [SerializeField] protected float _stackRotationOffset = 1.5f;

        [Tooltip("Local scale applied to cards dropped into this zone.")]
        [SerializeField] protected Vector3 _droppedCardScale = new Vector3(1.1f, 1.1f, 1f);

        [Header("Tag Validation")]
        [Tooltip("If empty, all cards are accepted.")]
        [SerializeField] protected List<string> _acceptedTags = new List<string>();

        [Header("Events")]
        public UnityEvent<CardInteraction> OnCardDropped = new UnityEvent<CardInteraction>();
        public UnityEvent<CardInteraction> OnCardRejected = new UnityEvent<CardInteraction>();

        /// <summary>
        /// Optional external validation predicate evaluated before accepting a dropped card.
        /// If assigned and returns false, the drop is rejected and the card returns to hand.
        /// </summary>
        public System.Func<CardInteraction, bool> CustomDropValidator { get; set; }

        public ZoneType Type => _type;
        public int CardCount => _droppedCards.Count;
        public IReadOnlyList<CardInteraction> DroppedCards => _droppedCards;
        public Vector3 DroppedCardScale
        {
            get => _droppedCardScale;
            set => _droppedCardScale = value;
        }

        protected readonly List<CardInteraction> _droppedCards =
            new List<CardInteraction>();

        public virtual void OnDrop(PointerEventData eventData)
        {
            if (eventData.pointerDrag == null) return;

            var card = eventData.pointerDrag.GetComponent<CardInteraction>();
            if (card == null) return;

            if (!ValidateDrop(card))
            {
                OnCardRejected?.Invoke(card);
                return;
            }

            HandleDrop(card);
        
            HandleDropEventComplete(card);
        }

        /// <summary>
        /// Override this hook to add custom behavior after a drop is fully processed.
        /// </summary>
        protected virtual void HandleDropEventComplete(CardInteraction card) { }

        protected virtual bool ValidateDrop(CardInteraction card)
        {
            if (CustomDropValidator != null && !CustomDropValidator(card))
                return false;

            if (_maxCards > 0 && _droppedCards.Count >= _maxCards)
                return false;

            if (_acceptedTags.Count == 0)
                return true;

            var renderer = card.GetComponent<CardRenderer>();
            if (renderer == null || renderer.Data == null) return false;

            foreach (var tag in renderer.Data.tags)
            {
                if (_acceptedTags.Contains(tag))
                    return true;
            }

            return false;
        }

        protected virtual void HandleDrop(CardInteraction card)
        {
            var hand = card.GetComponentInParent<HandManager>();
            if (hand != null) hand.RemoveCard(card);

            OnCardDropped?.Invoke(card);

            if (_destroyOnDrop)
            {
                Destroy(card.gameObject);
                return;
            }

            card.transform.SetParent(transform, true);

            for (int i = _droppedCards.Count - 1; i >= 0; i--)
            {
                if (_droppedCards[i] == null)
                    _droppedCards.RemoveAt(i);
            }

            // Calculate stacked position and rotation in local space
            int index = _droppedCards.Count;

            Vector2 localOffset = _stackOffset * index;
            float localRot = _stackRotationOffset * index;
            if (index % 2 == 1) localRot = -localRot;

            Vector3 targetLocalPos = new Vector3(localOffset.x, localOffset.y, 0f);
            Quaternion targetLocalRot = Quaternion.Euler(0f, 0f, localRot);

            _droppedCards.Add(card);

            card.PlaceInDropZoneStack(
                targetLocalPos,
                targetLocalRot,
                _droppedCardScale,
                isTopCard: true,
                sortingOrder: index + 1,
                upsideDown: false);

            UpdateStackInteractionStates();
        }

        /// <summary>
        /// Places a rival card into this zone starting from an off-screen local position above the board,
        /// resting upside down (180 degrees) and rotating upright (0 degrees) when hovered if it is the top card.
        /// </summary>
        public void PlaceRivalCard(
            CardInteraction card,
            Vector3 startLocalPosition,
            Vector3 startLocalScale)
        {
            if (card == null) return;

            card.transform.SetParent(transform, false);
            card.transform.localPosition = startLocalPosition;
            card.transform.localRotation = Quaternion.identity;
            card.transform.localScale = startLocalScale;

            for (int i = _droppedCards.Count - 1; i >= 0; i--)
            {
                if (_droppedCards[i] == null)
                    _droppedCards.RemoveAt(i);
            }

            int index = _droppedCards.Count;

            Vector2 localOffset = _stackOffset * index;
            float localRot = _stackRotationOffset * index;
            if (index % 2 == 1) localRot = -localRot;

            Vector3 targetLocalPos = new Vector3(localOffset.x, localOffset.y, 0f);
            Quaternion targetLocalRot = Quaternion.Euler(0f, 0f, localRot);

            _droppedCards.Add(card);

            card.PlaceInDropZoneStack(
                targetLocalPos,
                targetLocalRot,
                _droppedCardScale,
                isTopCard: true,
                sortingOrder: index + 1,
                upsideDown: true);

            if (!Application.isPlaying)
            {
                card.transform.localPosition = targetLocalPos;
                card.transform.localRotation = targetLocalRot;
                card.transform.localScale = _droppedCardScale;
            }

            UpdateStackInteractionStates();
            OnCardDropped?.Invoke(card);
        }

        public void UpdateStackInteractionStates()
        {
            for (int i = _droppedCards.Count - 1; i >= 0; i--)
            {
                if (_droppedCards[i] == null)
                    _droppedCards.RemoveAt(i);
            }

            int count = _droppedCards.Count;
            for (int i = 0; i < count; i++)
            {
                CardInteraction c = _droppedCards[i];
                bool isTopCard = (i == count - 1);
                c.SetZoneStackState(isTopCard, i + 1);
            }
        }

        public void RemoveCard(CardInteraction card)
        {
            _droppedCards.Remove(card);
            UpdateStackInteractionStates();
        }

        public void ClearZone(bool destroyCards = false)
        {
            foreach (var card in _droppedCards)
            {
                if (card == null) continue;
                if (destroyCards)
                {
                    card.gameObject.SetActive(false);
                    card.transform.SetParent(null, false);
                    if (Application.isPlaying)
                        Destroy(card.gameObject);
                    else
                        DestroyImmediate(card.gameObject);
                }
            }
            _droppedCards.Clear();
        }

        /// <summary>
        /// Removes and destroys all rival cards (upside-down cards) currently in this zone,
        /// and updates the stack positions and hover state of any remaining cards.
        /// </summary>
        public void ClearRivalCards()
        {
            for (int i = _droppedCards.Count - 1; i >= 0; i--)
            {
                var card = _droppedCards[i];
                if (card == null)
                {
                    _droppedCards.RemoveAt(i);
                    continue;
                }

                if (card.IsUpsideDownInZone)
                {
                    _droppedCards.RemoveAt(i);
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
                var childCard = child != null ? child.GetComponent<CardInteraction>() : null;
                if (childCard != null && childCard.IsUpsideDownInZone)
                {
                    child.gameObject.SetActive(false);
                    child.SetParent(null, false);
                    if (Application.isPlaying)
                        Destroy(child.gameObject);
                    else
                        DestroyImmediate(child.gameObject);
                }
            }

            for (int i = 0; i < _droppedCards.Count; i++)
            {
                var c = _droppedCards[i];
                if (c == null) continue;
                Vector2 localOffset = _stackOffset * i;
                float localRot = _stackRotationOffset * i;
                if (i % 2 == 1) localRot = -localRot;

                c.TargetZoneLocalPosition = new Vector3(localOffset.x, localOffset.y, 0f);
                c.TargetZoneLocalRotation = Quaternion.Euler(0f, 0f, localRot);
            }

            UpdateStackInteractionStates();
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;

            Gizmos.color = new Color(0.2f, 0.8f, 0.2f, 0.2f);
            Gizmos.DrawCube(Vector3.zero, new Vector3(100f, 140f, 1f));

            if (_stackOffset != Vector2.zero)
            {
                Gizmos.color = new Color(1f, 1f, 0f, 0.4f);
                for (int i = 1; i <= 3; i++)
                {
                    var pos = new Vector3(_stackOffset.x * i, _stackOffset.y * i, 0f);
                    Gizmos.DrawWireCube(pos, new Vector3(89f, 128f, 1f));
                }
            }
        }
#endif
    }
}