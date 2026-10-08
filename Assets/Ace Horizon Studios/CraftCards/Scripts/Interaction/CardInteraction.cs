using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

namespace CraftCards
{
    [RequireComponent(typeof(CardRenderer), typeof(Canvas), typeof(GraphicRaycaster))]
    [RequireComponent(typeof(CanvasGroup))]

    /// <summary>
    /// Handles drag, hover, and click physics.
    /// </summary>
    public class CardInteraction : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler,
        IBeginDragHandler, IDragHandler, IEndDragHandler,
        IPointerClickHandler
    {
        [System.Serializable]
        public class MovementSettings
        {
            [Header("Hover Behavior")]
            [Range(1f, 1.5f)] public float hoverScale = 1.2f;
            [Range(0f, 150f)] public float hoverYOffset = 50f;

            [Header("Physics")]
            [Range(5f, 50f)] public float moveSpeed = 15f;
            [Range(5f, 50f)] public float rotationSpeed = 15f;
            [Range(0f, 45f)] public float tiltIntensity = 20f;

            [Header("Anti-Flicker")]
            [Range(0.02f, 0.3f)]
            public float hoverExitDebounce = 0.05f;
        }

        [System.Serializable]
        public class JuiceSettings
        {
            [Header("Spawn Animation")]
            public AnimationCurve spawnScaleCurve = new AnimationCurve(
                new Keyframe(0, 0),
                new Keyframe(0.8f, 1.1f),
                new Keyframe(1, 1));

            public float spawnRotationShake = 15f;
            public float spawnDuration = 0.4f;

            [Header("Interaction Feedback")]
            public float zoneHoverScale = 1.1f;
            public float zonePulseSpeed = 10f;

            [Header("Selection Animation")]
            public AnimationCurve selectScaleCurve =
                AnimationCurve.Linear(0, 1, 1, 1.3f);
            public AnimationCurve selectAlphaCurve =
                AnimationCurve.Linear(0, 1, 1, 0);
            public float selectDuration = 0.3f;

            [Header("Locked State")]
            [Range(0.1f, 1f)] public float lockedAlpha = 0.5f;
        }

        [Header("Architecture")]
        [SerializeField] protected Transform _visualTarget;

        [Header("Permissions")]
        [SerializeField] protected bool _isDraggable = true;
        [SerializeField] protected bool _isClickable = true;

        [Header("Configuration")]
        [SerializeField] protected MovementSettings _moveSettings;
        [SerializeField] protected JuiceSettings _juiceSettings;

        [Header("Events")]
        public UnityEvent<CardInteraction> OnCardClicked;

        public bool IsDragging { get; private set; }
        public bool IsHovering { get; private set; }
        public bool IsLocked { get; private set; }
        public bool IsPlaced { get; private set; }
        public bool SkipSpawnAnimation { get; set; }

        public Vector3 TargetHandPosition { get; set; }
        public Quaternion TargetHandRotation { get; set; }
        public MovementSettings MoveSettings => _moveSettings;

        protected Canvas _rootCanvas;
        protected Canvas _myCanvas;
        protected CanvasGroup _canvasGroup;
        protected HandManager _handManager;
        protected HoloEffect _holoEffect;
        protected TargetingArrow _targetingArrow;

        protected Transform _moveTarget;
        protected Vector3 _baseScale;
        private int _baseSortingOrder = 5;

        private bool _isAnimatingSelection = false;
        private bool _isInDropZone = false;

        protected Coroutine _exitRoutine;

        protected Vector3 _dragOffset;
        protected Plane _dragPlane;
        protected Vector2 _currentPointerPosition;

        /// <summary>
        /// Called by Unity when the script instance is being loaded.
        /// If you override this method in a subclass, you must call base.Awake()
        /// to ensure core component references are cached correctly.
        /// </summary>
        protected virtual void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            _holoEffect = GetComponentInChildren<HoloEffect>();
            _myCanvas = GetComponent<Canvas>();
            _targetingArrow = GetComponent<TargetingArrow>();
            var rootCanvasObj = GetComponentInParent<Canvas>();
            if (rootCanvasObj != null)
                _rootCanvas = rootCanvasObj.rootCanvas;

            _handManager = GetComponentInParent<HandManager>();

            if (_visualTarget != null)
            {
                _moveTarget = _visualTarget;
                _baseScale = _visualTarget.localScale;
            }
            else
            {
                _moveTarget = transform;
                _baseScale = transform.localScale;
            }

            if (_myCanvas != null)
            {
                _myCanvas.overrideSorting = true;
                _myCanvas.sortingOrder = _baseSortingOrder;
            }
        }

