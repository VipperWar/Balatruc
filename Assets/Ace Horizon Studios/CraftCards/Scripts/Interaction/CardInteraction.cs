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
        public bool UseHandLayoutPosition { get; set; } = true;
        public bool IsHoverable { get; set; } = true;
        public bool IsInDropZoneStack { get; private set; }
        public bool IsUpsideDownInZone { get; set; }
        public float MovementDelay { get; set; }

        public Vector3 TargetZoneLocalPosition { get; set; }
        public Quaternion TargetZoneLocalRotation { get; set; } = Quaternion.identity;
        public Vector3 TargetZoneLocalScale { get; set; } = Vector3.one;

        public bool IsDraggable
        {
            get => _isDraggable;
            set => _isDraggable = value;
        }

        public bool IsClickable
        {
            get => _isClickable;
            set => _isClickable = value;
        }

        public int BaseSortingOrder
        {
            get => _baseSortingOrder;
            set
            {
                _baseSortingOrder = value;
                if (_myCanvas == null) _myCanvas = GetComponent<Canvas>();
                if (_myCanvas != null && !IsDragging && !IsHovering)
                    _myCanvas.sortingOrder = _baseSortingOrder;
            }
        }

        public int HoverSortingOrder
        {
            get => _hoverSortingOrder;
            set
            {
                _hoverSortingOrder = value;
                if (_myCanvas == null) _myCanvas = GetComponent<Canvas>();
                if (_myCanvas != null && !IsDragging && IsHovering)
                    _myCanvas.sortingOrder = _hoverSortingOrder;
            }
        }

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
        private int _baseSortingOrder = 20;
        private int _hoverSortingOrder = 30;
        private float _currentVisualZAngle = 0f;

        private bool _isAnimatingSelection = false;
        private bool _isInDropZone = false;

        protected Coroutine _exitRoutine;

        protected Vector3 _dragOffset;
        protected Plane _dragPlane;
        protected Vector2 _currentPointerPosition;
        protected float _pointerDeltaX;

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

            if (MovementDelay > 0f)
            {
                MovementDelay -= Mathf.Min(Time.deltaTime, 0.033f);
                return;
            }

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

            if (_canvasGroup == null) _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup != null)
                _canvasGroup.blocksRaycasts = false;

            if (_myCanvas == null) _myCanvas = GetComponent<Canvas>();
            if (_myCanvas != null)
                _myCanvas.overrideSorting = false;

            if (_exitRoutine != null)
            {
                StopCoroutine(_exitRoutine);
                _exitRoutine = null;
            }

            if (_moveTarget != null && _moveTarget != transform)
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

        /// <summary>
        /// Configures the card so it stays fixed in its UI layout container (no hand layout movement,
        /// no dragging, no click action), while keeping the hover elevation/scale animation active.
        /// </summary>
        public void ConfigureAsPassiveHoverCard()
        {
            IsPlaced = false;
            IsLocked = false;
            IsDragging = false;
            IsHovering = false;
            UseHandLayoutPosition = false;
            IsInDropZoneStack = false;
            IsHoverable = true;
            SkipSpawnAnimation = true;
            _handManager = null;

            _isDraggable = false;
            _isClickable = false;

            if (_targetingArrow != null) _targetingArrow.HideArrow();

            if (_canvasGroup == null) _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 1f;
                _canvasGroup.blocksRaycasts = true;
            }

            if (_myCanvas == null) _myCanvas = GetComponent<Canvas>();
            if (_myCanvas != null)
            {
                _myCanvas.overrideSorting = true;
                _myCanvas.sortingOrder = _baseSortingOrder;
            }

            if (_visualTarget != null)
            {
                _moveTarget = _visualTarget;
                if (_baseScale == Vector3.zero)
                    _baseScale = Vector3.one;
                _visualTarget.localPosition = Vector3.zero;
                _visualTarget.localRotation = Quaternion.identity;
                _visualTarget.localScale = _baseScale;
            }
        }

        /// <summary>
        /// Places the card into a DropZone stack so it smoothly falls into its target local transform,
        /// disables dragging and clicking, and enables hover only if it is the top-most card in the zone.
        /// </summary>
        public void PlaceInDropZoneStack(
            Vector3 localPos,
            Quaternion localRot,
            Vector3 localScale,
            bool isTopCard,
            int sortingOrder,
            bool upsideDown = false)
        {
            if (_handManager != null)
            {
                _handManager.IsAnyCardDragging = false;
                _handManager = null;
            }

            IsPlaced = false;
            IsLocked = false;
            IsDragging = false;
            IsHovering = false;
            _isInDropZone = false;
            UseHandLayoutPosition = false;
            IsInDropZoneStack = true;
            IsUpsideDownInZone = upsideDown;
            SkipSpawnAnimation = true;

            _isDraggable = false;
            _isClickable = false;

            TargetZoneLocalPosition = localPos;
            TargetZoneLocalRotation = localRot;
            TargetZoneLocalScale = localScale;

            _currentVisualZAngle = upsideDown ? 180f : 0f;
            if (_visualTarget == null) _visualTarget = transform.Find("Visuals");
            if (_visualTarget != null)
            {
                _moveTarget = _visualTarget;
                if (_baseScale == Vector3.zero) _baseScale = Vector3.one;
                _visualTarget.localPosition = Vector3.zero;
                _visualTarget.localRotation = Quaternion.Euler(0f, 0f, _currentVisualZAngle);
                _visualTarget.localScale = _baseScale;
            }

            if (_targetingArrow != null) _targetingArrow.HideArrow();

            if (_exitRoutine != null)
            {
                StopCoroutine(_exitRoutine);
                _exitRoutine = null;
            }

            Transform shadow = _visualTarget != null
                ? _visualTarget.Find("Shadow")
                : transform.Find("Visuals/Shadow");
            if (shadow != null)
            {
                if (shadow.TryGetComponent<RectTransform>(out var shadowRect))
                    shadowRect.anchoredPosition = new Vector2(2f, -2f);
                if (shadow.TryGetComponent<Image>(out var shadowImg))
                    shadowImg.color = new Color(0f, 0f, 0f, 0.85f);
            }

            SetZoneStackState(isTopCard, sortingOrder);
        }

        /// <summary>
        /// Updates whether this card is the top-most card in a DropZone stack (only the top card can hover).
        /// </summary>
        public void SetZoneStackState(bool isTopCard, int sortingOrder)
        {
            IsHoverable = isTopCard;
            _baseSortingOrder = sortingOrder;
            _hoverSortingOrder = sortingOrder;

            if (!isTopCard)
            {
                if (_exitRoutine != null)
                {
                    StopCoroutine(_exitRoutine);
                    _exitRoutine = null;
                }

                IsHovering = false;
                _currentVisualZAngle = IsUpsideDownInZone ? 180f : 0f;
                if (_visualTarget != null)
                {
                    _visualTarget.localPosition = Vector3.zero;
                    _visualTarget.localRotation = Quaternion.Euler(0f, 0f, _currentVisualZAngle);
                    _visualTarget.localScale = _baseScale != Vector3.zero ? _baseScale : Vector3.one;
                }
            }

            if (_myCanvas == null) _myCanvas = GetComponent<Canvas>();
            if (_myCanvas != null)
            {
                _myCanvas.overrideSorting = true;
                _myCanvas.sortingOrder = sortingOrder;
            }

            if (_canvasGroup == null) _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 1f;
                _canvasGroup.blocksRaycasts = isTopCard;
            }

            var raycaster = GetComponent<GraphicRaycaster>();
            if (raycaster != null)
            {
                raycaster.enabled = isTopCard;
            }
        }

        /// <summary>
        /// Immediately snaps the card and its visual target to the calculated hand position and rotation.
        /// </summary>
        public void SnapToHandTarget()
        {
            MovementDelay = 0f;
            transform.position = TargetHandPosition;
            transform.rotation = TargetHandRotation;

            if (_visualTarget != null)
            {
                _visualTarget.localPosition = Vector3.zero;
                _visualTarget.localRotation = Quaternion.identity;
                if (_baseScale != Vector3.zero)
                    _visualTarget.localScale = _baseScale;
            }
        }

        // ---------------------------------------------------------------
        // PHYSICS
        // ---------------------------------------------------------------

        private void ProcessMovement()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.033f);

            if (!UseHandLayoutPosition)
            {
                if (IsInDropZoneStack)
                {
                    if (Vector3.Distance(transform.localPosition, TargetZoneLocalPosition) > 0.01f)
                        transform.localPosition = Vector3.Lerp(
                            transform.localPosition,
                            TargetZoneLocalPosition,
                            dt * _moveSettings.moveSpeed);
                    else
                        transform.localPosition = TargetZoneLocalPosition;
                }

                if (_visualTarget != null)
                {
                    if (_moveTarget == null) _moveTarget = _visualTarget;
                    Vector3 hoverLocalPos = (IsHovering && IsHoverable)
                        ? Vector3.up * _moveSettings.hoverYOffset
                        : Vector3.zero;

                    _moveTarget.localPosition = Vector3.Lerp(
                        _moveTarget.localPosition,
                        hoverLocalPos,
                        dt * _moveSettings.moveSpeed);
                }
                return;
            }

            if (_visualTarget != null && !IsDragging)
            {
                if (Vector3.Distance(transform.position, TargetHandPosition) > 0.01f)
                    transform.position = Vector3.Lerp(
                        transform.position,
                        TargetHandPosition,
                        dt * _moveSettings.moveSpeed);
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
                        dt * 10f);

                    transform.position = Vector3.Lerp(
                        transform.position,
                        finalTargetPos,
                        dt * _moveSettings.moveSpeed * 2f);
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
                    dt * _moveSettings.moveSpeed);
            }
            else
            {
                if (Vector3.Distance(transform.position, finalTargetPos) > 0.01f)
                    transform.position = Vector3.Lerp(
                        transform.position,
                        finalTargetPos,
                        dt * _moveSettings.moveSpeed);
                else
                    transform.position = finalTargetPos;
            }
        }

        private void ProcessRotation()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.033f);

            if (!UseHandLayoutPosition)
            {
                if (IsInDropZoneStack)
                {
                    transform.localRotation = Quaternion.Slerp(
                        transform.localRotation,
                        TargetZoneLocalRotation,
                        dt * _moveSettings.rotationSpeed);
                }

                if (_moveTarget != null)
                {
                    float targetZAngle = (IsUpsideDownInZone && !(IsHovering && IsHoverable))
                        ? 180f
                        : 0f;
                    _currentVisualZAngle = Mathf.Lerp(
                        _currentVisualZAngle,
                        targetZAngle,
                        dt * _moveSettings.rotationSpeed);
                    _moveTarget.localRotation = Quaternion.Euler(0f, 0f, _currentVisualZAngle);
                }
                return;
            }

            Quaternion targetRot = TargetHandRotation;

            if (IsDragging)
            {
                if (_isInDropZone)
                    targetRot = Quaternion.identity;
                else
                {
                    float tilt = Mathf.Clamp(
                        (_pointerDeltaX * 0.1f) * _moveSettings.tiltIntensity,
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
                dt * _moveSettings.rotationSpeed);

            if (_visualTarget != null && !IsDragging && !IsHovering)
            {
                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    targetRot,
                    dt * _moveSettings.rotationSpeed);

                _moveTarget.localRotation = Quaternion.identity;
            }
        }

        private void ProcessScale()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.033f);

            if (IsInDropZoneStack)
            {
                transform.localScale = Vector3.Lerp(
                    transform.localScale,
                    TargetZoneLocalScale,
                    dt * _moveSettings.moveSpeed);
            }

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
            else if (IsHovering && IsHoverable)
            {
                targetScale = _baseScale * _moveSettings.hoverScale;
            }

            _moveTarget.localScale = Vector3.Lerp(
                _moveTarget.localScale,
                targetScale,
                dt * 10f);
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
            if (!IsHoverable || IsDragging || IsLocked || IsPlaced) return;
            if (eventData != null && eventData.dragging) return;
            if (_exitRoutine != null) StopCoroutine(_exitRoutine);

            if (_handManager == null && UseHandLayoutPosition)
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
            if (eventData != null && eventData.button != PointerEventData.InputButton.Left) return;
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
            if (eventData != null && eventData.button != PointerEventData.InputButton.Left) return;
            _currentPointerPosition = eventData.position;
            _pointerDeltaX = eventData.delta.x;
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
            if (eventData != null && eventData.button != PointerEventData.InputButton.Left) return;
            bool wasInDropZone = _isInDropZone;

            IsDragging = false;
            _isInDropZone = false;
            
            if (_targetingArrow != null) _targetingArrow.HideArrow();

            if (_handManager != null)
                _handManager.IsAnyCardDragging = false;

            if (!_isDraggable || IsInDropZoneStack || IsPlaced)
            {
                HandleDragEnd(eventData);
                return;
            }

            if (!wasInDropZone && !IsPlaced)
            {
                if (_myCanvas) _myCanvas.sortingOrder = _baseSortingOrder;
            }

            if (_canvasGroup != null)
                _canvasGroup.blocksRaycasts = true;
        
            HandleDragEnd(eventData);
        }

        /// <summary>
        /// Override this hook to inject custom logic when the card stops being dragged.
        /// </summary>
        protected virtual void HandleDragEnd(PointerEventData eventData) { }

        public virtual void OnPointerClick(PointerEventData eventData)
        {
            if (eventData != null && eventData.button != PointerEventData.InputButton.Left) return;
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
            IsHovering = active && IsHoverable;

            if (_myCanvas != null && !IsDragging)
            {
                _myCanvas.sortingOrder = IsHovering ? _hoverSortingOrder : _baseSortingOrder;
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
            if (EventSystem.current == null) return;

            var pointerData = new PointerEventData(EventSystem.current)
            {
                position = _currentPointerPosition
            };

            var results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointerData, results);

            foreach (var result in results)
            {
                if (result.gameObject == gameObject) continue;
                if (result.gameObject.GetComponentInParent<DropZone>() != null)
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