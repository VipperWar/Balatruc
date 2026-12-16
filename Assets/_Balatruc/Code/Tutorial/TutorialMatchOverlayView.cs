using System;
using System.Collections;
using Balatruc.Presentation.Audio;
using Balatruc.Presentation.Hud;
using CraftCards;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace Balatruc.Tutorial
{
    /// <summary>
    /// Capa visual del tutorial de partida guionizada:
    /// - Velo oscuro con foco interactivo (4 paneles alrededor del objetivo para dejar pasar raycasts).
    /// - Marco luminoso dorado y flecha animada apuntando al elemento objetivo (carta, botón o panel).
    /// - Bocadillo de texto de la Abuela (rival) situado en la parte superior central con cola hacia arriba.
    /// - Botón discreto para saltar el tutorial.
    /// Se dibuja en sortingOrder = 400 (por debajo de CardTooltipView = 500) para no oscurecer las fichas de carta.
    /// Recibe claves de la tabla UI sin el prefijo <see cref="KeyPrefix"/>, no textos: así el bocadillo abierto también cambia
    /// si se cambia de idioma en Opciones.
    /// </summary>
    public sealed class TutorialMatchOverlayView : MonoBehaviour
    {
        public enum DimMode
        {
            None,
            FullScreen,
            FocusTarget
        }

        public const string KeyPrefix = "tutorial.match.";

        private const int OverlaySortingOrder = 400;
        private const float TypewriterCharsPerSecond = 62f;

        // Paleta del Design System de Balatruc (coherente con CardTooltipView)
        private static readonly Color ColorTinta = new Color32(0x03, 0x20, 0x27, 0xFF);
        private static readonly Color ColorTintaSuave = new Color32(0x22, 0x30, 0x35, 0xFF);
        private static readonly Color ColorMarfil = new Color32(0xFF, 0xF8, 0xEC, 0xFF);
        private static readonly Color ColorCrema = new Color32(0xFB, 0xEB, 0xC9, 0xFF);
        private static readonly Color ColorOro = new Color32(0xF9, 0xAC, 0x13, 0xFF);
        private static readonly Color ColorOroClaro = new Color32(0xFF, 0xDF, 0x7A, 0xFF);
        private static readonly Color ColorMadera = new Color32(0x5A, 0x3E, 0x1D, 0xFF);
        private static readonly Color ColorVelo = new Color(0.01f, 0.04f, 0.08f, 0.54f);
        private static readonly Color ColorVeloArrastre = new Color(0.01f, 0.04f, 0.08f, 0.30f);

        private static Sprite _arrowSpriteCache;
        private static Sprite _triangleUpSpriteCache;
        private static Sprite _frameSpriteCache;

        private Canvas _canvas;
        private RectTransform _canvasRect;

        // 4 paneles de oscurecimiento (cutout real)
        private Image _dimTop;
        private Image _dimBottom;
        private Image _dimLeft;
        private Image _dimRight;
        private Image _dimFull;

        // Marco dorado y flecha animada
        private RectTransform _highlightFrameRect;
        private Image _highlightFrameImage;
        private RectTransform _arrowRect;
        private Image _arrowImage;

        // Bocadillo de la Abuela
        private RectTransform _bubbleRoot;
        private RectTransform _bubbleTailRect;
        private TextMeshProUGUI _speakerLabel;
        private TextMeshProUGUI _dialogueText;
        private Button _bubbleAdvanceButton;
        private Button _continueButton;
        private TextMeshProUGUI _continueButtonText;
        private Button _secondaryChoiceButton;
        private TextMeshProUGUI _secondaryChoiceButtonText;
        private GameObject _hintPillObj;
        private TextMeshProUGUI _hintPillText;

        // Estado de foco actual
        private DimMode _dimMode = DimMode.None;
        private RectTransform _focusTarget;
        private RectTransform _dragDropTarget;
        private CardInteraction _trackedDragCard;
        private Vector2 _focusPadding = new Vector2(18f, 18f);
        private bool _showArrow;
        private bool _allowBubbleAdvance;
        private bool _isChoiceMode;
        private int _selectedChoice = -1;
        private bool _isTyping;
        private string _fullDialogueText = string.Empty;
        private string _messageKey, _continueKey, _secondaryKey, _hintKey;
        private Coroutine _typewriterCoroutine;
        private bool _continueClicked;

        private readonly Vector3[] _corners = new Vector3[4];

        public bool IsWaitingForContinue => _allowBubbleAdvance && !_continueClicked;

        private void Awake()
        {
            BuildUi();
        }

        private void OnEnable()
        {
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
            RefreshLabels();
        }

        private void OnDisable() => LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;

        private static string Localize(string key) =>
            string.IsNullOrEmpty(key) ? string.Empty : new LocalizedString("UI", KeyPrefix + key).GetLocalizedString();

        // El bocadillo abierto se enseña entero en el idioma nuevo, sin volver a escribirlo letra a letra.
        private void OnLocaleChanged(Locale locale)
        {
            RefreshLabels();
            if (string.IsNullOrEmpty(_messageKey)) return;
            StopTypewriter();
            _fullDialogueText = Localize(_messageKey);
            if (_dialogueText == null) return;
            _dialogueText.text = _fullDialogueText;
            _dialogueText.maxVisibleCharacters = int.MaxValue;
        }

        private void RefreshLabels()
        {
            if (_speakerLabel != null) _speakerLabel.text = Localize("speaker");
            if (_continueButtonText != null) _continueButtonText.text = Localize(_continueKey);
            if (_secondaryChoiceButtonText != null) _secondaryChoiceButtonText.text = Localize(_secondaryKey);
            if (_hintPillText != null) _hintPillText.text = Localize(_hintKey);
        }

        private void Update()
        {
            if (_bubbleRoot != null && _bubbleRoot.gameObject.activeSelf && !UiLayers.OptionsOpen)
            {
                Keyboard kb = Keyboard.current;
                if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
                {
                    HandleBubbleClick();
                }
            }
        }

        private void LateUpdate()
        {
            UpdateSpotlightAndArrow();
        }

        // ------------------------------------------------------------------
        // API PÚBLICA
        // ------------------------------------------------------------------

        /// <summary>
        /// Muestra un bocadillo de la Abuela esperando que el jugador pulse «Continuar» (o clic/Espacio).
        /// </summary>
        public IEnumerator ShowMessageAndWait(
            string message,
            string continueLabel = "continue",
            RectTransform focusTarget = null,
            bool dimBackground = true,
            bool showArrow = false,
            Vector2? padding = null)
        {
            if (focusTarget != null)
            {
                SetFocus(focusTarget, dimBackground ? DimMode.FocusTarget : DimMode.None, showArrow, padding);
            }
            else
            {
                SetFocus(null, dimBackground ? DimMode.FullScreen : DimMode.None, false);
            }

            ShowBubble(message, waitForContinue: true, continueLabel: continueLabel, actionHint: null);

            _continueClicked = false;
            while (!_continueClicked)
            {
                yield return null;
            }
        }

        /// <summary>
        /// Muestra un bocadillo de la Abuela con dos opciones (0 = botón primario, 1 = botón secundario)
        /// y devuelve la elección mediante <paramref name="onChoice"/>.
        /// </summary>
        public IEnumerator ShowChoiceAndWait(
            string message,
            string primaryLabel,
            string secondaryLabel,
            Action<int> onChoice,
            RectTransform focusTarget = null,
            bool dimBackground = true)
        {
            if (focusTarget != null)
            {
                SetFocus(focusTarget, dimBackground ? DimMode.FocusTarget : DimMode.None, false);
            }
            else
            {
                SetFocus(null, dimBackground ? DimMode.FullScreen : DimMode.None, false);
            }

            _isChoiceMode = true;
            _selectedChoice = -1;
            ShowBubble(message, waitForContinue: false, continueLabel: primaryLabel, actionHint: null);

            if (_continueButton != null)
            {
                _continueButton.gameObject.SetActive(true);
            }

            if (_secondaryChoiceButton != null)
            {
                _secondaryChoiceButton.gameObject.SetActive(true);
                _secondaryKey = secondaryLabel;
                RefreshLabels();
            }

            while (_selectedChoice < 0)
            {
                yield return null;
            }

            int chosen = _selectedChoice;
            _isChoiceMode = false;
            _selectedChoice = -1;
            if (_secondaryChoiceButton != null) _secondaryChoiceButton.gameObject.SetActive(false);

            onChoice?.Invoke(chosen);
        }

        /// <summary>
        /// Muestra un bocadillo de la Abuela mientras el jugador realiza una acción concreta (jugar carta, pulsar botón, abrir tooltip).
        /// No bloquea los raycasts sobre el objetivo enfocado.
        /// </summary>
        public void ShowActionPrompt(
            string message,
            string actionHint,
            RectTransform focusTarget,
            bool showArrow = true,
            Vector2? padding = null,
            CardInteraction draggableCard = null,
            RectTransform dropTargetWhileDragging = null)
        {
            _trackedDragCard = draggableCard;
            _dragDropTarget = dropTargetWhileDragging;
            SetFocus(focusTarget, focusTarget != null ? DimMode.FocusTarget : DimMode.None, showArrow, padding);
            ShowBubble(message, waitForContinue: false, continueLabel: null, actionHint: actionHint);
        }

        /// <summary>
        /// Muestra un bocadillo breve sin bloquear la pantalla ni esperar clic (por ejemplo, mientras la Abuela reacciona en su turno).
        /// </summary>
        public void ShowReactionBubble(string message)
        {
            _trackedDragCard = null;
            _dragDropTarget = null;
            SetFocus(null, DimMode.None, false);
            ShowBubble(message, waitForContinue: false, continueLabel: null, actionHint: null);
        }

        /// <summary>
        /// Oculta el bocadillo, el velo oscuro y la flecha.
        /// </summary>
        public void HideAll()
        {
            StopTypewriter();
            _trackedDragCard = null;
            _dragDropTarget = null;
            _focusTarget = null;
            _dimMode = DimMode.None;
            _showArrow = false;
            _allowBubbleAdvance = false;

            SetDimPanelsActive(false, false);
            if (_highlightFrameRect != null) _highlightFrameRect.gameObject.SetActive(false);
            if (_arrowRect != null) _arrowRect.gameObject.SetActive(false);
            if (_bubbleRoot != null) _bubbleRoot.gameObject.SetActive(false);
        }

        /// <summary>
        /// Oculta solo el velo y la flecha, manteniendo el bocadillo si está abierto.
        /// </summary>
        public void ClearFocus()
        {
            _trackedDragCard = null;
            _dragDropTarget = null;
            _focusTarget = null;
            _dimMode = DimMode.None;
            _showArrow = false;
            SetDimPanelsActive(false, false);
            if (_highlightFrameRect != null) _highlightFrameRect.gameObject.SetActive(false);
            if (_arrowRect != null) _arrowRect.gameObject.SetActive(false);
        }

        private void SetFocus(RectTransform target, DimMode mode, bool showArrow, Vector2? padding = null)
        {
            _focusTarget = target;
            _dimMode = mode;
            _showArrow = showArrow && target != null;
            _focusPadding = padding ?? new Vector2(18f, 18f);

            UpdateSpotlightAndArrow();
        }

        private void ShowBubble(string message, bool waitForContinue, string continueLabel, string actionHint)
        {
            if (_bubbleRoot == null) return;

            _bubbleRoot.gameObject.SetActive(true);
            _allowBubbleAdvance = waitForContinue;
            _continueClicked = false;
            _messageKey = message;
            _fullDialogueText = Localize(message);
            if (!string.IsNullOrEmpty(continueLabel)) _continueKey = continueLabel;
            _hintKey = actionHint;
            RefreshLabels();

            if (_continueButton != null)
            {
                _continueButton.gameObject.SetActive(waitForContinue);
            }

            if (_secondaryChoiceButton != null)
            {
                _secondaryChoiceButton.gameObject.SetActive(false);
            }

            if (_hintPillObj != null)
            {
                bool hasHint = !waitForContinue && !string.IsNullOrWhiteSpace(actionHint);
                _hintPillObj.SetActive(hasHint);
            }

            if (_bubbleAdvanceButton != null)
            {
                _bubbleAdvanceButton.interactable = true;
            }

            StopTypewriter();
            _typewriterCoroutine = StartCoroutine(TypewriterCoroutine(_fullDialogueText));
        }

        private void StopTypewriter()
        {
            if (_typewriterCoroutine != null)
            {
                StopCoroutine(_typewriterCoroutine);
                _typewriterCoroutine = null;
            }
            _isTyping = false;
        }

        private IEnumerator TypewriterCoroutine(string text)
        {
            _isTyping = true;
            if (_dialogueText != null)
            {
                _dialogueText.text = text;
                _dialogueText.maxVisibleCharacters = 0;
            }

            float visible = 0f;
            int total = text.Length;
            while (visible < total)
            {
                visible += Time.unscaledDeltaTime * TypewriterCharsPerSecond;
                if (_dialogueText != null)
                    _dialogueText.maxVisibleCharacters = Mathf.Clamp(Mathf.FloorToInt(visible), 0, total);
                yield return null;
            }

            if (_dialogueText != null)
                _dialogueText.maxVisibleCharacters = int.MaxValue;

            _isTyping = false;
            _typewriterCoroutine = null;
        }

        private void HandleBubbleClick()
        {
            if (_isTyping)
            {
                SfxPlayer.PlayButtonClick();
                StopTypewriter();
                if (_dialogueText != null)
                {
                    _dialogueText.text = _fullDialogueText;
                    _dialogueText.maxVisibleCharacters = int.MaxValue;
                }
                return;
            }

            if (_allowBubbleAdvance)
            {
                SfxPlayer.PlayButtonClick();
                _continueClicked = true;
            }
        }

        private void HandlePrimaryButtonClick()
        {
            if (_isTyping)
            {
                HandleBubbleClick();
                return;
            }

            if (_isChoiceMode)
            {
                SfxPlayer.PlayButtonClick();
                _selectedChoice = 0;
                return;
            }

            if (_allowBubbleAdvance)
            {
                SfxPlayer.PlayButtonClick();
                _continueClicked = true;
            }
        }

        private void HandleSecondaryChoiceClick()
        {
            if (_isTyping)
            {
                HandleBubbleClick();
                return;
            }

            if (_isChoiceMode)
            {
                SfxPlayer.PlayButtonClick();
                _selectedChoice = 1;
            }
        }

        // ------------------------------------------------------------------
        // SPOTLIGHT Y FLECHA EN TIEMPO REAL
        // ------------------------------------------------------------------

        private void UpdateSpotlightAndArrow()
        {
            if (_canvasRect == null) return;

            bool isDraggingTracked = _trackedDragCard != null && _trackedDragCard.IsDragging;
            RectTransform activeTarget = (isDraggingTracked && _dragDropTarget != null)
                ? _dragDropTarget
                : _focusTarget;

            // Posicionar el bocadillo para que nunca tape el foco si el foco está arriba en el centro
            PositionBubbleAvoidingTarget(activeTarget);

            if (_dimMode == DimMode.None)
            {
                SetDimPanelsActive(false, false);
                if (_highlightFrameRect != null) _highlightFrameRect.gameObject.SetActive(false);
                if (_arrowRect != null) _arrowRect.gameObject.SetActive(false);
                return;
            }

            if (_dimMode == DimMode.FullScreen || activeTarget == null || !activeTarget.gameObject.activeInHierarchy)
            {
                SetDimPanelsActive(full: true, cutout: false);
                if (_dimFull != null)
                {
                    _dimFull.color = ColorVelo;
                    _dimFull.raycastTarget = true;
                }
                if (_highlightFrameRect != null) _highlightFrameRect.gameObject.SetActive(false);
                if (_arrowRect != null) _arrowRect.gameObject.SetActive(false);
                return;
            }

            if (!TryGetTargetLocalRect(activeTarget, out Rect holeRect))
            {
                SetDimPanelsActive(false, false);
                if (_highlightFrameRect != null) _highlightFrameRect.gameObject.SetActive(false);
                if (_arrowRect != null) _arrowRect.gameObject.SetActive(false);
                return;
            }

            Vector2 pad = isDraggingTracked ? new Vector2(28f, 28f) : _focusPadding;
            holeRect.xMin -= pad.x;
            holeRect.xMax += pad.x;
            holeRect.yMin -= pad.y;
            holeRect.yMax += pad.y;

            Rect bounds = _canvasRect.rect;
            holeRect.xMin = Mathf.Clamp(holeRect.xMin, bounds.xMin, bounds.xMax);
            holeRect.xMax = Mathf.Clamp(holeRect.xMax, bounds.xMin, bounds.xMax);
            holeRect.yMin = Mathf.Clamp(holeRect.yMin, bounds.yMin, bounds.yMax);
            holeRect.yMax = Mathf.Clamp(holeRect.yMax, bounds.yMin, bounds.yMax);

            SetDimPanelsActive(full: false, cutout: true);

            // Durante el arrastre de una carta, liberamos los raycasts del velo para que DropZone.OnDrop reciba siempre la carta.
            bool blockOutside = !isDraggingTracked;
            Color dimColor = isDraggingTracked ? ColorVeloArrastre : ColorVelo;

            ApplyDimRect(_dimTop, bounds.xMin, holeRect.yMax, bounds.xMax, bounds.yMax, dimColor, blockOutside);
            ApplyDimRect(_dimBottom, bounds.xMin, bounds.yMin, bounds.xMax, holeRect.yMin, dimColor, blockOutside);
            ApplyDimRect(_dimLeft, bounds.xMin, holeRect.yMin, holeRect.xMin, holeRect.yMax, dimColor, blockOutside);
            ApplyDimRect(_dimRight, holeRect.xMax, holeRect.yMin, bounds.xMax, holeRect.yMax, dimColor, blockOutside);

            // Marco dorado pulsante alrededor del foco
            if (_highlightFrameRect != null)
            {
                _highlightFrameRect.gameObject.SetActive(true);
                _highlightFrameRect.anchoredPosition = holeRect.center;
                _highlightFrameRect.sizeDelta = holeRect.size + new Vector2(10f, 10f);

                if (_highlightFrameImage != null)
                {
                    float pulse = 0.78f + 0.22f * Mathf.Sin(Time.unscaledTime * 5f);
                    Color c = Color.Lerp(ColorOro, ColorOroClaro, (pulse - 0.78f) / 0.22f);
                    c.a = pulse;
                    _highlightFrameImage.color = c;
                }
            }

            // Flecha animada apuntando al foco
            if (_arrowRect != null)
            {
                bool show = _showArrow || isDraggingTracked;
                _arrowRect.gameObject.SetActive(show);
                if (show)
                {
                    PositionArrowForHole(holeRect, bounds);
                }
            }
        }

        private void PositionBubbleAvoidingTarget(RectTransform activeTarget)
        {
            if (_bubbleRoot == null || _canvasRect == null) return;

            // Zona segura arriba de la mesa: entre Marcador_Puntuacion_Garbanzos (xMax ≈ -230)
            // y Panel_Info_Partida (xMin ≈ +570), centrada en x = +170 sin tapar nunca los garbanzos de la Abuela.
            const float defaultBubbleX = 170f;
            const float defaultBubbleY = 386f;
            const float minBubbleX = 170f;
            const float maxBubbleX = 170f;

            Vector2 desiredPos = new Vector2(Mathf.Clamp(defaultBubbleX, minBubbleX, maxBubbleX), defaultBubbleY);
            // Cola apuntando hacia arriba sobre el centro de la mesa (Centro_ZonaJuego ≈ +240)
            float tailX = 70f;

            _bubbleRoot.anchoredPosition = Vector2.Lerp(_bubbleRoot.anchoredPosition, desiredPos, Mathf.Clamp01(Time.unscaledDeltaTime * 14f));
            if (_bubbleTailRect != null)
            {
                _bubbleTailRect.anchoredPosition = new Vector2(tailX, _bubbleRoot.sizeDelta.y * 0.5f + 12f);
            }
        }

        private void PositionArrowForHole(Rect hole, Rect bounds)
        {
            float bob = Mathf.Sin(Time.unscaledTime * 5.8f) * 11f;
            const float marginFromHole = 52f;

            // Decidir la mejor dirección según la posición del foco en pantalla
            Vector2 pos;
            float angleDeg; // El sprite base apunta hacia ABAJO (0° = apunta abajo)

            if (hole.center.x > 460f)
            {
                // Paneles y botones de la derecha -> flecha a la izquierda apuntando a la derecha
                pos = new Vector2(hole.xMin - marginFromHole - bob, hole.center.y);
                angleDeg = 90f;
            }
            else if (hole.center.x < -460f)
            {
                // Marcador y Reyes de la izquierda -> flecha a la derecha apuntando a la izquierda
                pos = new Vector2(hole.xMax + marginFromHole + bob, hole.center.y);
                angleDeg = -90f;
            }
            else if (hole.yMax + 110f < bounds.yMax - 220f)
            {
                // Cartas en mano o centro -> flecha encima apuntando hacia abajo
                pos = new Vector2(hole.center.x, hole.yMax + marginFromHole + bob);
                angleDeg = 0f;
            }
            else
            {
                // Elemento muy arriba -> flecha debajo apuntando hacia arriba
                pos = new Vector2(hole.center.x, hole.yMin - marginFromHole - bob);
                angleDeg = 180f;
            }

            pos.x = Mathf.Clamp(pos.x, bounds.xMin + 56f, bounds.xMax - 56f);
            pos.y = Mathf.Clamp(pos.y, bounds.yMin + 56f, bounds.yMax - 56f);

            _arrowRect.anchoredPosition = pos;
            _arrowRect.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
        }

        private bool TryGetTargetLocalRect(RectTransform target, out Rect localRect)
        {
            localRect = default;
            if (target == null || _canvasRect == null) return false;

            Canvas targetCanvas = target.GetComponentInParent<Canvas>();
            Camera cam = null;
            if (targetCanvas != null && targetCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                cam = targetCanvas.worldCamera != null ? targetCanvas.worldCamera : Camera.main;
            }

            target.GetWorldCorners(_corners);

            Vector2 minScreen = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 maxScreen = new Vector2(float.MinValue, float.MinValue);
            for (int i = 0; i < 4; i++)
            {
                Vector2 sp = RectTransformUtility.WorldToScreenPoint(cam, _corners[i]);
                if (sp.x < minScreen.x) minScreen.x = sp.x;
                if (sp.y < minScreen.y) minScreen.y = sp.y;
                if (sp.x > maxScreen.x) maxScreen.x = sp.x;
                if (sp.y > maxScreen.y) maxScreen.y = sp.y;
            }

            if (maxScreen.x <= minScreen.x || maxScreen.y <= minScreen.y)
                return false;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, minScreen, null, out Vector2 minLocal);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, maxScreen, null, out Vector2 maxLocal);

            localRect = Rect.MinMaxRect(minLocal.x, minLocal.y, maxLocal.x, maxLocal.y);
            return true;
        }

        private static void ApplyDimRect(Image img, float xMin, float yMin, float xMax, float yMax, Color color, bool raycast)
        {
            if (img == null) return;
            float w = Mathf.Max(0f, xMax - xMin);
            float h = Mathf.Max(0f, yMax - yMin);
            bool active = w > 0.5f && h > 0.5f;
            img.gameObject.SetActive(active);
            if (!active) return;

            RectTransform rt = img.rectTransform;
            rt.anchoredPosition = new Vector2((xMin + xMax) * 0.5f, (yMin + yMax) * 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            img.color = color;
            img.raycastTarget = raycast;
        }

        private void SetDimPanelsActive(bool full, bool cutout)
        {
            if (_dimFull != null) _dimFull.gameObject.SetActive(full);
            if (_dimTop != null) _dimTop.gameObject.SetActive(cutout);
            if (_dimBottom != null) _dimBottom.gameObject.SetActive(cutout);
            if (_dimLeft != null) _dimLeft.gameObject.SetActive(cutout);
            if (_dimRight != null) _dimRight.gameObject.SetActive(cutout);
        }

        // ------------------------------------------------------------------
        // CONSTRUCCIÓN PROCEDURAL DE LA UI
        // ------------------------------------------------------------------

        private void BuildUi()
        {
            _canvas = gameObject.GetComponent<Canvas>();
            if (_canvas == null) _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = OverlaySortingOrder;

            CanvasScaler scaler = gameObject.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            if (gameObject.GetComponent<GraphicRaycaster>() == null)
                gameObject.AddComponent<GraphicRaycaster>();

            _canvasRect = (RectTransform)transform;

            // 1. Paneles de oscurecimiento
            _dimFull = CreateDimPanel("Dim_FullScreen", stretchFull: true);
            Button dimFullBtn = _dimFull.gameObject.AddComponent<Button>();
            dimFullBtn.transition = Selectable.Transition.None;
            dimFullBtn.onClick.AddListener(HandleBubbleClick);

            _dimTop = CreateDimPanel("Dim_Top", stretchFull: false);
            _dimBottom = CreateDimPanel("Dim_Bottom", stretchFull: false);
            _dimLeft = CreateDimPanel("Dim_Left", stretchFull: false);
            _dimRight = CreateDimPanel("Dim_Right", stretchFull: false);

            // 2. Marco luminoso dorado
            GameObject frameObj = new GameObject("Spotlight_Frame", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            frameObj.transform.SetParent(_canvasRect, false);
            _highlightFrameRect = frameObj.GetComponent<RectTransform>();
            CenterAnchor(_highlightFrameRect);
            _highlightFrameImage = frameObj.GetComponent<Image>();
            _highlightFrameImage.sprite = GetOrCreateFrameSprite();
            _highlightFrameImage.type = Image.Type.Sliced;
            _highlightFrameImage.color = ColorOro;
            _highlightFrameImage.raycastTarget = false;
            frameObj.SetActive(false);

            // 3. Flecha animada
            GameObject arrowObj = new GameObject("Spotlight_Arrow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            arrowObj.transform.SetParent(_canvasRect, false);
            _arrowRect = arrowObj.GetComponent<RectTransform>();
            CenterAnchor(_arrowRect);
            _arrowRect.sizeDelta = new Vector2(76f, 76f);
            _arrowImage = arrowObj.GetComponent<Image>();
            _arrowImage.sprite = GetOrCreateArrowSprite();
            _arrowImage.preserveAspect = true;
            _arrowImage.color = Color.white;
            _arrowImage.raycastTarget = false;
            arrowObj.SetActive(false);

            // 4. Bocadillo de texto de la Abuela
            BuildSpeechBubble();

            HideAll();
        }

        private Image CreateDimPanel(string name, bool stretchFull)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(_canvasRect, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            if (stretchFull)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }
            else
            {
                CenterAnchor(rt);
            }
            rt.localScale = Vector3.one;

            Image img = go.GetComponent<Image>();
            img.color = ColorVelo;
            img.raycastTarget = true;
            go.SetActive(false);
            return img;
        }

        private void BuildSpeechBubble()
        {
            GameObject root = new GameObject("Bocadillo_Abuela", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            root.transform.SetParent(_canvasRect, false);
            _bubbleRoot = root.GetComponent<RectTransform>();
            CenterAnchor(_bubbleRoot);
            _bubbleRoot.anchoredPosition = new Vector2(170f, 386f);
            _bubbleRoot.sizeDelta = new Vector2(740f, 178f);

            Image outerBorder = root.GetComponent<Image>();
            outerBorder.color = ColorTinta;
            outerBorder.raycastTarget = true;

            _bubbleAdvanceButton = root.GetComponent<Button>();
            _bubbleAdvanceButton.transition = Selectable.Transition.None;
            _bubbleAdvanceButton.onClick.AddListener(HandleBubbleClick);

            // Sombra suave detrás del bocadillo
            GameObject shadow = new GameObject("Shadow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            shadow.transform.SetParent(_bubbleRoot, false);
            shadow.transform.SetAsFirstSibling();
            RectTransform shRt = shadow.GetComponent<RectTransform>();
            shRt.anchorMin = Vector2.zero;
            shRt.anchorMax = Vector2.one;
            shRt.offsetMin = new Vector2(8f, -10f);
            shRt.offsetMax = new Vector2(8f, -10f);
            Image shImg = shadow.GetComponent<Image>();
            shImg.color = new Color(0f, 0f, 0f, 0.42f);
            shImg.raycastTarget = false;

            // Cola triangular apuntando hacia arriba (hacia la Abuela sentada enfrente)
            GameObject tailObj = new GameObject("Cola_Bocadillo", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            tailObj.transform.SetParent(_bubbleRoot, false);
            _bubbleTailRect = tailObj.GetComponent<RectTransform>();
            CenterAnchor(_bubbleTailRect);
            _bubbleTailRect.anchoredPosition = new Vector2(70f, _bubbleRoot.sizeDelta.y * 0.5f + 12f);
            _bubbleTailRect.sizeDelta = new Vector2(44f, 28f);
            Image tailImg = tailObj.GetComponent<Image>();
            tailImg.sprite = GetOrCreateTriangleUpSprite();
            tailImg.color = Color.white;
            tailImg.raycastTarget = false;

            // Interior marfil cálido
            GameObject inner = new GameObject("Interior", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            inner.transform.SetParent(_bubbleRoot, false);
            RectTransform innerRt = inner.GetComponent<RectTransform>();
            innerRt.anchorMin = Vector2.zero;
            innerRt.anchorMax = Vector2.one;
            innerRt.offsetMin = new Vector2(4f, 4f);
            innerRt.offsetMax = new Vector2(-4f, -4f);
            Image innerImg = inner.GetComponent<Image>();
            innerImg.color = ColorMarfil;
            innerImg.raycastTarget = false;

            // Etiqueta de hablante ("Abuela") arriba a la izquierda
            GameObject badgeObj = new GameObject("Etiqueta_Hablante", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
            badgeObj.transform.SetParent(_bubbleRoot, false);
            RectTransform badgeRt = badgeObj.GetComponent<RectTransform>();
            badgeRt.anchorMin = new Vector2(0f, 1f);
            badgeRt.anchorMax = new Vector2(0f, 1f);
            badgeRt.pivot = new Vector2(0f, 0.5f);
            badgeRt.anchoredPosition = new Vector2(24f, 2f);
            badgeRt.sizeDelta = new Vector2(180f, 38f);
            Image badgeImg = badgeObj.GetComponent<Image>();
            badgeImg.color = ColorOro;
            badgeImg.raycastTarget = false;
            Outline badgeOutline = badgeObj.GetComponent<Outline>();
            badgeOutline.effectColor = ColorTinta;
            badgeOutline.effectDistance = new Vector2(2f, -2f);

            _speakerLabel = CreateTmp(badgeRt, "Texto_Hablante", string.Empty, 22f, FontStyles.Bold, TextAlignmentOptions.Center, ColorTinta);
            Stretch(_speakerLabel.rectTransform);

            // Texto principal del bocadillo
            _dialogueText = CreateTmp(innerRt, "Texto_Dialogo", string.Empty, 23f, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, ColorTintaSuave);
            _dialogueText.enableAutoSizing = true;
            _dialogueText.fontSizeMin = 17f;
            _dialogueText.fontSizeMax = 24f;
            _dialogueText.textWrappingMode = TextWrappingModes.Normal;
            RectTransform txtRt = _dialogueText.rectTransform;
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = new Vector2(26f, 44f);
            txtRt.offsetMax = new Vector2(-26f, -20f);

            // Botón «Continuar ▸» abajo a la derecha
            GameObject contObj = new GameObject("Boton_Continuar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(Outline));
            contObj.transform.SetParent(innerRt, false);
            RectTransform contRt = contObj.GetComponent<RectTransform>();
            contRt.anchorMin = new Vector2(1f, 0f);
            contRt.anchorMax = new Vector2(1f, 0f);
            contRt.pivot = new Vector2(1f, 0f);
            contRt.anchoredPosition = new Vector2(-18f, 10f);
            contRt.sizeDelta = new Vector2(190f, 36f);
            Image contImg = contObj.GetComponent<Image>();
            contImg.color = ColorOro;
            contImg.raycastTarget = true;
            Outline contOut = contObj.GetComponent<Outline>();
            contOut.effectColor = ColorTinta;
            contOut.effectDistance = new Vector2(1.5f, -1.5f);

            _continueButton = contObj.GetComponent<Button>();
            _continueButton.targetGraphic = contImg;
            _continueButton.onClick.AddListener(HandlePrimaryButtonClick);

            _continueButtonText = CreateTmp(contRt, "Texto", string.Empty, 18f, FontStyles.Bold, TextAlignmentOptions.Center, ColorTinta);
            Stretch(_continueButtonText.rectTransform);

            // Botón secundario de elección (junto a Continuar/Acabar al terminar el tutorial)
            GameObject secObj = new GameObject("Boton_EleccionSecundaria", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(Outline));
            secObj.transform.SetParent(innerRt, false);
            RectTransform secRt = secObj.GetComponent<RectTransform>();
            secRt.anchorMin = new Vector2(1f, 0f);
            secRt.anchorMax = new Vector2(1f, 0f);
            secRt.pivot = new Vector2(1f, 0f);
            secRt.anchoredPosition = new Vector2(-224f, 10f);
            secRt.sizeDelta = new Vector2(205f, 36f);
            Image secImg = secObj.GetComponent<Image>();
            secImg.color = ColorCrema;
            secImg.raycastTarget = true;
            Outline secOut = secObj.GetComponent<Outline>();
            secOut.effectColor = ColorTinta;
            secOut.effectDistance = new Vector2(1.5f, -1.5f);

            _secondaryChoiceButton = secObj.GetComponent<Button>();
            _secondaryChoiceButton.targetGraphic = secImg;
            _secondaryChoiceButton.onClick.AddListener(HandleSecondaryChoiceClick);

            _secondaryChoiceButtonText = CreateTmp(secRt, "Texto", string.Empty, 18f, FontStyles.Bold, TextAlignmentOptions.Center, ColorTinta);
            Stretch(_secondaryChoiceButtonText.rectTransform);
            secObj.SetActive(false);

            // Píldora de indicación interactiva abajo a la derecha (cuando espera jugada/clic/tooltip)
            _hintPillObj = new GameObject("Indicacion_Accion", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            _hintPillObj.transform.SetParent(innerRt, false);
            RectTransform hintRt = _hintPillObj.GetComponent<RectTransform>();
            hintRt.anchorMin = new Vector2(1f, 0f);
            hintRt.anchorMax = new Vector2(1f, 0f);
            hintRt.pivot = new Vector2(1f, 0f);
            hintRt.anchoredPosition = new Vector2(-18f, 10f);
            hintRt.sizeDelta = new Vector2(360f, 32f);
            Image hintImg = _hintPillObj.GetComponent<Image>();
            hintImg.color = ColorCrema;
            hintImg.raycastTarget = false;

            _hintPillText = CreateTmp(hintRt, "Texto_Hint", string.Empty, 16f, FontStyles.Bold, TextAlignmentOptions.Center, ColorMadera);
            _hintPillText.enableAutoSizing = true;
            _hintPillText.fontSizeMin = 13f;
            _hintPillText.fontSizeMax = 16.5f;
            Stretch(_hintPillText.rectTransform);
            _hintPillObj.SetActive(false);
        }

        // ------------------------------------------------------------------
        // SPRITES PROCEDURALES (FLECHA, COLA DE BOCADILLO, MARCO)
        // ------------------------------------------------------------------

        private static Sprite GetOrCreateArrowSprite()
        {
            if (_arrowSpriteCache != null) return _arrowSpriteCache;

            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color clear = new Color(0f, 0f, 0f, 0f);
            Color fill = ColorOro;
            Color highlight = ColorOroClaro;
            Color border = ColorTinta;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - (size * 0.5f)) / (size * 0.5f); // -1..1
                    float ny = y / (float)(size - 1);               // 0 (punta abajo) .. 1 (arriba)

                    // Flecha apuntando hacia ABAJO (y = 0 es la punta)
                    bool insideShaft = ny >= 0.44f && ny <= 0.92f && Mathf.Abs(nx) <= 0.24f;
                    bool insideHead = ny >= 0.06f && ny <= 0.50f && Mathf.Abs(nx) <= ((ny - 0.06f) / 0.44f) * 0.76f;
                    bool inside = insideShaft || insideHead;

                    bool borderShaft = ny >= 0.38f && ny <= 0.97f && Mathf.Abs(nx) <= 0.31f;
                    bool borderHead = ny >= 0.01f && ny <= 0.54f && Mathf.Abs(nx) <= ((ny - 0.01f) / 0.46f) * 0.85f;
                    bool onBorder = (borderShaft || borderHead) && !inside;

                    if (inside)
                    {
                        tex.SetPixel(x, y, nx < 0.05f ? highlight : fill);
                    }
                    else if (onBorder)
                    {
                        tex.SetPixel(x, y, border);
                    }
                    else
                    {
                        tex.SetPixel(x, y, clear);
                    }
                }
            }

            tex.Apply();
            _arrowSpriteCache = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            return _arrowSpriteCache;
        }

        private static Sprite GetOrCreateTriangleUpSprite()
        {
            if (_triangleUpSpriteCache != null) return _triangleUpSpriteCache;

            const int w = 48;
            const int h = 32;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color clear = new Color(0f, 0f, 0f, 0f);
            for (int y = 0; y < h; y++)
            {
                float t = y / (float)(h - 1); // 0 base abajo .. 1 punta arriba
                float halfOuter = (1f - t) * 0.5f * w;
                float halfInner = Mathf.Max(0f, halfOuter - 4f);
                float cx = w * 0.5f;

                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs(x - cx);
                    if (dx <= halfInner)
                        tex.SetPixel(x, y, ColorMarfil);
                    else if (dx <= halfOuter)
                        tex.SetPixel(x, y, ColorTinta);
                    else
                        tex.SetPixel(x, y, clear);
                }
            }

            tex.Apply();
            _triangleUpSpriteCache = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
            return _triangleUpSpriteCache;
        }

        private static Sprite GetOrCreateFrameSprite()
        {
            if (_frameSpriteCache != null) return _frameSpriteCache;

            const int size = 32;
            const int thickness = 5;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color clear = new Color(0f, 0f, 0f, 0f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool edge = x < thickness || x >= size - thickness || y < thickness || y >= size - thickness;
                    tex.SetPixel(x, y, edge ? Color.white : clear);
                }
            }

            tex.Apply();
            _frameSpriteCache = Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(thickness + 2, thickness + 2, thickness + 2, thickness + 2));
            return _frameSpriteCache;
        }

        private static TextMeshProUGUI CreateTmp(
            RectTransform parent,
            string name,
            string text,
            float fontSize,
            FontStyles style,
            TextAlignmentOptions alignment,
            Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset != null) tmp.font = TMP_Settings.defaultFontAsset;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.alignment = alignment;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void CenterAnchor(RectTransform rt)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.localScale = Vector3.one;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.localScale = Vector3.one;
        }
    }
}