        /// <summary>
        /// Called by Unity before the first frame update.
        /// If you override this method in a subclass, you must call base.Start()
        /// to ensure the spawn animation routines execute.
        /// </summary>
        protected virtual void Start()
        {
            if (!SkipSpawnAnimation)
                StartCoroutine(SpawnRoutine());
            else
            {
                _moveTarget.localScale = _baseScale;
                _moveTarget.localRotation = Quaternion.identity;
            }
        }

        /// <summary>
        /// Called by Unity every frame.
        /// If you override this method in a subclass, you must call base.Update()
        /// to preserve core movement physics and rotation logic.
        /// </summary>
        protected virtual void Update()
        {
            if (_isAnimatingSelection) return;
            if (IsPlaced) return;

            ProcessMovement();
            ProcessRotation();
            ProcessScale();
        }

        // ---------------------------------------------------------------
        // PUBLIC API
        // ---------------------------------------------------------------

        public void SetLocked(bool locked)
        {
            IsLocked = locked;
            _isDraggable = !locked;
            _isClickable = !locked;

            if (_canvasGroup != null)
                _canvasGroup.alpha = locked ? _juiceSettings.lockedAlpha : 1f;
        }

        /// <summary>
        /// Called by DropZone after a successful drop.
        /// Stops all movement physics and disables interaction permanently.
        /// </summary>
        public void PlaceInZone()
        {
            IsPlaced = true;
            IsDragging = false;
            IsHovering = false;
            _handManager = null;

            _isDraggable = false;
            _isClickable = false;
            
            if (_targetingArrow != null) _targetingArrow.HideArrow();

            _canvasGroup.blocksRaycasts = false;

            if (_myCanvas != null)
                _myCanvas.overrideSorting = false;

            if (_exitRoutine != null)
            {
                StopCoroutine(_exitRoutine);
                _exitRoutine = null;
            }

            if (_moveTarget != transform)
            {
                _moveTarget.localPosition = Vector3.zero;
                _moveTarget.localRotation = Quaternion.identity;
                _moveTarget.localScale = _baseScale;
            }
        }

        public void ClearHandManagerReference()
        {
            _handManager = null;
        }

        // ---------------------------------------------------------------
        // PHYSICS
        // ---------------------------------------------------------------

        private void ProcessMovement()
        {
            if (_visualTarget != null && !IsDragging)
            {
                if (Vector3.Distance(transform.position, TargetHandPosition) > 0.01f)
                    transform.position = Vector3.Lerp(
                        transform.position,
                        TargetHandPosition,
                        Time.deltaTime * _moveSettings.moveSpeed);
                else
                    transform.position = TargetHandPosition;
            }

            Vector3 targetLocalPos = Vector3.zero;
            Vector3 finalTargetPos = TargetHandPosition;

            if (IsDragging)
            {
                var renderer = GetComponent<CardRenderer>();
                bool isTargeting = renderer != null && renderer.Data != null && renderer.Data.requiresTarget;

                if (isTargeting)
                {
                    finalTargetPos = TargetHandPosition + Vector3.up * 40f; // Lock slightly above hand
                    if (_targetingArrow != null) _targetingArrow.DrawArrow(finalTargetPos, GetWorldPointerPosition());
                }
                else
                {
                    finalTargetPos = GetWorldPointerPosition() + _dragOffset;
                }

                if (_visualTarget != null)
                {
                    _moveTarget.localPosition = Vector3.Lerp(
                        _moveTarget.localPosition,
                        Vector3.zero,
                        Time.deltaTime * 10f);

                    transform.position = Vector3.Lerp(
                        transform.position,
                        finalTargetPos,
                        Time.deltaTime * _moveSettings.moveSpeed * 2f);
                    return;
                }
            }
            else if (IsHovering && _visualTarget != null)
            {
                targetLocalPos = Vector3.up * _moveSettings.hoverYOffset;
            }
            else if (IsHovering)
            {
                finalTargetPos = TargetHandPosition +
                                 (transform.up * _moveSettings.hoverYOffset);
            }

            if (_visualTarget != null)
            {
                _moveTarget.localPosition = Vector3.Lerp(
                    _moveTarget.localPosition,
                    targetLocalPos,
                    Time.deltaTime * _moveSettings.moveSpeed);
            }
            else
            {
                if (Vector3.Distance(transform.position, finalTargetPos) > 0.01f)
                    transform.position = Vector3.Lerp(
                        transform.position,
                        finalTargetPos,
                        Time.deltaTime * _moveSettings.moveSpeed);
                else
                    transform.position = finalTargetPos;
            }
        }

