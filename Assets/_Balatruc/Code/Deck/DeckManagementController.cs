using System.Collections;
using System.Collections.Generic;
using Balatruc.Combat;
using Balatruc.Core.Cards;
using Balatruc.Presentation.Audio;
using Balatruc.Presentation.Cards;
using Balatruc.Presentation.Hud;
using CraftCards;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Balatruc.Deck
{
    /// <summary>
    /// Controlador principal de la escena 2D <c>GestionMazo</c>.
    /// Gestiona la visualización e intercambio de cartas entre la baraja activa y la colección del usuario:
    /// - Al pulsar una carta (de la baraja o de la colección), abre o cierra el desplegable correspondiente,
    ///   mueve la carta seleccionada al lateral libre (izquierda para cartas normales, derecha para reyes) y hace
    ///   temblar suavemente las cartas intercambiables del otro lado.
    /// - Al pulsar una carta temblando, se intercambian ambas y se guarda el cambio en <see cref="PlayerCardCollection"/>.
    /// - Al volver a pulsar la carta seleccionada, se cancela el intercambio y todo vuelve a su sitio.
    /// Abierta con <see cref="DeckManagementLauncher.LaunchToPick"/> (Rotulador permanente) no hay intercambios: tiemblan
    /// las cartas del mazo que se pueden elegir y, al terminar la elección, se cierra sola. Las cartas pintadas del mazo
    /// llevan su palo del envit (<see cref="PaintedSuitBadge"/>).
    /// </summary>
    public sealed class DeckManagementController : MonoBehaviour
    {
        private static readonly Vector2 CardReferenceSize = new Vector2(178f, 256f);
        private static readonly Vector2 CardFullArtSize = new Vector2(89f, 128f);

        private static readonly string[] ElementosVisualesOcultos =
        {
            "NameText ",
            "NameText",
            "DescriptionText ",
            "DescriptionText",
            "Gem",
            "Gem Icon",
            "Frame",
            "HoloOverlay"
        };

        [Header("UI")]
        [SerializeField] private Button salirButton;
        [SerializeField] private RectTransform kingsContainer;
        [SerializeField] private RectTransform deckCardsContainer;
        [SerializeField] private DeckDrawerPanel kingsDrawer;
        [SerializeField] private DeckDrawerPanel deckCardsDrawer;

        [Header("Capa de Selección (Intercambio)")]
        [SerializeField] private RectTransform selectionLayer;
        [SerializeField] private GameObject leftSelectionDimmer;
        [SerializeField] private GameObject rightSelectionDimmer;
        [SerializeField] private RectTransform leftShowcaseAnchor;
        [SerializeField] private RectTransform rightShowcaseAnchor;
        [SerializeField] private TextMeshProUGUI cancelHintLabel;
        [SerializeField, Min(0.5f)] private float showcaseCardScale = 1.22f;
        [SerializeField, Min(0.05f)] private float showcaseMoveDuration = 0.22f;

        [Header("Prefab y Mazo por Defecto (Baraja Española)")]
        [SerializeField] private GameObject cardPrefab;
        [SerializeField] private List<CardData> defaultActiveKings = new List<CardData>();
        [SerializeField] private List<CardData> defaultDeckCards = new List<CardData>();

        [Header("Diseño de Reyes Activos (Izquierda)")]
        [SerializeField, Min(0.2f)] private float maxKingScale = 1.06f;
        [SerializeField, Min(0f)] private float kingVerticalSpacing = 44f;

        [Header("Diseño del Mazo Activo (Derecha)")]
        [SerializeField, Min(0.2f)] private float maxDeckCardScale = 0.82f;
        [SerializeField] private Vector2 deckCardSpacing = new Vector2(26f, 22f);

        [Header("Diseño de los Desplegables (Colección)")]
        [SerializeField, Min(1)] private int kingsDrawerColumns = 2;
        [SerializeField, Min(1)] private int kingsScrollThreshold = 6;
        [SerializeField, Min(0.2f)] private float maxKingsDrawerScale = 0.90f;
        [SerializeField, Min(1)] private int cardsDrawerColumns = 6;
        [SerializeField, Min(1)] private int cardsScrollThreshold = 18;
        [SerializeField, Min(0.2f)] private float maxCardsDrawerScale = 0.90f;
        [SerializeField] private Vector2 drawerCardSpacing = new Vector2(22f, 26f);
        [SerializeField] private float drawerHorizontalPadding = 24f;
        [SerializeField] private float drawerTopPadding = 44f;
        [SerializeField] private float drawerBottomPadding = 28f;

        public DeckDrawerPanel KingsDrawer => kingsDrawer;
        public DeckDrawerPanel DeckCardsDrawer => deckCardsDrawer;

        private readonly List<DeckCardSlotView> _activeKingSlots = new List<DeckCardSlotView>();
        private readonly List<DeckCardSlotView> _activeDeckSlots = new List<DeckCardSlotView>();
        private readonly List<DeckCardSlotView> _collectionKingSlots = new List<DeckCardSlotView>();
        private readonly List<DeckCardSlotView> _collectionCardSlots = new List<DeckCardSlotView>();

        private DeckCardSlotView _selectedSourceSlot;
        private DeckCardSlotView _selectedShowcaseSlot;
        private bool _drawerWasOpenBeforeSelection;
        private Vector3 _showcaseStartWorldPos;
        private float _showcaseStartScale;
        private Coroutine _showcaseAnimCoroutine;
        private bool _isCancelling;

        // Elección de una carta (DeckManagementLauncher.PendingPick).
        private DeckCardPick _pick;
        private bool _pickBusy;
        private bool _pickDone;
        private TextMeshProUGUI _pickPrompt;
        private readonly Dictionary<DeckCardSlotView, Suit> _paintedSlots = new Dictionary<DeckCardSlotView, Suit>();

        private void Awake()
        {
            EnsureEventSystem();
        }

        private void OnEnable()
        {
            if (salirButton != null) salirButton.onClick.AddListener(Exit);
            if (kingsDrawer != null) kingsDrawer.UserToggled += OnDrawerUserToggled;
            if (deckCardsDrawer != null) deckCardsDrawer.UserToggled += OnDrawerUserToggled;
            PlayerCardCollection.Changed += OnCollectionChanged;
        }

        private void OnDisable()
        {
            if (salirButton != null) salirButton.onClick.RemoveListener(Exit);
            if (kingsDrawer != null) kingsDrawer.UserToggled -= OnDrawerUserToggled;
            if (deckCardsDrawer != null) deckCardsDrawer.UserToggled -= OnDrawerUserToggled;
            PlayerCardCollection.Changed -= OnCollectionChanged;
            ClearSelectionImmediate(restoreDrawer: false);
        }

        private void Start()
        {
            ClearSelectionImmediate(restoreDrawer: false);
            _pick = DeckManagementLauncher.PendingPick;
            RebuildDisplay(DeckManagementLauncher.PendingDeck);
            _openedFrame = Time.frameCount;
        }

        // Fotograma en que se abrió: el Tab que la abre no la cierra en el mismo fotograma.
        private int _openedFrame = -1;

        // Tab cierra la gestión de mazo, igual que la abre en exploración (ExplorationHud). Como «Salir»: no hace nada
        // con un intercambio a medias, ni si se ha abierto la escena sola (sin escena previa a la que volver).
        private void Update()
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard == null || !keyboard.tabKey.wasPressedThisFrame) return;
            if (Time.frameCount == _openedFrame || !DeckManagementLauncher.IsActive) return;
            if (ConfirmDialog.IsOpen || ConfirmDialog.ClosedThisFrame) return;
            Exit();
        }

        private void OnCollectionChanged()
        {
            if (!Application.isPlaying) return;
            ClearSelectionImmediate(restoreDrawer: false);
            RebuildDisplay(DeckManagementLauncher.PendingDeck);
        }

        private bool IsSwapInProgress => _selectedSourceSlot != null || _isCancelling;

        private void OnDrawerUserToggled(DeckDrawerPanel drawer)
        {
            // Durante un intercambio los botones de los desplegables están bloqueados y no hacen nada.
            if (IsSwapInProgress) return;
        }

        /// <summary>Vuelve a la escena que abrió la gestión de mazo.</summary>
        public void Exit()
        {
            if (IsSwapInProgress || _pickBusy || _pickDone || ConfirmDialog.IsOpen) return;
            SfxPlayer.PlayButtonClick();
            if (_pick != null && HasPickableCard())
            {
                // Salir sin elegir: se pierde lo que pedía la elección (el rotulador).
                var pick = _pick;
                ConfirmDialog.Ask(pick.ExitWarning, pick.ExitYes, pick.ExitNo, onYes: () =>
                {
                    _pick = null;
                    pick.Abandoned?.Invoke();
                    ClearSelectionImmediate(restoreDrawer: false);
                    DeckManagementLauncher.Close();
                });
                return;
            }
            ClearSelectionImmediate(restoreDrawer: false);
            DeckManagementLauncher.Close();
        }

        // ------------------------------------------------------------------ Selección e intercambio

        private void OnCardClicked(DeckCardSlotView clicked)
        {
            if (!Application.isPlaying || clicked == null || _isCancelling) return;

            if (_pick != null)
            {
                OnPickClicked(clicked);
                return;
            }

            // Caso 1: no había ninguna carta seleccionada -> seleccionar e iniciar modo intercambio
            if (_selectedSourceSlot == null)
            {
                if (clicked.IsShowcaseCard) return;
                BeginSelection(clicked);
                return;
            }

            // Caso 2: pulsar otra vez la carta seleccionada -> cancelar intercambio
            if (clicked.IsShowcaseCard || clicked == _selectedSourceSlot)
            {
                CancelSelection();
                return;
            }

            // Caso 3: pulsar una carta del otro lado (mismo tipo: rey↔rey o normal↔normal, distinto panel) -> intercambiar
            bool sameCategory = clicked.IsKing == _selectedSourceSlot.IsKing;
            bool oppositeSide = clicked.IsInCollection != _selectedSourceSlot.IsInCollection;
            if (sameCategory && oppositeSide)
            {
                ExecuteSwap(_selectedSourceSlot, clicked);
            }
        }

        // ------------------------------------------------------------------ Elección de una carta (Rotulador)

        private bool IsPickable(DeckCardSlotView slot) =>
            slot != null && !slot.IsKing && !slot.IsInCollection && !slot.IsShowcaseCard && _pick != null &&
            (_pick.CanPick == null || _pick.CanPick(slot.Data));

        private bool HasPickableCard()
        {
            for (int i = 0; i < _activeDeckSlots.Count; i++)
                if (IsPickable(_activeDeckSlots[i])) return true;
            return false;
        }

        private void OnPickClicked(DeckCardSlotView clicked)
        {
            if (_pickBusy || _pickDone || ConfirmDialog.IsOpen || !IsPickable(clicked) || _pick.Choose == null) return;
            SfxPlayer.PlayTossCard();
            _pickBusy = true;
            _pick.Choose(clicked.Data, clicked.SlotIndex, finished =>
            {
                _pickBusy = false;
                if (!finished || this == null) return;
                _pickDone = true;
                RebuildDisplay(DeckManagementLauncher.PendingDeck); // ya con la carta pintada
                SetPickPrompt(_pick.Done);
                StartCoroutine(CloseAfterPick());
            });
        }

        private IEnumerator CloseAfterPick()
        {
            yield return new WaitForSecondsRealtime(1f);
            _pick = null;
            DeckManagementLauncher.Close();
        }

        // Solo tiemblan y se pueden pulsar las cartas del mazo que admite la elección; nada se intercambia.
        private void ApplyPickState()
        {
            if (_pick == null) return;
            SetNonCardControlsLocked(true);
            if (salirButton != null) salirButton.interactable = !_pickDone;

            bool any = false;
            for (int i = 0; i < _activeDeckSlots.Count; i++)
            {
                var slot = _activeDeckSlots[i];
                if (slot == null) continue;
                bool pickable = !_pickDone && IsPickable(slot);
                any |= pickable;
                slot.SetTrembling(pickable);
                slot.SetInteractionBlocked(!pickable);
            }
            BlockAll(_activeKingSlots);
            BlockAll(_collectionKingSlots);
            BlockAll(_collectionCardSlots);

            if (!_pickDone) SetPickPrompt(any ? _pick.Prompt : _pick.NothingToPick);
        }

        private static void BlockAll(List<DeckCardSlotView> slots)
        {
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i] == null) continue;
                slots[i].SetTrembling(false);
                slots[i].SetInteractionBlocked(true);
            }
        }

        private void SetPickPrompt(string text)
        {
            if (_pickPrompt == null)
            {
                Canvas canvas = deckCardsContainer != null ? deckCardsContainer.GetComponentInParent<Canvas>() : null;
                if (canvas == null) return;
                canvas = canvas.rootCanvas;

                var go = new GameObject("AvisoEleccion", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var rect = (RectTransform)go.transform;
                rect.SetParent(canvas.transform, false);
                rect.anchorMin = new Vector2(0.5f, 1f);
                rect.anchorMax = new Vector2(0.5f, 1f);
                rect.pivot = new Vector2(0.5f, 1f);
                rect.anchoredPosition = new Vector2(0f, -18f);
                rect.sizeDelta = new Vector2(1300f, 64f);
                var background = go.GetComponent<Image>();
                background.color = new Color(0.08f, 0.08f, 0.1f, 0.9f);
                background.raycastTarget = false;

                var textGo = new GameObject("Texto", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                var textRect = (RectTransform)textGo.transform;
                textRect.SetParent(rect, false);
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = Vector2.one;
                textRect.offsetMin = new Vector2(20f, 4f);
                textRect.offsetMax = new Vector2(-20f, -4f);
                _pickPrompt = textGo.GetComponent<TextMeshProUGUI>();
                _pickPrompt.fontSize = 30f;
                _pickPrompt.alignment = TextAlignmentOptions.Center;
                _pickPrompt.color = Color.white;
                _pickPrompt.raycastTarget = false;
                rect.SetAsLastSibling();
            }
            _pickPrompt.text = text;
        }

        // ------------------------------------------------------------------ Cartas pintadas (Rotulador)

        // La primera copia de cada carta pintada del mazo lleva su palo del envit.
        private void MarkPaintedDeckCards(List<CardData> cards)
        {
            _paintedSlots.Clear();
            var run = Balatruc.Run.RunManager.Instance;
            var paints = run != null && run.State != null ? run.State.cardPaints : null;
            if (paints == null || paints.Count == 0) return;

            var keys = new List<string>(cards.Count);
            for (int i = 0; i < cards.Count; i++) keys.Add(CardDataCatalog.GetCardKey(cards[i]));
            foreach (var painted in CardPaints.PaintedSlots(keys, paints))
            {
                DeckCardSlotView slot = _activeDeckSlots.Find(s => s != null && s.SlotIndex == painted.Key);
                if (slot == null) continue;
                PaintedSuitBadge.Apply(slot.gameObject, painted.Value);
                _paintedSlots[slot] = painted.Value;
            }
        }

        private void BeginSelection(DeckCardSlotView source)
        {
            _selectedSourceSlot = source;
            SfxPlayer.PlayTossCard(pitch: 1.03f, pitchJitter: 0.04f);

            DeckDrawerPanel relevantDrawer = source.IsKing ? kingsDrawer : deckCardsDrawer;
            _drawerWasOpenBeforeSelection = relevantDrawer != null && relevantDrawer.IsOpen;

            // Si viene del mazo -> desplegar colección; si viene de la colección -> esconder colección para ver el mazo
            if (relevantDrawer != null)
            {
                relevantDrawer.SetOpen(!source.IsInCollection);
            }

            // Ocultar la carta en su hueco original y mover una copia interactiva al lateral libre
            _showcaseStartWorldPos = source.transform.position;
            _showcaseStartScale = source.transform.localScale.x;
            source.SetMovedOut(true);

            // Mostrar fondo semitransparente solo en el lateral donde se coloca la carta seleccionada
            bool moveToRight = source.IsKing;
            if (leftSelectionDimmer != null) leftSelectionDimmer.SetActive(!moveToRight);
            if (rightSelectionDimmer != null) rightSelectionDimmer.SetActive(moveToRight);

            RectTransform targetAnchor = moveToRight ? rightShowcaseAnchor : leftShowcaseAnchor;
            if (cancelHintLabel != null && targetAnchor != null)
            {
                cancelHintLabel.gameObject.SetActive(true);
                RectTransform hintRect = cancelHintLabel.rectTransform;
                hintRect.anchorMin = targetAnchor.anchorMin;
                hintRect.anchorMax = targetAnchor.anchorMax;
                hintRect.pivot = new Vector2(0.5f, 0.5f);
                hintRect.anchoredPosition = targetAnchor.anchoredPosition + new Vector2(0f, -210f);
            }

            if (selectionLayer != null && targetAnchor != null)
            {
                _selectedShowcaseSlot = SpawnDisplayCard(
                    selectionLayer,
                    source.Data,
                    $"Seleccionada_{source.Data.cardName}",
                    anchor: targetAnchor.anchorMin,
                    anchoredPosition: targetAnchor.anchoredPosition,
                    scale: showcaseCardScale,
                    useOverrideSorting: false,
                    baseSortingOrder: 56,
                    hoverSortingOrder: 58,
                    isKing: source.IsKing,
                    isInCollection: source.IsInCollection,
                    slotIndex: source.SlotIndex,
                    isShowcaseCard: true);

                if (_selectedShowcaseSlot != null && _paintedSlots.TryGetValue(source, out Suit painted))
                    PaintedSuitBadge.Apply(_selectedShowcaseSlot.gameObject, painted);

                if (_selectedShowcaseSlot != null)
                {
                    Vector3 targetWorldPos = targetAnchor.position;
                    _selectedShowcaseSlot.transform.position = _showcaseStartWorldPos;
                    _selectedShowcaseSlot.transform.localScale = Vector3.one * _showcaseStartScale;
                    StartShowcaseAnimation(_showcaseStartWorldPos, targetWorldPos, _showcaseStartScale, showcaseCardScale, onComplete: null);
                }
            }

            // Bloquear botones de salir y desplegables durante el intercambio
            SetNonCardControlsLocked(true);

            // Hacer temblar suavemente solo las cartas válidas del otro lado y bloquear el resto de cartas
            SetSwapTargetMode(source.IsKing, targetsInCollection: !source.IsInCollection);
        }

        private void CancelSelection()
        {
            if (_selectedSourceSlot == null || _isCancelling) return;
            _isCancelling = true;
            SfxPlayer.PlayTossCard(pitch: 0.92f, pitchJitter: 0.03f, volumeScale: 0.85f);

            SetAllTrembling(false);

            DeckDrawerPanel relevantDrawer = _selectedSourceSlot.IsKing ? kingsDrawer : deckCardsDrawer;
            if (relevantDrawer != null)
            {
                relevantDrawer.SetOpen(_drawerWasOpenBeforeSelection, resetScroll: false);
            }

            if (leftSelectionDimmer != null) leftSelectionDimmer.SetActive(false);
            if (rightSelectionDimmer != null) rightSelectionDimmer.SetActive(false);
            if (cancelHintLabel != null) cancelHintLabel.gameObject.SetActive(false);

            if (_selectedShowcaseSlot != null)
            {
                Vector3 currentPos = _selectedShowcaseSlot.transform.position;
                float currentScale = _selectedShowcaseSlot.transform.localScale.x;
                StartShowcaseAnimation(currentPos, _showcaseStartWorldPos, currentScale, _showcaseStartScale, onComplete: () =>
                {
                    if (_selectedSourceSlot != null) _selectedSourceSlot.SetMovedOut(false);
                    DestroyShowcaseCard();
                    _selectedSourceSlot = null;
                    _isCancelling = false;
                    SetAllCardsNormalInteraction();
                    SetNonCardControlsLocked(false);
                });
            }
            else
            {
                _selectedSourceSlot.SetMovedOut(false);
                _selectedSourceSlot = null;
                _isCancelling = false;
                SetAllCardsNormalInteraction();
                SetNonCardControlsLocked(false);
            }
        }

        private void ExecuteSwap(DeckCardSlotView first, DeckCardSlotView second)
        {
            bool isKing = first.IsKing;
            int activeSlotIndex = first.IsInCollection ? second.SlotIndex : first.SlotIndex;
            int ownedIndex = first.IsInCollection ? first.SlotIndex : second.SlotIndex;

            DeckDrawerPanel relevantDrawer = isKing ? kingsDrawer : deckCardsDrawer;

            ClearSelectionImmediate(restoreDrawer: false);

            bool swapped = PlayerCardCollection.SwapActiveAndOwnedCard(isKing, activeSlotIndex, ownedIndex);
            if (swapped)
            {
                SfxPlayer.PlayTossCard(pitch: 0.98f, pitchJitter: 0.04f);
                if (relevantDrawer != null)
                {
                    // Cerrar el desplegable tras el intercambio para ver inmediatamente la baraja actualizada
                    relevantDrawer.SetOpen(false);
                }
            }
        }

        private void ClearSelectionImmediate(bool restoreDrawer)
        {
            if (_showcaseAnimCoroutine != null)
            {
                StopCoroutine(_showcaseAnimCoroutine);
                _showcaseAnimCoroutine = null;
            }

            SetAllTrembling(false);

            if (_selectedSourceSlot != null)
            {
                if (restoreDrawer)
                {
                    DeckDrawerPanel relevantDrawer = _selectedSourceSlot.IsKing ? kingsDrawer : deckCardsDrawer;
                    if (relevantDrawer != null) relevantDrawer.SetOpen(_drawerWasOpenBeforeSelection);
                }
                _selectedSourceSlot.SetMovedOut(false);
                _selectedSourceSlot = null;
            }

            DestroyShowcaseCard();

            if (leftSelectionDimmer != null) leftSelectionDimmer.SetActive(false);
            if (rightSelectionDimmer != null) rightSelectionDimmer.SetActive(false);
            if (cancelHintLabel != null) cancelHintLabel.gameObject.SetActive(false);
            _isCancelling = false;
            SetAllCardsNormalInteraction();
            SetNonCardControlsLocked(false);
        }

        private void DestroyShowcaseCard()
        {
            if (_selectedShowcaseSlot == null) return;
            GameObject go = _selectedShowcaseSlot.gameObject;
            _selectedShowcaseSlot = null;
            go.SetActive(false);
            if (Application.isPlaying) Destroy(go);
            else DestroyImmediate(go);
        }

        private void StartShowcaseAnimation(Vector3 fromPos, Vector3 toPos, float fromScale, float toScale, System.Action onComplete)
        {
            if (_showcaseAnimCoroutine != null)
            {
                StopCoroutine(_showcaseAnimCoroutine);
            }
            _showcaseAnimCoroutine = StartCoroutine(AnimateShowcaseRoutine(fromPos, toPos, fromScale, toScale, onComplete));
        }

        private IEnumerator AnimateShowcaseRoutine(Vector3 fromPos, Vector3 toPos, float fromScale, float toScale, System.Action onComplete)
        {
            float elapsed = 0f;
            float duration = Mathf.Max(0.05f, showcaseMoveDuration);

            while (elapsed < duration && _selectedShowcaseSlot != null)
            {
                elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                float rawT = Mathf.Clamp01(elapsed / duration);
                // Ease-out cúbico suave
                float eased = 1f - Mathf.Pow(1f - rawT, 3f);

                _selectedShowcaseSlot.transform.position = Vector3.Lerp(fromPos, toPos, eased);
                float s = Mathf.Lerp(fromScale, toScale, eased);
                _selectedShowcaseSlot.transform.localScale = new Vector3(s, s, 1f);
                yield return null;
            }

            if (_selectedShowcaseSlot != null)
            {
                _selectedShowcaseSlot.transform.position = toPos;
                _selectedShowcaseSlot.transform.localScale = new Vector3(toScale, toScale, 1f);
            }

            _showcaseAnimCoroutine = null;
            onComplete?.Invoke();
        }

        private void SetNonCardControlsLocked(bool locked)
        {
            if (salirButton != null) salirButton.interactable = !locked;
            if (kingsDrawer != null) kingsDrawer.SetLocked(locked);
            if (deckCardsDrawer != null) deckCardsDrawer.SetLocked(locked);
        }

        private void SetSwapTargetMode(bool isKing, bool targetsInCollection)
        {
            List<DeckCardSlotView> validTargets;
            if (isKing)
                validTargets = targetsInCollection ? _collectionKingSlots : _activeKingSlots;
            else
                validTargets = targetsInCollection ? _collectionCardSlots : _activeDeckSlots;

            ApplySlotSwapState(_activeKingSlots, _activeKingSlots == validTargets);
            ApplySlotSwapState(_activeDeckSlots, _activeDeckSlots == validTargets);
            ApplySlotSwapState(_collectionKingSlots, _collectionKingSlots == validTargets);
            ApplySlotSwapState(_collectionCardSlots, _collectionCardSlots == validTargets);
        }

        private void SetAllCardsNormalInteraction()
        {
            SetListNormalInteraction(_activeKingSlots);
            SetListNormalInteraction(_activeDeckSlots);
            SetListNormalInteraction(_collectionKingSlots);
            SetListNormalInteraction(_collectionCardSlots);
        }

        private void SetAllTrembling(bool active)
        {
            SetListTrembling(_activeKingSlots, active);
            SetListTrembling(_activeDeckSlots, active);
            SetListTrembling(_collectionKingSlots, active);
            SetListTrembling(_collectionCardSlots, active);
        }

        private static void ApplySlotSwapState(List<DeckCardSlotView> slots, bool isValidTarget)
        {
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i] == null) continue;
                slots[i].SetTrembling(isValidTarget);
                slots[i].SetInteractionBlocked(!isValidTarget);
            }
        }

        private static void SetListNormalInteraction(List<DeckCardSlotView> slots)
        {
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i] == null) continue;
                slots[i].SetTrembling(false);
                slots[i].SetInteractionBlocked(false);
            }
        }

        private static void SetListTrembling(List<DeckCardSlotView> slots, bool active)
        {
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i] != null) slots[i].SetTrembling(active);
            }
        }

        // ------------------------------------------------------------------ Construcción visual

        /// <summary>
        /// Reconstruye la baraja activa (2 reyes a la izquierda + cartas del mazo a la derecha)
        /// y las colecciones recibidas dentro de ambos desplegables (reyes y resto de cartas, incluyendo repetidas).
        /// </summary>
        public void RebuildDisplay(ParticipantDeckConfig customDeck = null)
        {
            if (cardPrefab == null)
            {
                Debug.LogWarning("[DeckManagementController] Falta asignar cardPrefab.", this);
                return;
            }

            Canvas.ForceUpdateCanvases();

            ParticipantDeckConfig resolvedDeck = customDeck ?? (Application.isPlaying ? PlayerCardCollection.GetActiveDeckConfig() : null);

            List<CardData> activeKings = ResolveKings(resolvedDeck);
            List<CardData> otherDeckCards = ResolveOtherCards(resolvedDeck);

            PopulateKings(activeKings);
            PopulateDeckCards(otherDeckCards);

            if (Application.isPlaying)
            {
                MarkPaintedDeckCards(otherDeckCards);
                RefreshOwnedDrawers();
                ApplyPickState();
            }
        }

        /// <summary>Actualiza ambos desplegables con la lista actual de cartas recibidas del jugador.</summary>
        public void RefreshOwnedDrawers()
        {
            if (cardPrefab == null) return;

            List<OwnedCardEntry> ownedKings = PlayerCardCollection.GetOwnedKingEntries();
            List<OwnedCardEntry> ownedOthers = PlayerCardCollection.GetOwnedOtherCardEntries();

            PopulateDrawerCards(
                kingsDrawer,
                ownedKings,
                _collectionKingSlots,
                isKing: true,
                columns: kingsDrawerColumns,
                maxCardsWithoutScroll: kingsScrollThreshold,
                maxScale: maxKingsDrawerScale,
                fallbackViewportWidth: 410f,
                namePrefix: "Coleccion_Rey");

            PopulateDrawerCards(
                deckCardsDrawer,
                ownedOthers,
                _collectionCardSlots,
                isKing: false,
                columns: cardsDrawerColumns,
                maxCardsWithoutScroll: cardsScrollThreshold,
                maxScale: maxCardsDrawerScale,
                fallbackViewportWidth: 1350f,
                namePrefix: "Coleccion_Carta");
        }

        private List<CardData> ResolveKings(ParticipantDeckConfig customDeck)
        {
            var result = new List<CardData>(2);
            List<CardData> source = (customDeck != null && customDeck.TieneReyesPersonalizados)
                ? customDeck.reyes
                : defaultActiveKings;

            if (source != null)
            {
                for (int i = 0; i < source.Count && result.Count < 2; i++)
                {
                    if (source[i] != null) result.Add(source[i]);
                }
            }

            return result;
        }

        private List<CardData> ResolveOtherCards(ParticipantDeckConfig customDeck)
        {
            var result = new List<CardData>();
            List<CardData> source = (customDeck != null && customDeck.TieneCartasPersonalizadas)
                ? customDeck.cartas
                : defaultDeckCards;

            if (source != null)
            {
                for (int i = 0; i < source.Count; i++)
                {
                    if (source[i] != null) result.Add(source[i]);
                }
            }

            return result;
        }

        private void PopulateKings(List<CardData> kings)
        {
            _activeKingSlots.Clear();
            if (kingsContainer == null) return;
            ClearChildren(kingsContainer);
            if (kings.Count == 0) return;

            Vector2 area = GetContainerSize(kingsContainer, new Vector2(432f, 888f));
            int count = Mathf.Min(kings.Count, 2);

            float maxScaleByWidth = area.x / CardReferenceSize.x;
            float maxScaleByHeight = count > 1
                ? (area.y - kingVerticalSpacing * (count - 1)) / (CardReferenceSize.y * count)
                : area.y / CardReferenceSize.y;
            float scale = Mathf.Clamp(Mathf.Min(maxKingScale, maxScaleByWidth, maxScaleByHeight), 0.25f, maxKingScale);

            float cardHeight = CardReferenceSize.y * scale;
            float totalHeight = count * cardHeight + Mathf.Max(0, count - 1) * kingVerticalSpacing;
            float topCenterY = (totalHeight * 0.5f) - (cardHeight * 0.5f);

            for (int i = 0; i < count; i++)
            {
                float y = topCenterY - i * (cardHeight + kingVerticalSpacing);
                DeckCardSlotView slot = SpawnDisplayCard(
                    kingsContainer,
                    kings[i],
                    $"Rey_Activo_{i + 1}_{kings[i].cardName}",
                    anchor: new Vector2(0.5f, 0.5f),
                    anchoredPosition: new Vector2(0f, y),
                    scale: scale,
                    useOverrideSorting: true,
                    baseSortingOrder: 5 + i,
                    hoverSortingOrder: 30,
                    isKing: true,
                    isInCollection: false,
                    slotIndex: i,
                    isShowcaseCard: false);
                if (slot != null) _activeKingSlots.Add(slot);
            }
        }

        private void PopulateDeckCards(List<CardData> cards)
        {
            _activeDeckSlots.Clear();
            if (deckCardsContainer == null) return;
            ClearChildren(deckCardsContainer);
            if (cards.Count == 0) return;

            Vector2 area = GetContainerSize(deckCardsContainer, new Vector2(1312f, 926f));
            int count = cards.Count;

            int bestCols = 1;
            int bestRows = count;
            float bestScale = 0f;

            for (int cols = 1; cols <= count; cols++)
            {
                int rows = Mathf.CeilToInt((float)count / cols);
                float availW = area.x - deckCardSpacing.x * Mathf.Max(0, cols - 1);
                float availH = area.y - deckCardSpacing.y * Mathf.Max(0, rows - 1);
                if (availW <= 0f || availH <= 0f) continue;

                float scaleW = availW / (cols * CardReferenceSize.x);
                float scaleH = availH / (rows * CardReferenceSize.y);
                float candidateScale = Mathf.Min(maxDeckCardScale, scaleW, scaleH);

                if (candidateScale > bestScale + 0.0001f)
                {
                    bestScale = candidateScale;
                    bestCols = cols;
                    bestRows = rows;
                }
            }

            float scale = Mathf.Max(0.2f, bestScale);
            float cardW = CardReferenceSize.x * scale;
            float cardH = CardReferenceSize.y * scale;

            float totalHeight = bestRows * cardH + Mathf.Max(0, bestRows - 1) * deckCardSpacing.y;
            float startY = (totalHeight * 0.5f) - (cardH * 0.5f);

            for (int i = 0; i < count; i++)
            {
                int row = i / bestCols;
                int col = i % bestCols;
                int itemsInRow = (row == bestRows - 1) ? (count - row * bestCols) : bestCols;

                float rowWidth = itemsInRow * cardW + Mathf.Max(0, itemsInRow - 1) * deckCardSpacing.x;
                float startX = -(rowWidth * 0.5f) + (cardW * 0.5f);

                float x = startX + col * (cardW + deckCardSpacing.x);
                float y = startY - row * (cardH + deckCardSpacing.y);

                DeckCardSlotView slot = SpawnDisplayCard(
                    deckCardsContainer,
                    cards[i],
                    $"Carta_Mazo_{i + 1:00}_{cards[i].cardName}",
                    anchor: new Vector2(0.5f, 0.5f),
                    anchoredPosition: new Vector2(x, y),
                    scale: scale,
                    useOverrideSorting: true,
                    baseSortingOrder: 5,
                    hoverSortingOrder: 30,
                    isKing: false,
                    isInCollection: false,
                    slotIndex: i,
                    isShowcaseCard: false);
                if (slot != null) _activeDeckSlots.Add(slot);
            }
        }

        private void PopulateDrawerCards(
            DeckDrawerPanel drawer,
            List<OwnedCardEntry> entries,
            List<DeckCardSlotView> slotList,
            bool isKing,
            int columns,
            int maxCardsWithoutScroll,
            float maxScale,
            float fallbackViewportWidth,
            string namePrefix)
        {
            slotList.Clear();
            if (drawer == null || drawer.ScrollContent == null) return;

            ClearChildren(drawer.ScrollContent);

            bool isEmpty = entries == null || entries.Count == 0;
            drawer.SetEmptyState(isEmpty);
            if (isEmpty)
            {
                drawer.SetContentHeight(0f, allowScroll: false);
                return;
            }

            int cols = Mathf.Max(1, columns);
            int visibleRowsWithoutScroll = Mathf.Max(1, Mathf.CeilToInt((float)Mathf.Max(1, maxCardsWithoutScroll) / cols));

            float viewportWidth = drawer.GetViewportWidth(fallbackViewportWidth);
            // Reservar espacio para la barra lateral cuando haya scroll para que las cartas nunca se solapen con ella.
            bool shouldAllowScroll = entries.Count > maxCardsWithoutScroll;
            float effectiveWidth = shouldAllowScroll ? Mathf.Max(100f, viewportWidth - 18f) : viewportWidth;
            float usableWidth = Mathf.Max(100f, effectiveWidth - drawerHorizontalPadding * 2f);

            float fullViewportHeight = drawer.GetFullViewportHeight();
            float usableHeightForVisibleRows = Mathf.Max(
                100f,
                fullViewportHeight - drawerTopPadding - drawerBottomPadding - drawerCardSpacing.y * Mathf.Max(0, visibleRowsWithoutScroll - 1));

            float maxScaleByWidth = (usableWidth - drawerCardSpacing.x * Mathf.Max(0, cols - 1)) / (cols * CardReferenceSize.x);
            float maxScaleByHeight = usableHeightForVisibleRows / (visibleRowsWithoutScroll * CardReferenceSize.y);
            float scale = Mathf.Clamp(Mathf.Min(maxScale, maxScaleByWidth, maxScaleByHeight), 0.25f, maxScale);

            float cardW = CardReferenceSize.x * scale;
            float cardH = CardReferenceSize.y * scale;

            int count = entries.Count;
            int rows = Mathf.CeilToInt((float)count / cols);
            float gridWidth = cols * cardW + Mathf.Max(0, cols - 1) * drawerCardSpacing.x;
            float startX = -(gridWidth * 0.5f) + (cardW * 0.5f);

            for (int i = 0; i < count; i++)
            {
                int row = i / cols;
                int col = i % cols;

                float x = startX + col * (cardW + drawerCardSpacing.x);
                float y = -(drawerTopPadding + cardH * 0.5f + row * (cardH + drawerCardSpacing.y));

                OwnedCardEntry entry = entries[i];
                DeckCardSlotView slot = SpawnDisplayCard(
                    drawer.ScrollContent,
                    entry.Card,
                    $"{namePrefix}_{i + 1:00}_{entry.Card.cardName}",
                    anchor: new Vector2(0.5f, 1f),
                    anchoredPosition: new Vector2(x, y),
                    scale: scale,
                    useOverrideSorting: false,
                    baseSortingOrder: 46,
                    hoverSortingOrder: 48,
                    isKing: isKing,
                    isInCollection: true,
                    slotIndex: entry.OwnedIndex,
                    isShowcaseCard: false);
                if (slot != null) slotList.Add(slot);
            }

            float totalHeight = drawerTopPadding + drawerBottomPadding + rows * cardH + Mathf.Max(0, rows - 1) * drawerCardSpacing.y;
            drawer.SetContentHeight(totalHeight, allowScroll: shouldAllowScroll);
        }

        private DeckCardSlotView SpawnDisplayCard(
            Transform parent,
            CardData data,
            string objectName,
            Vector2 anchor,
            Vector2 anchoredPosition,
            float scale,
            bool useOverrideSorting,
            int baseSortingOrder,
            int hoverSortingOrder,
            bool isKing,
            bool isInCollection,
            int slotIndex,
            bool isShowcaseCard)
        {
            GameObject cardObj = Instantiate(cardPrefab, parent, false);
            cardObj.name = objectName;

            if (cardObj.TryGetComponent<RectTransform>(out var rootRect))
            {
                rootRect.anchorMin = anchor;
                rootRect.anchorMax = anchor;
                rootRect.pivot = new Vector2(0.5f, 0.5f);
                rootRect.anchoredPosition = anchoredPosition;
                rootRect.sizeDelta = CardReferenceSize;
                rootRect.localRotation = Quaternion.identity;
                rootRect.localScale = new Vector3(scale, scale, 1f);
            }

            if (cardObj.TryGetComponent<CardRenderer>(out var cardRenderer))
            {
                cardRenderer.FullArtSize = CardFullArtSize;
                cardRenderer.Initialize(data);
            }

            // En las cartas dentro de los desplegables con RectMask2D eliminamos el sub-Canvas propio
            // (junto con CardInteraction y GraphicRaycaster que lo requieren) para que RectMask2D recorte
            // limpiamente las cartas tanto por arriba como por abajo. DeckCardSlotView gestiona su hover.
            bool stripNestedCanvasForMasking = isInCollection && !isShowcaseCard;
            if (stripNestedCanvasForMasking)
            {
                if (cardObj.TryGetComponent<CardInteraction>(out var interactionToRemove))
                    DestroyImmediate(interactionToRemove);
                if (cardObj.TryGetComponent<GraphicRaycaster>(out var raycasterToRemove))
                    DestroyImmediate(raycasterToRemove);
                if (cardObj.TryGetComponent<Canvas>(out var canvasToRemove))
                    DestroyImmediate(canvasToRemove);

                var maskables = cardObj.GetComponentsInChildren<MaskableGraphic>(true);
                for (int i = 0; i < maskables.Length; i++)
                {
                    maskables[i].maskable = true;
                    maskables[i].RecalculateClipping();
                }
                MaskUtilities.Notify2DMaskStateChanged(cardObj.transform);

                if (!cardObj.TryGetComponent<DrawerCardHoverOrder>(out _))
                {
                    cardObj.AddComponent<DrawerCardHoverOrder>();
                }
            }
            else
            {
                if (cardObj.TryGetComponent<CardInteraction>(out var interaction))
                {
                    interaction.enabled = true;
                    interaction.BaseSortingOrder = baseSortingOrder;
                    interaction.HoverSortingOrder = hoverSortingOrder;
                    interaction.ConfigureAsPassiveHoverCard();
                }

                if (cardObj.TryGetComponent<Canvas>(out var cardCanvas))
                {
                    cardCanvas.overrideSorting = useOverrideSorting;
                    if (useOverrideSorting)
                    {
                        cardCanvas.sortingOrder = baseSortingOrder;
                    }
                }

                if (cardObj.TryGetComponent<GraphicRaycaster>(out var raycaster))
                {
                    raycaster.enabled = true;
                }
            }

            if (cardObj.TryGetComponent<CanvasGroup>(out var group))
            {
                group.alpha = 1f;
                group.blocksRaycasts = true;
            }

            Transform visuals = cardObj.transform.Find("Visuals");
            if (visuals != null)
            {
                visuals.localPosition = Vector3.zero;
                visuals.localRotation = Quaternion.identity;
                visuals.localScale = Vector3.one;

                Transform shadow = visuals.Find("Shadow");
                if (shadow != null)
                {
                    if (shadow.TryGetComponent<RectTransform>(out var shadowRect))
                        shadowRect.anchoredPosition = new Vector2(8f, -10f);
                    if (shadow.TryGetComponent<Image>(out var shadowImg))
                    {
                        shadowImg.color = new Color(0f, 0f, 0f, 0.55f);
                        shadowImg.raycastTarget = false;
                    }
                }

                Transform bg = visuals.Find("Background");
                if (bg != null && bg.TryGetComponent<Image>(out var bgImg))
                {
                    bgImg.raycastTarget = true;
                }

                Transform illustration = visuals.Find("Illustration");
                if (illustration != null)
                {
                    if (illustration.TryGetComponent<RectTransform>(out var artRect))
                    {
                        artRect.sizeDelta = CardFullArtSize;
                        artRect.anchoredPosition = Vector2.zero;
                    }

                    if (illustration.TryGetComponent<Image>(out var artImg))
                    {
                        artImg.raycastTarget = true;
                    }
                }

                for (int i = 0; i < ElementosVisualesOcultos.Length; i++)
                {
                    Transform elem = visuals.Find(ElementosVisualesOcultos[i]);
                    if (elem != null)
                    {
                        elem.gameObject.SetActive(false);
                    }
                }
            }

            var slotView = cardObj.GetComponent<DeckCardSlotView>();
            if (slotView == null) slotView = cardObj.AddComponent<DeckCardSlotView>();
            slotView.Initialize(data, isKing, isInCollection, slotIndex, isShowcaseCard, OnCardClicked);

            if (cardObj.GetComponent<CardTooltipTrigger>() == null)
            {
                cardObj.AddComponent<CardTooltipTrigger>();
            }
            return slotView;
        }

        private static Vector2 GetContainerSize(RectTransform rect, Vector2 fallback)
        {
            Vector2 size = rect.rect.size;
            if (size.x < 50f || size.y < 50f) return fallback;
            return size;
        }

        private static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                GameObject child = parent.GetChild(i).gameObject;
                if (Application.isPlaying)
                {
                    child.SetActive(false);
                    Destroy(child);
                }
                else
                {
                    DestroyImmediate(child);
                }
            }
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            new GameObject("EventSystem (temporal)", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        /// <summary>Lo usan las herramientas de editor al montar la escena GestionMazo.</summary>
        public void SetUp(
            Button exitButton,
            RectTransform activeKingsParent,
            RectTransform deckCardsParent,
            DeckDrawerPanel activeKingsDrawer,
            DeckDrawerPanel allCardsDrawer,
            RectTransform selectionOverlay,
            GameObject leftDimmer,
            GameObject rightDimmer,
            RectTransform leftAnchor,
            RectTransform rightAnchor,
            TextMeshProUGUI cancelHint,
            GameObject prefab,
            List<CardData> defaultKings,
            List<CardData> defaultCards)
        {
            salirButton = exitButton;
            kingsContainer = activeKingsParent;
            deckCardsContainer = deckCardsParent;
            kingsDrawer = activeKingsDrawer;
            deckCardsDrawer = allCardsDrawer;
            selectionLayer = selectionOverlay;
            leftSelectionDimmer = leftDimmer;
            rightSelectionDimmer = rightDimmer;
            leftShowcaseAnchor = leftAnchor;
            rightShowcaseAnchor = rightAnchor;
            cancelHintLabel = cancelHint;
            cardPrefab = prefab;
            defaultActiveKings = defaultKings != null ? new List<CardData>(defaultKings) : new List<CardData>();
            defaultDeckCards = defaultCards != null ? new List<CardData>(defaultCards) : new List<CardData>();
        }
    }
}
