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

        [Header("Tag Validation")]
        [Tooltip("If empty, all cards are accepted.")]
        [SerializeField] protected List<string> _acceptedTags = new List<string>();

        [Header("Events")]
        public UnityEvent<CardInteraction> OnCardDropped;
        public UnityEvent<CardInteraction> OnCardRejected;

        public ZoneType Type => _type;
        public int CardCount => _droppedCards.Count;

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

            // Calculate stacked position and rotation in local space
            int index = _droppedCards.Count;

            Vector2 localOffset = _stackOffset * index;
            float localRot = _stackRotationOffset * index;
            if (index % 2 == 1) localRot = -localRot;

            card.transform.localPosition = new Vector3(localOffset.x, localOffset.y, 0f);
            card.transform.localRotation = Quaternion.Euler(0f, 0f, localRot);
            card.transform.localScale = Vector3.one;

            card.PlaceInZone();

            var canvas = card.GetComponent<Canvas>();
            if (canvas != null) canvas.sortingOrder = index + 1;

            _droppedCards.Add(card);
        }

        public void RemoveCard(CardInteraction card)
        {
            _droppedCards.Remove(card);
        }

        public void ClearZone(bool destroyCards = false)
        {
            foreach (var card in _droppedCards)
            {
                if (card == null) continue;
                if (destroyCards) Destroy(card.gameObject);
            }
            _droppedCards.Clear();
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