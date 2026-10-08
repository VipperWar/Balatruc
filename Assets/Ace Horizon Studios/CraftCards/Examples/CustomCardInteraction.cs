using UnityEngine;
using UnityEngine.EventSystems;
using CraftCards;

namespace CraftCards.Examples
{
    /// <summary>
    /// An example showing how to extend CardInteraction using the new Template Method hooks 
    /// without replacing or breaking the core interaction logic.
    /// </summary>
    public class CustomCardInteraction : CardInteraction
    {
        [Header("Custom Effects")]
        [SerializeField] private ParticleSystem _dragParticles;
        [SerializeField] private Color _hoverColorTint = Color.cyan;

        private Color _originalColor;
        private UnityEngine.UI.Image _cardImage;

        protected override void Awake()
        {
            // Base implementation must be called to cache core references
            // like _canvasGroup, _myCanvas, etc.
            base.Awake();
            
            _cardImage = GetComponentInChildren<UnityEngine.UI.Image>();
            if (_cardImage != null)
                _originalColor = _cardImage.color;
        }

        protected override void Update()
        {
            // Base implementation must be called to maintain physics and rotation
            base.Update();
            
            // Custom logic: Rotate the particle system to face up while dragging
            if (IsDragging && _dragParticles != null)
            {
                _dragParticles.transform.rotation = Quaternion.identity;
            }
        }

        protected override void HandleHoverStart(PointerEventData eventData)
        {
            // We can add logic when hovering starts
            if (_cardImage != null)
                _cardImage.color = _hoverColorTint;
                
            Debug.Log($"Custom Hover Start for Card");
        }

        protected override void HandleHoverExit(PointerEventData eventData)
        {
            // Restore color
            if (_cardImage != null)
                _cardImage.color = _originalColor;
        }

        protected override void HandleDragStart(PointerEventData eventData)
        {
            // We can read protected state from the base class (like IsLocked)
            if (IsLocked) return;

            // Trigger a custom visual effect when picking up the card
            if (_dragParticles != null)
            {
                _dragParticles.Play();
            }
            
            Debug.Log("Custom Drag Started!");
        }

        protected override void HandleDragEnd(PointerEventData eventData)
        {
            if (_dragParticles != null)
            {
                _dragParticles.Stop();
            }
            
            Debug.Log("Custom Drag Ended!");
        }
    }
}