        private void ProcessRotation()
        {
            Quaternion targetRot = TargetHandRotation;

            if (IsDragging)
            {
                if (_isInDropZone)
                    targetRot = Quaternion.identity;
                else
                {
                    float tilt = Mathf.Clamp(
                        Input.GetAxis("Mouse X") * _moveSettings.tiltIntensity,
                        -45f, 45f);
                    targetRot = Quaternion.AngleAxis(-tilt, Vector3.forward);
                }
            }
            else if (IsHovering)
            {
                targetRot = Quaternion.identity;
            }

            _moveTarget.rotation = Quaternion.Slerp(
                _moveTarget.rotation,
                targetRot,
                Time.deltaTime * _moveSettings.rotationSpeed);

            if (_visualTarget != null && !IsDragging && !IsHovering)
            {
                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    targetRot,
                    Time.deltaTime * _moveSettings.rotationSpeed);

                _moveTarget.localRotation = Quaternion.identity;
            }
        }

        private void ProcessScale()
        {
            Vector3 targetScale = _baseScale;

            if (IsDragging)
            {
                if (_isInDropZone)
                {
                    float pulse = Mathf.PingPong(
                        Time.time * _juiceSettings.zonePulseSpeed, 0.1f);
                    targetScale = _baseScale * (_juiceSettings.zoneHoverScale + pulse);
                }
                else
                {
                    targetScale = _baseScale * _moveSettings.hoverScale;
                }
            }
            else if (IsHovering)
            {
                targetScale = _baseScale * _moveSettings.hoverScale;
            }

            _moveTarget.localScale = Vector3.Lerp(
                _moveTarget.localScale,
                targetScale,
                Time.deltaTime * 10f);
        }

        protected Vector3 GetWorldPointerPosition()
        {
            if (_rootCanvas == null) return _currentPointerPosition;

            if (_rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay)
                return _currentPointerPosition;

            Camera cam = _rootCanvas.worldCamera
                ? _rootCanvas.worldCamera
                : Camera.main;

            if (cam == null) return _currentPointerPosition;

            _dragPlane.SetNormalAndPosition(
                _rootCanvas.transform.forward,
                transform.position);

            Ray ray = cam.ScreenPointToRay(_currentPointerPosition);
            if (_dragPlane.Raycast(ray, out float enter))
                return ray.GetPoint(enter);

            return transform.position;
        }

        // ---------------------------------------------------------------
        // INPUT
        // ---------------------------------------------------------------

        public virtual void OnPointerEnter(PointerEventData eventData)
        {
            if (IsDragging || IsLocked || IsPlaced) return;
            if (_exitRoutine != null) StopCoroutine(_exitRoutine);

            if (_handManager == null)
                _handManager = GetComponentInParent<HandManager>();

            if (_handManager != null && _handManager.IsAnyCardDragging) return;

            if (_holoEffect) _holoEffect.SetHoverState(true);

            if (_handManager != null) _handManager.RequestHover(this);
            else SetHoverState(true);
        
            HandleHoverStart(eventData);
        }

        /// <summary>
        /// Override this hook to inject custom logic when the card hover begins.
        /// </summary>
        protected virtual void HandleHoverStart(PointerEventData eventData) { }

        public virtual void OnPointerExit(PointerEventData eventData)
        {
            if (IsDragging) return;
            if (_exitRoutine != null) StopCoroutine(_exitRoutine);
            _exitRoutine = StartCoroutine(ExitRoutine());
        
            HandleHoverExit(eventData);
        }

        /// <summary>
        /// Override this hook to inject custom logic when the card hover ends.
        /// </summary>
        protected virtual void HandleHoverExit(PointerEventData eventData) { }

        private IEnumerator ExitRoutine()
        {
            yield return new WaitForSeconds(_moveSettings.hoverExitDebounce);

            if (!IsDragging)
            {
                if (_holoEffect) _holoEffect.SetHoverState(false);
                if (_handManager != null) _handManager.RequestUnhover(this);
                else SetHoverState(false);
            }
        }

        public virtual void OnBeginDrag(PointerEventData eventData)
        {
            _currentPointerPosition = eventData.position;
            if (!_isDraggable || IsLocked || IsPlaced) return;

            IsDragging = true;
            IsHovering = false;

            if (_exitRoutine != null) StopCoroutine(_exitRoutine);

            if (_handManager != null)
            {
                _handManager.IsAnyCardDragging = true;
                _handManager.RequestUnhover(this);
            }

            if (_myCanvas) _myCanvas.sortingOrder = 100;
            _canvasGroup.blocksRaycasts = false;

            _dragOffset = transform.position - GetWorldPointerPosition();
        
            HandleDragStart(eventData);
        }

        /// <summary>
        /// Override this hook to inject custom logic when the card begins being dragged
        /// (e.g., spawning custom particles or playing a specific sound).
        /// </summary>
        protected virtual void HandleDragStart(PointerEventData eventData) { }

        public virtual void OnDrag(PointerEventData eventData)
        {
            _currentPointerPosition = eventData.position;
            if (_isDraggable && !IsLocked && !IsPlaced)
                CheckDropZoneHover();
        
            HandleDrag(eventData);
        }

        /// <summary>
        /// Override this hook to inject custom logic while the card is being dragged.
        /// </summary>
        protected virtual void HandleDrag(PointerEventData eventData) { }

        public virtual void OnEndDrag(PointerEventData eventData)
        {
            if (!_isDraggable) return;

            bool wasInDropZone = _isInDropZone;

            IsDragging = false;
            _isInDropZone = false;
            
            if (_targetingArrow != null) _targetingArrow.HideArrow();

            if (_handManager != null)
                _handManager.IsAnyCardDragging = false;

            if (!wasInDropZone && !IsPlaced)
            {
                if (_myCanvas) _myCanvas.sortingOrder = _baseSortingOrder;
            }

            _canvasGroup.blocksRaycasts = true;
        
            HandleDragEnd(eventData);
        }

        /// <summary>
        /// Override this hook to inject custom logic when the card stops being dragged.
        /// </summary>
        protected virtual void HandleDragEnd(PointerEventData eventData) { }

        public virtual void OnPointerClick(PointerEventData eventData)
        {
            if (_isClickable && !IsDragging && !IsLocked && !IsPlaced)
                TriggerSelectionEffect();
        
            HandlePointerClick(eventData);
        }

        /// <summary>
        /// Override this hook to inject custom logic when the card is clicked.
        /// </summary>
        protected virtual void HandlePointerClick(PointerEventData eventData) { }

        // ---------------------------------------------------------------
        // HELPERS
        // ---------------------------------------------------------------

        public void SetHoverState(bool active)
        {
            IsHovering = active;

            if (_myCanvas != null && !IsDragging)
            {
                _myCanvas.sortingOrder = active ? 10 : _baseSortingOrder;
            }
        }

        public void ResetVisualState()
        {
            IsHovering = false;
            IsDragging = false;

            if (_myCanvas) _myCanvas.sortingOrder = _baseSortingOrder;

            if (_moveTarget != transform)
                _moveTarget.localPosition = Vector3.zero;

            _moveTarget.localScale = _baseScale;
        }

        private void CheckDropZoneHover()
        {
            _isInDropZone = false;

            var pointerData = new PointerEventData(EventSystem.current)
            {
                position = Input.mousePosition
            };

            var results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointerData, results);

            foreach (var result in results)
            {
                if (result.gameObject == gameObject) continue;
                if (result.gameObject.GetComponent<DropZone>() != null)
                {
                    _isInDropZone = true;
                    break;
                }
            }
        }

        public void TriggerSelectionEffect()
        {
            if (_isAnimatingSelection) return;
            StartCoroutine(SelectionRoutine());
        }

        private IEnumerator SelectionRoutine()
        {
            _isAnimatingSelection = true;
            IsDragging = false;
            IsHovering = false;

            if (_myCanvas) _myCanvas.sortingOrder = 999;

            float elapsed = 0f;
            Vector3 startScale = _moveTarget.localScale;
            Quaternion startRot = _moveTarget.rotation;

            while (elapsed < _juiceSettings.selectDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / _juiceSettings.selectDuration;

                _moveTarget.localScale = startScale *
                    _juiceSettings.selectScaleCurve.Evaluate(t);
                _canvasGroup.alpha =
                    _juiceSettings.selectAlphaCurve.Evaluate(t);
                _moveTarget.rotation =
                    Quaternion.Lerp(startRot, Quaternion.identity, t * 5f);

                yield return null;
            }

            OnCardClicked?.Invoke(this);
        }

        private IEnumerator SpawnRoutine()
        {
            float elapsed = 0f;
            _moveTarget.localScale = Vector3.zero;

            Quaternion randomRot = Quaternion.Euler(
                0, 0,
                Random.Range(
                    -_juiceSettings.spawnRotationShake,
                    _juiceSettings.spawnRotationShake));

            _moveTarget.localRotation = randomRot;

            while (elapsed < _juiceSettings.spawnDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / _juiceSettings.spawnDuration;

                _moveTarget.localScale =
                    _baseScale * _juiceSettings.spawnScaleCurve.Evaluate(t);
                _moveTarget.localRotation =
                    Quaternion.Lerp(randomRot, Quaternion.identity, t);

                yield return null;
            }

            _moveTarget.localScale = _baseScale;
            _moveTarget.localRotation = Quaternion.identity;
        }
    }
}