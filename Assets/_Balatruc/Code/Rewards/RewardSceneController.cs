using System;
using System.Collections;
using System.Collections.Generic;
using Balatruc.Deck;
using Balatruc.Presentation.Audio;
using Balatruc.Presentation.Cards;
using Balatruc.Presentation.Hud;
using CraftCards;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Balatruc.Rewards
{
    /// <summary>
    /// Controlador principal de la escena 2D <c>Recompensa</c>.
    /// Orquesta rondas de elección entre X cartas aleatorias o X sobres con Y cartas cada uno,
    /// filtrando por los palos/familias solicitados, reutilizando <see cref="CardRenderer"/>,
    /// <see cref="CardInteraction"/>, <see cref="CardFlipper"/> y el destello de CraftCards,
    /// reproduciendo los mismos efectos de sonido de <c>PartidaCartas</c> vía <see cref="SfxPlayer"/>
    /// y entregando las cartas obtenidas a <see cref="PlayerCardCollection"/>.
    /// </summary>
    public sealed class RewardSceneController : MonoBehaviour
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

        private static readonly Color Oro = new Color32(0xF9, 0xAC, 0x13, 0xFF);

        [Header("Referencias de Escena")]
        [SerializeField] private TextMeshProUGUI titleLabel;
        [SerializeField] private TextMeshProUGUI subtitleLabel;
        [SerializeField] private GameObject roundBadgeContainer;
        [SerializeField] private TextMeshProUGUI roundBadgeLabel;
        [SerializeField] private RectTransform stageContainer;
        [SerializeField] private Image flashOverlay;
        [SerializeField] private Button primaryButton;
        [SerializeField] private TextMeshProUGUI primaryButtonLabel;

        [Header("Assets (CraftCards + Balatruc)")]
        [SerializeField] private GameObject cardPrefab;
        [SerializeField] private Sprite cardBackSprite;
        [SerializeField] private AnimationCurve flashCurve = new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(0.12f, 0.92f),
            new Keyframe(0.55f, 0f));

        [Header("Diseño y Animaciones")]
        [SerializeField, Min(0.3f)] private float maxCardScale = 1.42f;
        [SerializeField, Min(0.3f)] private float maxPackScale = 1.05f;
        [SerializeField] private Vector2 cardSpacing = new Vector2(46f, 34f);
        [SerializeField] private float packSpacing = 54f;
        [SerializeField, Min(0.05f)] private float dealStagger = 0.12f;
        [SerializeField, Min(0.1f)] private float flipDuration = 0.36f;

        [Header("Previsualización en Editor (si se abre Recompensa sola)")]
        [SerializeField] private RewardSetup standalonePreviewSetup = new RewardSetup
        {
            mode = RewardMode.ChooseBoosterPack,
            packsToOffer = 3,
            cardsPerPack = 3,
            showPackSuit = true,
            rounds = 2,
            grantToCollection = false
        };

        private sealed class RewardCardClickRelay : MonoBehaviour, IPointerClickHandler
        {
            private Action _onClick;
            private bool _clickable;

            public void Bind(Action onClick, bool clickable)
            {
                _onClick = onClick;
                _clickable = clickable;
            }

            public void SetClickable(bool clickable) => _clickable = clickable;

            public void OnPointerClick(PointerEventData eventData)
            {
                if (!_clickable || eventData == null || eventData.button != PointerEventData.InputButton.Left) return;
                _onClick?.Invoke();
            }
        }

        private sealed class OfferedCardEntry
        {
            public CardData Data;
            public GameObject Root;
            public RectTransform Rect;
            public CardInteraction Interaction;
            public RewardCardClickRelay ClickRelay;
            public CardFlipper Flipper;
            public CanvasGroup CanvasGroup;
            public Image SelectionOutline;
            public Vector2 TargetPos;
            public float TargetScale;
            public bool Selected;
        }

        private RewardSetup _activeSetup;
        private List<RewardRoundConfig> _rounds = new List<RewardRoundConfig>();
        private IReadOnlyList<CardData> _catalogCards;
        private System.Random _rng;

        private int _currentRoundIndex;
        private bool _roundBusy;
        private bool _waitingPackContinue;
        private bool _hasFinishedAllRounds;
        private int _remainingPicksInRound;

        private readonly List<CardData> _allGrantedCards = new List<CardData>();
        private readonly List<CardData> _currentRoundPickedCards = new List<CardData>();
        private readonly List<OfferedCardEntry> _activeCardEntries = new List<OfferedCardEntry>();
        private readonly List<RewardBoosterPackView> _activePacks = new List<RewardBoosterPackView>();

        private void Awake()
        {
            EnsureEventSystem();
        }

        private void OnEnable()
        {
            if (primaryButton != null) primaryButton.onClick.AddListener(OnPrimaryButtonClicked);
        }

        private void OnDisable()
        {
            if (primaryButton != null) primaryButton.onClick.RemoveListener(OnPrimaryButtonClicked);
            CleanupCardListeners();
        }

        private void Start()
        {
            SetFlashAlpha(0f);

            _activeSetup = RewardSceneLauncher.PendingSetup ?? standalonePreviewSetup ?? RewardSetup.CreateCardChoice();
            _rounds = _activeSetup.BuildRounds();
            _catalogCards = ResolveCatalog(_activeSetup);
            _rng = _activeSetup.Seed.HasValue
                ? new System.Random(_activeSetup.Seed.Value)
                : new System.Random(Environment.TickCount ^ UnityEngine.Random.Range(int.MinValue, int.MaxValue));

            _allGrantedCards.Clear();
            _currentRoundIndex = 0;
            _hasFinishedAllRounds = false;

            if (_rounds.Count == 0 || _catalogCards == null || _catalogCards.Count == 0)
            {
                Debug.LogWarning("[RewardSceneController] No hay rondas o catálogo de cartas disponible.");
                FinishAllRounds();
                return;
            }

            StartRound(0);
        }

        // ------------------------------------------------------------------ Flujo de Rondas

        private void StartRound(int index)
        {
            StopAllCoroutines();
            SetFlashAlpha(0f);
            ClearStage();

            _currentRoundIndex = index;
            _roundBusy = true;
            _waitingPackContinue = false;
            _currentRoundPickedCards.Clear();

            RewardRoundConfig round = _rounds[index];
            UpdateRoundBadge();

            if (primaryButton != null) primaryButton.gameObject.SetActive(false);

            if (round.mode == RewardMode.ChooseBoosterPack)
            {
                StartCoroutine(PresentBoosterPacksRoutine(round));
            }
            else
            {
                StartCoroutine(PresentCardChoicesRoutine(round));
            }
        }

        private IEnumerator PresentCardChoicesRoutine(RewardRoundConfig round)
        {
            List<CardData> offered = RewardCardPool.BuildCardChoices(round, _catalogCards, _rng);
            if (offered.Count == 0)
            {
                AdvanceToNextRoundOrFinish();
                yield break;
            }

            _remainingPicksInRound = Mathf.Clamp(round.cardsToPick, 1, offered.Count);

            SetHeader(
                !string.IsNullOrWhiteSpace(round.titleOverride)
                    ? round.titleOverride
                    : (_remainingPicksInRound > 1 ? $"ELIGE {_remainingPicksInRound} CARTAS" : "ELIGE UNA CARTA"),
                _remainingPicksInRound > 1
                    ? $"Selecciona {_remainingPicksInRound} cartas para añadir a tu colección"
                    : "Pulsa la carta que quieras añadir a tu colección");

            SfxPlayer.PlayCardShuffle();
            yield return new WaitForSecondsRealtime(0.16f);

            yield return StartCoroutine(SpawnAndRevealCardsRoutine(
                offered,
                originAnchoredPos: new Vector2(0f, -140f),
                clickable: true));

            _roundBusy = false;
        }

        private IEnumerator PresentBoosterPacksRoutine(RewardRoundConfig round)
        {
            List<RewardPackOffer> offers = RewardCardPool.BuildPackOffers(
                round,
                _catalogCards,
                _rng,
                CardTooltipAssets.Instance);

            if (offers.Count == 0)
            {
                AdvanceToNextRoundOrFinish();
                yield break;
            }

            SetHeader(
                !string.IsNullOrWhiteSpace(round.titleOverride)
                    ? round.titleOverride
                    : (offers.Count == 1 ? "ABRE TU SOBRE" : "ELIGE UN SOBRE"),
                offers.Count == 1
                    ? "Arrastra la pestaña superior o pulsa el sobre para abrirlo"
                    : "Elige un sobre y arrastra su pestaña (o púlsalo) para abrirlo");

            SfxPlayer.PlayCardShuffle();
            yield return new WaitForSecondsRealtime(0.15f);

            Vector2 stageSize = GetStageSize();
            int count = offers.Count;
            float availW = Mathf.Max(200f, stageSize.x - 120f - packSpacing * Mathf.Max(0, count - 1));
            float availH = Mathf.Max(200f, stageSize.y - 80f);
            float scaleW = availW / (count * RewardBoosterPackView.ReferenceSize.x);
            float scaleH = availH / RewardBoosterPackView.ReferenceSize.y;
            float packScale = Mathf.Clamp(Mathf.Min(maxPackScale, scaleW, scaleH), 0.45f, maxPackScale);

            float packW = RewardBoosterPackView.ReferenceSize.x * packScale;
            float totalW = count * packW + Mathf.Max(0, count - 1) * packSpacing;
            float startX = -totalW * 0.5f + packW * 0.5f;

            for (int i = 0; i < count; i++)
            {
                RewardBoosterPackView pack = RewardBoosterPackView.Create(
                    stageContainer,
                    offers[i],
                    i,
                    OnPackOpened);
                pack.SetLocked(true);

                float x = startX + i * (packW + packSpacing);
                Vector2 targetPos = new Vector2(x, 0f);
                pack.SetBaseTransform(targetPos, packScale);
                pack.transform.localScale = Vector3.zero;
                _activePacks.Add(pack);

                StartCoroutine(PopScaleRoutine(pack.transform, new Vector3(packScale, packScale, 1f), 0.24f));
                SfxPlayer.PlayDealCard(pitch: 0.96f + i * 0.04f, pitchJitter: 0.02f);
                yield return new WaitForSecondsRealtime(0.10f);
            }

            yield return new WaitForSecondsRealtime(0.18f);

            for (int i = 0; i < _activePacks.Count; i++)
            {
                if (_activePacks[i] != null) _activePacks[i].SetLocked(false);
            }

            _roundBusy = false;
        }

        private void OnPackOpened(RewardBoosterPackView openedPack)
        {
            if (_roundBusy || openedPack == null || openedPack.Offer == null) return;
            _roundBusy = true;

            // Bloquear y desvanecer el resto de sobres
            for (int i = 0; i < _activePacks.Count; i++)
            {
                RewardBoosterPackView other = _activePacks[i];
                if (other == null || other == openedPack) continue;
                other.SetLocked(true);
                other.FadeOut(0.22f);
            }

            StartCoroutine(OpenPackRevealRoutine(openedPack));
        }

        private IEnumerator OpenPackRevealRoutine(RewardBoosterPackView openedPack)
        {
            RewardRoundConfig round = _rounds[_currentRoundIndex];
            RewardPackOffer offer = openedPack.Offer;
            Vector2 packOrigin = openedPack.RectTransform != null
                ? openedPack.RectTransform.anchoredPosition
                : Vector2.zero;

            SfxPlayer.PlayCardShuffle();
            StartCoroutine(FlashRoutine());

            yield return new WaitForSecondsRealtime(0.20f);

            List<CardData> cards = offer.Cards;
            if (cards == null || cards.Count == 0)
            {
                AdvanceToNextRoundOrFinish();
                yield break;
            }

            bool pickSubset = round.cardsToPickFromPack > 0 && round.cardsToPickFromPack < cards.Count;
            if (pickSubset)
            {
                _remainingPicksInRound = round.cardsToPickFromPack;
                SetHeader(
                    _remainingPicksInRound == 1 ? "ELIGE UNA CARTA DEL SOBRE" : $"ELIGE {_remainingPicksInRound} CARTAS DEL SOBRE",
                    offer.ShowSuit
                        ? $"Sobre de {offer.DisplayLabel} · Selecciona {_remainingPicksInRound} {( _remainingPicksInRound == 1 ? "carta" : "cartas" )}"
                        : $"Selecciona {_remainingPicksInRound} {( _remainingPicksInRound == 1 ? "carta" : "cartas" )} del sobre");
            }
            else
            {
                string suitTag = offer.ShowSuit ? $"Sobre de {offer.DisplayLabel}" : "Sobre abierto";
                SetHeader(
                    "¡NUEVAS CARTAS!",
                    $"{suitTag} · Recibes {(cards.Count == 1 ? "esta carta" : $"estas {cards.Count} cartas")} para tu colección");
            }

            yield return StartCoroutine(SpawnAndRevealCardsRoutine(
                cards,
                originAnchoredPos: packOrigin,
                clickable: pickSubset));

            if (pickSubset)
            {
                _roundBusy = false;
            }
            else
            {
                // El jugador se queda TODAS las cartas del sobre y confirma con el botón principal
                _currentRoundPickedCards.Clear();
                _currentRoundPickedCards.AddRange(cards);
                _waitingPackContinue = true;
                _roundBusy = false;

                if (primaryButton != null)
                {
                    primaryButton.gameObject.SetActive(true);
                    primaryButton.interactable = true;
                }
                if (primaryButtonLabel != null)
                {
                    bool hasMoreRounds = _currentRoundIndex + 1 < _rounds.Count;
                    primaryButtonLabel.text = hasMoreRounds ? "Recoger y continuar" : "Recoger cartas";
                }
            }
        }

        // ------------------------------------------------------------------ Creación y Revelado de Cartas (CraftCards)

        private IEnumerator SpawnAndRevealCardsRoutine(List<CardData> cards, Vector2 originAnchoredPos, bool clickable)
        {
            CleanupCardListeners();
            _activeCardEntries.Clear();

            if (cardPrefab == null)
            {
                Debug.LogError("[RewardSceneController] Falta cardPrefab (Card_Template.prefab).");
                yield break;
            }

            Vector2 area = GetStageSize();
            int count = cards.Count;
            ComputeCardGrid(count, area, out int cols, out int rows, out float scale);

            float cardW = CardReferenceSize.x * scale;
            float cardH = CardReferenceSize.y * scale;
            float totalH = rows * cardH + Mathf.Max(0, rows - 1) * cardSpacing.y;
            float startY = totalH * 0.5f - cardH * 0.5f;

            for (int i = 0; i < count; i++)
            {
                int row = i / cols;
                int col = i % cols;
                int itemsInRow = (row == rows - 1) ? (count - row * cols) : cols;
                float rowW = itemsInRow * cardW + Mathf.Max(0, itemsInRow - 1) * cardSpacing.x;
                float startX = -rowW * 0.5f + cardW * 0.5f;

                Vector2 targetPos = new Vector2(
                    startX + col * (cardW + cardSpacing.x),
                    startY - row * (cardH + cardSpacing.y));

                OfferedCardEntry entry = SpawnRewardCard(cards[i], i, originAnchoredPos, targetPos, scale, clickable);
                _activeCardEntries.Add(entry);

                // Desplazar desde el origen (centro o sobre) hacia su posición final y girar con CardFlipper
                StartCoroutine(DealAndFlipCardRoutine(entry, originAnchoredPos, targetPos, scale, flipDelay: 0.16f));
                SfxPlayer.PlayDealCard(pitch: 0.97f + i * 0.03f, pitchJitter: 0.02f);

                if (i + 1 < count)
                {
                    yield return new WaitForSecondsRealtime(dealStagger);
                }
            }

            yield return new WaitForSecondsRealtime(0.24f + flipDuration);

            // Habilitar hover (CraftCards CardInteraction) y clic una vez reveladas todas sin interferir con CardFlipper
            for (int i = 0; i < _activeCardEntries.Count; i++)
            {
                OfferedCardEntry entry = _activeCardEntries[i];
                if (entry.CanvasGroup != null) entry.CanvasGroup.blocksRaycasts = true;
                if (entry.Interaction != null)
                {
                    entry.Interaction.BaseSortingOrder = 10 + i;
                    entry.Interaction.HoverSortingOrder = 40;
                    entry.Interaction.ConfigureAsPassiveHoverCard();
                    entry.Interaction.enabled = true;
                }
                if (entry.ClickRelay != null)
                {
                    entry.ClickRelay.SetClickable(clickable);
                }
            }
        }

        private OfferedCardEntry SpawnRewardCard(
            CardData data,
            int index,
            Vector2 startPos,
            Vector2 targetPos,
            float scale,
            bool clickable)
        {
            GameObject cardObj = Instantiate(cardPrefab, stageContainer, false);
            cardObj.name = $"Carta_Recompensa_{index + 1:00}_{(data != null ? data.cardName : "Null")}";

            var rect = cardObj.GetComponent<RectTransform>();
            if (rect != null)
            {
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = CardReferenceSize;
                rect.anchoredPosition = startPos;
                rect.localRotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(-18f, 18f));
                rect.localScale = Vector3.zero;
            }

            if (cardObj.TryGetComponent<CardRenderer>(out var renderer))
            {
                renderer.FullArtSize = CardFullArtSize;
                renderer.Initialize(data);
            }

            // Desactivar CardInteraction mientras dura el reparto + giro 3D de CardFlipper para que no sobrescriba Visuals.localRotation
            CardInteraction interaction = cardObj.GetComponent<CardInteraction>();
            if (interaction != null)
            {
                interaction.SkipSpawnAnimation = true;
                interaction.UseHandLayoutPosition = false;
                interaction.BaseSortingOrder = 10 + index;
                interaction.HoverSortingOrder = 40;
                interaction.enabled = false;
            }

            if (cardObj.TryGetComponent<Canvas>(out var cardCanvas))
            {
                cardCanvas.overrideSorting = true;
                cardCanvas.sortingOrder = 10 + index;
            }

            var group = cardObj.GetComponent<CanvasGroup>();
            if (group != null)
            {
                group.alpha = 1f;
                group.blocksRaycasts = false; // se habilita tras el volteo
            }

            // Limpiar elementos no usados de CraftCards (idéntico a PartidaCartas y GestionMazo)
            Transform visuals = cardObj.transform.Find("Visuals");
            Image selectionOutline = null;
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
                        shadowImg.color = new Color(0f, 0f, 0f, 0.58f);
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
                    if (elem != null) elem.gameObject.SetActive(false);
                }

                // Marco dorado de selección alrededor de la ilustración (se activa al elegir la carta)
                var outlineGo = new GameObject("Marco_Seleccion", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                outlineGo.transform.SetParent(visuals, false);
                var outlineRect = (RectTransform)outlineGo.transform;
                outlineRect.anchorMin = new Vector2(0.5f, 0.5f);
                outlineRect.anchorMax = new Vector2(0.5f, 0.5f);
                outlineRect.pivot = new Vector2(0.5f, 0.5f);
                outlineRect.sizeDelta = CardReferenceSize + new Vector2(16f, 16f);
                selectionOutline = outlineGo.GetComponent<Image>();
                selectionOutline.sprite = RoundedSprite.Frame(14, 5);
                selectionOutline.type = Image.Type.Sliced;
                selectionOutline.color = Oro;
                selectionOutline.raycastTarget = false;
                outlineGo.SetActive(false);
            }

            // Reutilizar CardFlipper de CraftCards con el reverso español de Balatruc
            CardFlipper flipper = cardObj.GetComponent<CardFlipper>();
            if (flipper == null) flipper = cardObj.AddComponent<CardFlipper>();
            if (cardBackSprite != null)
            {
                flipper.Configure(cardBackSprite, flipDuration);
                flipper.SetupFaceDown();
            }

            // Tooltip de Balatruc (hover 2s o clic derecho)
            if (cardObj.GetComponent<CardTooltipTrigger>() == null)
            {
                cardObj.AddComponent<CardTooltipTrigger>();
            }

            var clickRelay = cardObj.AddComponent<RewardCardClickRelay>();
            var entry = new OfferedCardEntry
            {
                Data = data,
                Root = cardObj,
                Rect = rect,
                Interaction = interaction,
                ClickRelay = clickRelay,
                Flipper = flipper,
                CanvasGroup = group,
                SelectionOutline = selectionOutline,
                TargetPos = targetPos,
                TargetScale = scale,
                Selected = false
            };
            clickRelay.Bind(() => OnRewardCardClicked(entry), clickable: false);
            return entry;
        }

        private IEnumerator DealAndFlipCardRoutine(
            OfferedCardEntry entry,
            Vector2 startPos,
            Vector2 targetPos,
            float targetScale,
            float flipDelay)
        {
            if (entry == null || entry.Rect == null) yield break;

            Quaternion startRot = entry.Rect.localRotation;
            float moveDuration = 0.28f;
            float elapsed = 0f;
            bool flipped = false;

            while (elapsed < moveDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / moveDuration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);

                entry.Rect.anchoredPosition = Vector2.LerpUnclamped(startPos, targetPos, eased);
                entry.Rect.localRotation = Quaternion.Slerp(startRot, Quaternion.identity, eased);
                float s = Mathf.Lerp(0.15f, targetScale, eased);
                entry.Rect.localScale = new Vector3(s, s, 1f);

                if (!flipped && elapsed >= flipDelay && entry.Flipper != null && cardBackSprite != null)
                {
                    flipped = true;
                    entry.Flipper.Flip();
                }

                yield return null;
            }

            entry.Rect.anchoredPosition = targetPos;
            entry.Rect.localRotation = Quaternion.identity;
            entry.Rect.localScale = new Vector3(targetScale, targetScale, 1f);

            if (!flipped && entry.Flipper != null && cardBackSprite != null)
            {
                entry.Flipper.Flip();
            }
        }

        // ------------------------------------------------------------------ Selección de Cartas y Botones

        private void OnRewardCardClicked(OfferedCardEntry entry)
        {
            if (_roundBusy || _waitingPackContinue || entry == null || entry.Selected) return;

            entry.Selected = true;
            _currentRoundPickedCards.Add(entry.Data);
            _remainingPicksInRound = Mathf.Max(0, _remainingPicksInRound - 1);

            SfxPlayer.PlayTossCard(pitch: 1.02f, pitchJitter: 0.04f);

            if (entry.SelectionOutline != null) entry.SelectionOutline.gameObject.SetActive(true);
            if (entry.ClickRelay != null) entry.ClickRelay.SetClickable(false);

            if (_remainingPicksInRound > 0)
            {
                if (subtitleLabel != null)
                {
                    subtitleLabel.text = _remainingPicksInRound == 1
                        ? "Te falta elegir 1 carta más"
                        : $"Te faltan elegir {_remainingPicksInRound} cartas más";
                }
                return;
            }

            StartCoroutine(ConfirmCardSelectionRoutine());
        }

        private IEnumerator ConfirmCardSelectionRoutine()
        {
            _roundBusy = true;

            // Desvanecer las cartas no seleccionadas (inspirado en CraftCards.Demo.UpgradeScreenController)
            for (int i = 0; i < _activeCardEntries.Count; i++)
            {
                OfferedCardEntry entry = _activeCardEntries[i];
                if (entry.ClickRelay != null) entry.ClickRelay.SetClickable(false);
                if (entry.Interaction != null)
                {
                    entry.Interaction.IsClickable = false;
                    entry.Interaction.IsHoverable = false;
                }
                if (entry.CanvasGroup != null) entry.CanvasGroup.blocksRaycasts = false;

                if (!entry.Selected && entry.CanvasGroup != null)
                {
                    entry.CanvasGroup.alpha = 0.25f;
                }
                else if (entry.Selected && entry.Rect != null)
                {
                    StartCoroutine(PopScaleRoutine(entry.Rect, Vector3.one * (entry.TargetScale * 1.12f), 0.18f));
                }
            }

            yield return new WaitForSecondsRealtime(0.55f);

            CommitCurrentRoundCards();
            AdvanceToNextRoundOrFinish();
        }

        private void OnPrimaryButtonClicked()
        {
            if (_roundBusy) return;

            if (_waitingPackContinue)
            {
                SfxPlayer.PlayTossCard(pitch: 1.05f, pitchJitter: 0.03f);
                _waitingPackContinue = false;
                CommitCurrentRoundCards();
                AdvanceToNextRoundOrFinish();
                return;
            }

            if (_hasFinishedAllRounds && !RewardSceneLauncher.IsActive)
            {
                // En modo previsualización directa de la escena en Editor, permite volver a probar las rondas
                SfxPlayer.PlayButtonClick();
                _allGrantedCards.Clear();
                _hasFinishedAllRounds = false;
                StartRound(0);
            }
        }

        private void CommitCurrentRoundCards()
        {
            for (int i = 0; i < _currentRoundPickedCards.Count; i++)
            {
                if (_currentRoundPickedCards[i] != null)
                {
                    _allGrantedCards.Add(_currentRoundPickedCards[i]);
                }
            }
            _currentRoundPickedCards.Clear();
        }

        private void AdvanceToNextRoundOrFinish()
        {
            int nextIndex = _currentRoundIndex + 1;
            if (nextIndex < _rounds.Count)
            {
                StartRound(nextIndex);
            }
            else
            {
                FinishAllRounds();
            }
        }

        private void FinishAllRounds()
        {
            if (_hasFinishedAllRounds) return;
            _hasFinishedAllRounds = true;
            _roundBusy = true;

            if (_allGrantedCards.Count > 0)
            {
                SfxPlayer.PlayHandVictory();
                if (_activeSetup != null && _activeSetup.grantToCollection)
                {
                    PlayerCardCollection.GiveCards(_allGrantedCards);
                }
            }

            if (RewardSceneLauncher.IsActive)
            {
                RewardSceneLauncher.Complete(_allGrantedCards);
            }
            else
            {
                // Escena abierta directamente en Editor: mostrar resumen y botón para repetir prueba
                ClearStage();
                SetHeader(
                    "RECOMPENSA COMPLETADA",
                    $"Has obtenido {_allGrantedCards.Count} {(_allGrantedCards.Count == 1 ? "carta" : "cartas")} (modo prueba directa de escena)");
                if (roundBadgeContainer != null) roundBadgeContainer.SetActive(false);
                if (primaryButton != null)
                {
                    primaryButton.gameObject.SetActive(true);
                    primaryButton.interactable = true;
                }
                if (primaryButtonLabel != null) primaryButtonLabel.text = "Repetir prueba";
                _roundBusy = false;
            }
        }

        // ------------------------------------------------------------------ Auxiliares UI y Animación

        private void SetHeader(string title, string subtitle)
        {
            if (titleLabel != null) titleLabel.text = title ?? string.Empty;
            if (subtitleLabel != null) subtitleLabel.text = subtitle ?? string.Empty;
        }

        private void UpdateRoundBadge()
        {
            bool showBadge = _rounds.Count > 1;
            if (roundBadgeContainer != null) roundBadgeContainer.SetActive(showBadge);
            if (showBadge && roundBadgeLabel != null)
            {
                roundBadgeLabel.text = $"RONDA {_currentRoundIndex + 1} / {_rounds.Count}";
            }
        }

        private void ComputeCardGrid(int count, Vector2 area, out int bestCols, out int bestRows, out float bestScale)
        {
            bestCols = Mathf.Max(1, count);
            bestRows = 1;
            bestScale = 0.5f;

            float safeW = Mathf.Max(200f, area.x - 100f);
            float safeH = Mathf.Max(200f, area.y - 60f);

            // Hasta 5 cartas intentamos una sola fila; con más cartas buscamos el mejor grid
            int minCols = count <= 5 ? count : 2;
            int maxCols = Mathf.Min(count, 6);

            float topScale = 0f;
            for (int cols = minCols; cols <= maxCols; cols++)
            {
                int rows = Mathf.CeilToInt((float)count / cols);
                float availW = safeW - cardSpacing.x * Mathf.Max(0, cols - 1);
                float availH = safeH - cardSpacing.y * Mathf.Max(0, rows - 1);
                if (availW <= 0f || availH <= 0f) continue;

                float scaleW = availW / (cols * CardReferenceSize.x);
                float scaleH = availH / (rows * CardReferenceSize.y);
                float candidate = Mathf.Min(maxCardScale, scaleW, scaleH);

                if (candidate > topScale + 0.0001f)
                {
                    topScale = candidate;
                    bestCols = cols;
                    bestRows = rows;
                }
            }

            bestScale = Mathf.Clamp(topScale, 0.35f, maxCardScale);
        }

        private Vector2 GetStageSize()
        {
            if (stageContainer == null) return new Vector2(1720f, 660f);
            Vector2 size = stageContainer.rect.size;
            return (size.x < 100f || size.y < 100f) ? new Vector2(1720f, 660f) : size;
        }

        private IEnumerator FlashRoutine()
        {
            if (flashOverlay == null) yield break;
            float duration = 0.55f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float alpha = flashCurve != null ? flashCurve.Evaluate(elapsed) : Mathf.Clamp01(1f - elapsed / duration);
                SetFlashAlpha(alpha);
                yield return null;
            }
            SetFlashAlpha(0f);
        }

        private void SetFlashAlpha(float alpha)
        {
            if (flashOverlay == null) return;
            Color c = flashOverlay.color;
            c.a = Mathf.Clamp01(alpha);
            flashOverlay.color = c;
        }

        private static IEnumerator PopScaleRoutine(Transform target, Vector3 targetScale, float duration)
        {
            if (target == null) yield break;
            Vector3 startScale = target.localScale;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                // Ease-out-back suave (Design System §9)
                float c1 = 1.70158f;
                float c3 = c1 + 1f;
                float eased = 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
                target.localScale = Vector3.LerpUnclamped(startScale, targetScale, eased);
                yield return null;
            }
            target.localScale = targetScale;
        }

        private void ClearStage()
        {
            CleanupCardListeners();
            _activeCardEntries.Clear();
            _activePacks.Clear();

            if (stageContainer == null) return;
            for (int i = stageContainer.childCount - 1; i >= 0; i--)
            {
                GameObject child = stageContainer.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
        }

        private void CleanupCardListeners()
        {
            for (int i = 0; i < _activeCardEntries.Count; i++)
            {
                if (_activeCardEntries[i]?.ClickRelay != null)
                {
                    _activeCardEntries[i].ClickRelay.SetClickable(false);
                }
            }
        }

        private static IReadOnlyList<CardData> ResolveCatalog(RewardSetup setup)
        {
            if (setup?.CustomCatalogOverride != null && setup.CustomCatalogOverride.Count > 0)
            {
                return setup.CustomCatalogOverride;
            }

            CardDataCatalog catalog = CardDataCatalog.Instance;
            return catalog != null ? catalog.Cards : Array.Empty<CardData>();
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            new GameObject("EventSystem (temporal)", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        /// <summary>Lo usa el editor (<c>RewardSceneSetup</c>) al montar la escena Recompensa.</summary>
        public void SetUp(
            TextMeshProUGUI title,
            TextMeshProUGUI subtitle,
            GameObject roundBadge,
            TextMeshProUGUI roundBadgeText,
            RectTransform stage,
            Image flash,
            Button primaryBtn,
            TextMeshProUGUI primaryBtnLabel,
            GameObject cardTemplatePrefab,
            Sprite backSprite)
        {
            titleLabel = title;
            subtitleLabel = subtitle;
            roundBadgeContainer = roundBadge;
            roundBadgeLabel = roundBadgeText;
            stageContainer = stage;
            flashOverlay = flash;
            primaryButton = primaryBtn;
            primaryButtonLabel = primaryBtnLabel;
            cardPrefab = cardTemplatePrefab;
            cardBackSprite = backSprite;
        }
    }
}
