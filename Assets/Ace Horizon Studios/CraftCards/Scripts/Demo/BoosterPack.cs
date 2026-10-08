using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Events;
using System.Collections;

namespace CraftCards.Demo
{
    /// <summary>
    /// interactive UI element simulating a physical booster pack opening.
    /// Handles drag physics, tearing threshold, and VFX.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class BoosterPack : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerEnterHandler, IPointerExitHandler
    {
        #region References
        [Header("Visual Parts")]
        [Tooltip("The top part of the pack that the user drags.")]
        [SerializeField] private RectTransform _topPart;

        [Tooltip("The main body of the pack that shakes.")]
        [SerializeField] private RectTransform _bodyPart;

        [Tooltip("Full-screen white overlay for flash effect (Raycast Target must be OFF).")]
        [SerializeField] private Image _flashOverlay;
        #endregion

        #region Settings
        [Header("Physics Settings")]
        [Tooltip("Distance (in pixels) the user must drag to rip the pack.")]
        [SerializeField] private float _ripThreshold = 100f;

        [Tooltip("Intensity of the shaking effect while dragging.")]
        [SerializeField] private float _shakeIntensity = 5f;
        #endregion

        #region VFX
        [Header("Effects")]
        [SerializeField] private ParticleSystem _ripParticles;
        [SerializeField] private AnimationCurve _flashCurve = new AnimationCurve(new Keyframe(0, 0), new Keyframe(0.1f, 1), new Keyframe(0.5f, 0));
        #endregion

        #region Events
        [Header("Events")]
        public UnityEvent OnPackOpened;
        #endregion

        #region Internal State
        private Vector2 _startDragPos;
        private Vector2 _topPartStartPos;
        private bool _isDragging;
        private bool _isOpened;
        private CanvasGroup _canvasGroup;
        #endregion

        private void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            if (_topPart) _topPartStartPos = _topPart.anchoredPosition;
        }

        #region Drag Logic
        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_isOpened) return;
            _isDragging = true;
            _startDragPos = eventData.position;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_isOpened || !_isDragging) return;

            Vector2 currentPos = eventData.position;
            float distance = Vector2.Distance(currentPos, _startDragPos);
            Vector2 direction = (currentPos - _startDragPos).normalized;

            // 1. Move Top Part (Visual Feedback)
            if (_topPart)
            {
                // Clamp movement to create "resistance" feel
                float visualOffset = Mathf.Clamp(distance, 0, _ripThreshold + 20);
                _topPart.anchoredPosition = _topPartStartPos + (direction * visualOffset);
            }

            // 2. Shake Body Part (Tension)
            if (_bodyPart)
            {
                float shake = (distance / _ripThreshold) * _shakeIntensity;
                _bodyPart.anchoredPosition = new Vector2(Random.Range(-shake, shake), Random.Range(-shake, shake));
            }

            // 3. Check Threshold
            if (distance >= _ripThreshold)
            {
                RipPack();
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            _isDragging = false;
            if (!_isOpened)
            {
                // Snap back if failed to rip
                ResetParts();
            }
        }
        #endregion

        #region Logic & VFX
        private void RipPack()
        {
            _isOpened = true;
            _isDragging = false;

            OnPackOpened?.Invoke();

            if (_ripParticles) _ripParticles.Play();

            StartCoroutine(FlashRoutine());
            StartCoroutine(FadeOutPack());
        }

        private void ResetParts()
        {
            if (_topPart) _topPart.anchoredPosition = _topPartStartPos;
            if (_bodyPart) _bodyPart.anchoredPosition = Vector2.zero;
        }

        private IEnumerator FlashRoutine()
        {
            if (!_flashOverlay) yield break;

            float elapsed = 0;
            while (elapsed < 0.5f)
            {
                elapsed += Time.deltaTime;
                float alpha = _flashCurve.Evaluate(elapsed / 0.5f);
                var col = _flashOverlay.color;
                col.a = alpha;
                _flashOverlay.color = col;
                yield return null;
            }
        }

        private IEnumerator FadeOutPack()
        {
            float startAlpha = _canvasGroup.alpha;
            float t = 0;
            while (t < 1f)
            {
                t += Time.deltaTime * 2f;
                _canvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, t);
                yield return null;
            }
            gameObject.SetActive(false);
        }
        #endregion

        #region Pointer Interaction
        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!_isOpened) transform.localScale = Vector3.one * 1.05f;
        }
        public void OnPointerExit(PointerEventData eventData)
        {
            if (!_isOpened) transform.localScale = Vector3.one;
        }
        #endregion
    }
}