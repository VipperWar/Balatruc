using Balatruc.Core.Cards;
using CraftCards;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Balatruc.Presentation.Cards
{
    /// <summary>
    /// Ventana flotante de ayuda de carta que se muestra junto a cualquier carta del juego
    /// tras 2 segundos de hover o al pulsar clic derecho. Se autocrea en un Canvas Overlay propio
    /// para funcionar en todas las escenas sin quedar recortada por máscaras ni paneles.
    /// </summary>
    public sealed class CardTooltipView : MonoBehaviour
    {
        /// <summary>Tamaño máximo de fuente de la descripción: igual al encabezado "BAZAS" del panel de información de partida.</summary>
        public const float DescriptionMaxFontSize = 21f;

        private const float PanelWidth = 520f;
        private const float PanelHeight = 336f;
        private const float OuterBorder = 3f;
        private const float DividerThickness = 2f;
        private const float TopRowHeight = 70f;
        private const float NameRowHeight = 50f;
        private const float ScreenMargin = 16f;
        private const float CardGap = 18f;
        private const float LiveRefreshInterval = 0.25f;

        // Tokens del Design System de Balatruc
        private static readonly Color ColorTinta = new Color32(0x03, 0x20, 0x27, 0xFF);
        private static readonly Color ColorTintaSuave = new Color32(0x2E, 0x3B, 0x3F, 0xFF);
        private static readonly Color ColorCrema = new Color32(0xFB, 0xEB, 0xC9, 0xFF);
        private static readonly Color ColorMarfil = new Color32(0xFF, 0xF8, 0xEC, 0xFF);
        private static readonly Color ColorEfectoBg = new Color32(0xF5, 0xE8, 0xCE, 0xFF);
        private static readonly Color ColorOro = new Color32(0xF9, 0xAC, 0x13, 0xFF);
        private static readonly Color ColorMadera = new Color32(0x5A, 0x3E, 0x1D, 0xFF);
        private static readonly Color ColorAzulTexto = new Color32(0x0A, 0x6D, 0xAE, 0xFF);
        private static readonly Color ColorVerdeActivo = new Color32(0x4E, 0x8A, 0x3A, 0xFF);
        private static readonly Color ColorVerdeDelta = new Color32(0x2F, 0x6E, 0x22, 0xFF);
        private static readonly Color ColorRojoDelta = new Color32(0xB8, 0x36, 0x1A, 0xFF);
        private static readonly Color ColorGrisInactivo = new Color32(0xC5, 0xC3, 0xBC, 0xFF);

        private sealed class RankCellView
        {
            public Image Background;
            public TextMeshProUGUI NumberText;
            public Image PrimaryIcon;
            public Image SecondaryIcon;
        }

        private static CardTooltipView _instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _instance = null;

        private Canvas _canvas;
        private RectTransform _canvasRect;
        private RectTransform _panelRect;
        private GameObject _panelRoot;

        private GameObject _rankLadderRoot;
        private RankCellView[] _rankCells;
        private GameObject _kingBannerRoot;

        private TextMeshProUGUI _nameText;
        private TextMeshProUGUI _descriptionText;
        private GameObject _activeEffectHeaderObj;
        private TextMeshProUGUI _activeLevelTotalText;
        private TextMeshProUGUI _activeEffectBreakdownText;
        private Image _suitIconImage;
        private TextMeshProUGUI _suitLabelText;

        private CardTooltipTrigger _currentOwner;
        private CardData _currentData;
        private RectTransform _currentTargetRect;
        private float _refreshTimer;
        private readonly Vector3[] _corners = new Vector3[4];

        public static bool IsShowingFor(CardTooltipTrigger owner)
        {
            return _instance != null && _instance._panelRoot != null &&
                   _instance._panelRoot.activeSelf && _instance._currentOwner == owner;
        }

        public static bool IsAnyShowing =>
            _instance != null && _instance._panelRoot != null && _instance._panelRoot.activeSelf;

        public static CardData CurrentDisplayedData =>
            IsAnyShowing ? _instance._currentData : null;

        public static void Show(CardTooltipTrigger owner, CardData data, RectTransform targetRect)
        {
            if (owner == null || data == null || targetRect == null) return;
            EnsureInstance().ShowInternal(owner, data, targetRect);
        }

        public static void Hide(CardTooltipTrigger owner)
        {
            if (_instance == null) return;
            if (owner == null || _instance._currentOwner == owner)
            {
                _instance.HideInternal();
            }
        }

        public static void HideAll()
        {
            if (_instance != null) _instance.HideInternal();
        }

        private static CardTooltipView EnsureInstance()
        {
            if (_instance != null) return _instance;

            var go = new GameObject("[CardTooltipOverlay]");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<CardTooltipView>();
            _instance.BuildUi();
            return _instance;
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            HideInternal();
        }

        private void ShowInternal(CardTooltipTrigger owner, CardData data, RectTransform targetRect)
        {
            _currentOwner = owner;
            _currentData = data;
            _currentTargetRect = targetRect;
            _refreshTimer = 0f;

            RefreshSuitIconsOnLadder();
            ApplyTooltipData(CardTooltipInfoBuilder.Build(data, owner.transform));

            // El overlay vive en DontDestroyOnLoad. Al lanzar una partida, PartidaCartasLauncher apaga los Canvas
            // raíz de las demás escenas, y este también si ya existía (p. ej. tras abrir el mazo o las recompensas):
            // la ficha se activaba pero no se veía. La partida guiada funcionaba porque lo crea dentro de la partida.
            if (_canvas != null && !_canvas.enabled) _canvas.enabled = true;

            _panelRoot.SetActive(true);
            PositionNextToTarget(targetRect);
        }

        private void HideInternal()
        {
            _currentOwner = null;
            _currentData = null;
            _currentTargetRect = null;
            if (_panelRoot != null) _panelRoot.SetActive(false);
        }

        private void LateUpdate()
        {
            if (_panelRoot == null || !_panelRoot.activeSelf) return;

            if (_currentOwner == null || !_currentOwner.isActiveAndEnabled || _currentTargetRect == null || _currentData == null)
            {
                HideInternal();
                return;
            }

            if (_currentOwner.TryGetComponent<CanvasGroup>(out var cg) && cg.alpha < 0.05f)
            {
                HideInternal();
                return;
            }

            PositionNextToTarget(_currentTargetRect);

            _refreshTimer += Time.unscaledDeltaTime;
            if (_refreshTimer >= LiveRefreshInterval)
            {
                _refreshTimer = 0f;
                ApplyTooltipData(CardTooltipInfoBuilder.Build(_currentData, _currentOwner.transform));
            }
        }

        private void ApplyTooltipData(CardTooltipData info)
        {
            if (_rankLadderRoot != null) _rankLadderRoot.SetActive(!info.IsKing);
            if (_kingBannerRoot != null) _kingBannerRoot.SetActive(info.IsKing);

            if (!info.IsKing && _rankCells != null)
            {
                for (int i = 0; i < _rankCells.Length; i++)
                {
                    bool highlighted = i == info.HighlightedRankSlot;
                    _rankCells[i].Background.color = highlighted ? ColorVerdeActivo : ColorGrisInactivo;
                    _rankCells[i].NumberText.color = highlighted ? ColorMarfil : ColorTinta;
                }
            }

            if (_nameText != null) _nameText.text = info.Title ?? string.Empty;
            if (_descriptionText != null) _descriptionText.text = info.Description ?? string.Empty;

            bool showActiveSection = info.HasMatchContext;
            if (_activeEffectHeaderObj != null) _activeEffectHeaderObj.SetActive(showActiveSection);
            if (_activeLevelTotalText != null)
            {
                _activeLevelTotalText.gameObject.SetActive(showActiveSection);
                _activeLevelTotalText.text = showActiveSection ? (info.ActiveLevelTotalText ?? "0") : string.Empty;

                if (info.IsNegativeState || info.ActiveLevelDelta < -0.005f)
                    _activeLevelTotalText.color = ColorRojoDelta;
                else if (info.IsPositiveState || info.ActiveLevelDelta > 0.005f)
                    _activeLevelTotalText.color = ColorVerdeDelta;
                else
                    _activeLevelTotalText.color = ColorTinta;
            }
            if (_activeEffectBreakdownText != null)
            {
                bool hasBreakdown = showActiveSection && !string.IsNullOrWhiteSpace(info.ActiveEffectBreakdown);
                _activeEffectBreakdownText.gameObject.SetActive(hasBreakdown);
                _activeEffectBreakdownText.text = hasBreakdown ? info.ActiveEffectBreakdown : string.Empty;
            }

            if (_suitIconImage != null)
            {
                bool hasSprite = info.SuitSprite != null;
                _suitIconImage.gameObject.SetActive(hasSprite);
                if (hasSprite) _suitIconImage.sprite = info.SuitSprite;
            }

            if (_suitLabelText != null)
            {
                bool hasLabel = !string.IsNullOrWhiteSpace(info.SuitLabel);
                _suitLabelText.gameObject.SetActive(hasLabel);
                _suitLabelText.text = hasLabel ? info.SuitLabel : string.Empty;
            }
        }

        private void PositionNextToTarget(RectTransform targetRect)
        {
            if (_canvasRect == null || _panelRect == null || targetRect == null) return;

            Canvas targetCanvas = targetRect.GetComponentInParent<Canvas>();
            Camera targetCam = null;
            if (targetCanvas != null && targetCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                targetCam = targetCanvas.worldCamera != null ? targetCanvas.worldCamera : Camera.main;
            }

            targetRect.GetWorldCorners(_corners);

            Vector2 minScreen = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 maxScreen = new Vector2(float.MinValue, float.MinValue);
            for (int i = 0; i < 4; i++)
            {
                Vector2 sp = RectTransformUtility.WorldToScreenPoint(targetCam, _corners[i]);
                if (sp.x < minScreen.x) minScreen.x = sp.x;
                if (sp.y < minScreen.y) minScreen.y = sp.y;
                if (sp.x > maxScreen.x) maxScreen.x = sp.x;
                if (sp.y > maxScreen.y) maxScreen.y = sp.y;
            }

            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, minScreen, null, out Vector2 minLocal);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, maxScreen, null, out Vector2 maxLocal);

            Rect bounds = _canvasRect.rect;
            float halfW = PanelWidth * 0.5f;
            float halfH = PanelHeight * 0.5f;

            float rightCandidate = maxLocal.x + CardGap + halfW;
            float leftCandidate = minLocal.x - CardGap - halfW;

            float chosenX;
            if (rightCandidate + halfW <= bounds.xMax - ScreenMargin)
            {
                chosenX = rightCandidate;
            }
            else if (leftCandidate - halfW >= bounds.xMin + ScreenMargin)
            {
                chosenX = leftCandidate;
            }
            else
            {
                float spaceRight = bounds.xMax - maxLocal.x;
                float spaceLeft = minLocal.x - bounds.xMin;
                float preferred = spaceRight >= spaceLeft ? rightCandidate : leftCandidate;
                chosenX = Mathf.Clamp(preferred, bounds.xMin + ScreenMargin + halfW, bounds.xMax - ScreenMargin - halfW);
            }

            float centerY = (minLocal.y + maxLocal.y) * 0.5f;
            float chosenY = Mathf.Clamp(centerY, bounds.yMin + ScreenMargin + halfH, bounds.yMax - ScreenMargin - halfH);

            _panelRect.anchoredPosition = new Vector2(chosenX, chosenY);
        }

        // ------------------------------------------------------------------ Construcción de UI

        private void BuildUi()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            _canvas = canvas;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            canvas.additionalShaderChannels =
                AdditionalCanvasShaderChannels.TexCoord1 |
                AdditionalCanvasShaderChannels.Normal |
                AdditionalCanvasShaderChannels.Tangent;

            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            _canvasRect = (RectTransform)transform;

            // Contenedor raíz del tooltip (sin raycasts para no interferir nunca con el hover de cartas)
            _panelRoot = new GameObject("CardTooltipPanel", typeof(RectTransform), typeof(CanvasGroup));
            _panelRoot.transform.SetParent(transform, false);

            var cg = _panelRoot.GetComponent<CanvasGroup>();
            cg.interactable = false;
            cg.blocksRaycasts = false;

            _panelRect = (RectTransform)_panelRoot.transform;
            _panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            _panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            _panelRect.pivot = new Vector2(0.5f, 0.5f);
            _panelRect.sizeDelta = new Vector2(PanelWidth, PanelHeight);

            // Sombra dura estilo naipe
            var shadow = CreateImage(_panelRect, "Shadow", new Color(0f, 0f, 0f, 0.42f));
            var shadowRect = shadow.rectTransform;
            shadowRect.anchorMin = Vector2.zero;
            shadowRect.anchorMax = Vector2.one;
            shadowRect.offsetMin = new Vector2(7f, -9f);
            shadowRect.offsetMax = new Vector2(7f, -9f);

            // Marco exterior tinta oscura
            var borderImg = CreateImage(_panelRect, "OuterBorder", ColorTinta);
            Stretch(borderImg.rectTransform);

            // Interior con margen de borde
            var innerGo = new GameObject("InnerContent", typeof(RectTransform));
            innerGo.transform.SetParent(_panelRect, false);
            var innerRect = (RectTransform)innerGo.transform;
            innerRect.anchorMin = Vector2.zero;
            innerRect.anchorMax = Vector2.one;
            innerRect.offsetMin = new Vector2(OuterBorder, OuterBorder);
            innerRect.offsetMax = new Vector2(-OuterBorder, -OuterBorder);

            // 1. Franja superior: escalera de 9 rangos del Truc O banner "REY"
            BuildTopStrip(innerRect);

            // Divisor horizontal 1
            CreateHorizontalDivider(innerRect, "Divider_Top", -TopRowHeight);

            // 2. Franja de NOMBRE
            BuildNameRow(innerRect, -(TopRowHeight + DividerThickness));

            // Divisor horizontal 2
            float bodyTopOffset = TopRowHeight + DividerThickness + NameRowHeight;
            CreateHorizontalDivider(innerRect, "Divider_Mid", -bodyTopOffset);

            // 3. Cuerpo inferior: Descripción (izq) + Efecto activo / Palo (der)
            BuildBottomBody(innerRect, bodyTopOffset + DividerThickness);

            RefreshSuitIconsOnLadder();
            _panelRoot.SetActive(false);
        }

        private void BuildTopStrip(RectTransform parent)
        {
            var topArea = CreateContainer(parent, "TopStrip");
            topArea.anchorMin = new Vector2(0f, 1f);
            topArea.anchorMax = new Vector2(1f, 1f);
            topArea.pivot = new Vector2(0.5f, 1f);
            topArea.anchoredPosition = Vector2.zero;
            topArea.sizeDelta = new Vector2(0f, TopRowHeight);

            // 1A. Escalera de 9 casillas (4, 5, 6, 7 C/B, 3, 7 O, 7 E, 1 B, 1 E)
            var ladderRect = CreateContainer(topArea, "RankLadder");
            Stretch(ladderRect);
            _rankLadderRoot = ladderRect.gameObject;

            var ladderBg = ladderRect.gameObject.AddComponent<Image>();
            ladderBg.color = ColorTinta;
            ladderBg.raycastTarget = false;

            string[] labels = { "4", "5", "6", "7", "3", "7", "7", "1", "1" };
            int[] iconCounts = { 0, 0, 0, 2, 0, 1, 1, 1, 1 };
            _rankCells = new RankCellView[labels.Length];

            float step = 1f / labels.Length;
            for (int i = 0; i < labels.Length; i++)
            {
                var cellRect = CreateContainer(ladderRect, $"Cell_{i}_{labels[i]}");
                cellRect.anchorMin = new Vector2(i * step, 0f);
                cellRect.anchorMax = new Vector2((i + 1) * step, 1f);
                cellRect.offsetMin = new Vector2(i == 0 ? 0f : 1f, 0f);
                cellRect.offsetMax = new Vector2(i == labels.Length - 1 ? 0f : -1f, 0f);

                var bg = cellRect.gameObject.AddComponent<Image>();
                bg.color = ColorGrisInactivo;
                bg.raycastTarget = false;

                var cellView = new RankCellView { Background = bg };

                int icons = iconCounts[i];
                if (icons == 0)
                {
                    cellView.NumberText = CreateText(cellRect, "Num", labels[i], 28f, FontStyles.Bold, TextAlignmentOptions.Center, ColorTinta);
                    Stretch(cellView.NumberText.rectTransform);
                }
                else
                {
                    // Número en la mitad superior
                    cellView.NumberText = CreateText(cellRect, "Num", labels[i], 23f, FontStyles.Bold, TextAlignmentOptions.Center, ColorTinta);
                    var numRect = cellView.NumberText.rectTransform;
                    numRect.anchorMin = new Vector2(0f, 0.44f);
                    numRect.anchorMax = new Vector2(1f, 1f);
                    numRect.offsetMin = new Vector2(0f, -2f);
                    numRect.offsetMax = new Vector2(0f, -2f);

                    // Icono(s) de palo en la mitad inferior
                    var iconsRow = CreateContainer(cellRect, "SuitIcons");
                    iconsRow.anchorMin = new Vector2(0f, 0f);
                    iconsRow.anchorMax = new Vector2(1f, 0.46f);
                    iconsRow.offsetMin = new Vector2(2f, 3f);
                    iconsRow.offsetMax = new Vector2(-2f, -1f);

                    if (icons == 1)
                    {
                        cellView.PrimaryIcon = CreateIconImage(iconsRow, "SuitIcon");
                        Stretch(cellView.PrimaryIcon.rectTransform);
                    }
                    else
                    {
                        cellView.PrimaryIcon = CreateIconImage(iconsRow, "SuitIcon_A");
                        var rA = cellView.PrimaryIcon.rectTransform;
                        rA.anchorMin = new Vector2(0f, 0f);
                        rA.anchorMax = new Vector2(0.5f, 1f);
                        rA.offsetMin = new Vector2(0f, 0f);
                        rA.offsetMax = new Vector2(-1f, 0f);

                        cellView.SecondaryIcon = CreateIconImage(iconsRow, "SuitIcon_B");
                        var rB = cellView.SecondaryIcon.rectTransform;
                        rB.anchorMin = new Vector2(0.5f, 0f);
                        rB.anchorMax = new Vector2(1f, 1f);
                        rB.offsetMin = new Vector2(1f, 0f);
                        rB.offsetMax = new Vector2(0f, 0f);
                    }
                }

                _rankCells[i] = cellView;
            }

            // 1B. Franja alternativa cuando es REY
            var kingBg = CreateImage(topArea, "KingBanner", ColorOro);
            Stretch(kingBg.rectTransform);
            _kingBannerRoot = kingBg.gameObject;

            var kingText = CreateText(kingBg.rectTransform, "KingLabel", "REY", 34f, FontStyles.Bold, TextAlignmentOptions.Center, ColorTinta);
            kingText.characterSpacing = 12f;
            Stretch(kingText.rectTransform);
            _kingBannerRoot.SetActive(false);
        }

        private void BuildNameRow(RectTransform parent, float topY)
        {
            var nameBg = CreateImage(parent, "NameRow", ColorCrema);
            var rect = nameBg.rectTransform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, topY);
            rect.sizeDelta = new Vector2(0f, NameRowHeight);

            _nameText = CreateText(rect, "NameText", string.Empty, 24f, FontStyles.Bold, TextAlignmentOptions.Center, ColorTinta);
            _nameText.enableAutoSizing = true;
            _nameText.fontSizeMin = 15f;
            _nameText.fontSizeMax = 24f;
            _nameText.textWrappingMode = TextWrappingModes.NoWrap;
            _nameText.overflowMode = TextOverflowModes.Ellipsis;
            var textRect = _nameText.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(14f, 2f);
            textRect.offsetMax = new Vector2(-14f, -2f);
        }

        private void BuildBottomBody(RectTransform parent, float topInset)
        {
            var body = CreateContainer(parent, "BottomBody");
            body.anchorMin = Vector2.zero;
            body.anchorMax = Vector2.one;
            body.offsetMin = Vector2.zero;
            body.offsetMax = new Vector2(0f, -topInset);

            const float splitX = 0.59f;

            // Columna izquierda: DESCRIPCIÓN (auto-size para rellenar bien el espacio hasta tamaño 'BAZAS' = 21)
            var descBg = CreateImage(body, "DescriptionBox", ColorMarfil);
            var descRect = descBg.rectTransform;
            descRect.anchorMin = new Vector2(0f, 0f);
            descRect.anchorMax = new Vector2(splitX, 1f);
            descRect.offsetMin = Vector2.zero;
            descRect.offsetMax = new Vector2(-DividerThickness * 0.5f, 0f);

            _descriptionText = CreateText(descRect, "DescriptionText", string.Empty, DescriptionMaxFontSize, FontStyles.Normal, TextAlignmentOptions.TopLeft, ColorTintaSuave);
            _descriptionText.enableAutoSizing = true;
            _descriptionText.fontSizeMin = 11f;
            _descriptionText.fontSizeMax = DescriptionMaxFontSize;
            _descriptionText.textWrappingMode = TextWrappingModes.Normal;
            var descTextRect = _descriptionText.rectTransform;
            descTextRect.anchorMin = Vector2.zero;
            descTextRect.anchorMax = Vector2.one;
            descTextRect.offsetMin = new Vector2(14f, 12f);
            descTextRect.offsetMax = new Vector2(-14f, -12f);

            // Divisor vertical
            var vDiv = CreateImage(body, "Divider_Vertical", ColorTinta);
            var vDivRect = vDiv.rectTransform;
            vDivRect.anchorMin = new Vector2(splitX, 0f);
            vDivRect.anchorMax = new Vector2(splitX, 1f);
            vDivRect.pivot = new Vector2(0.5f, 0.5f);
            vDivRect.anchoredPosition = Vector2.zero;
            vDivRect.sizeDelta = new Vector2(DividerThickness, 0f);

            // Columna derecha: EFECTO ACTIVO AHORA (arriba) + PALO (abajo)
            var rightCol = CreateContainer(body, "RightColumn");
            rightCol.anchorMin = new Vector2(splitX, 0f);
            rightCol.anchorMax = new Vector2(1f, 1f);
            rightCol.offsetMin = new Vector2(DividerThickness * 0.5f, 0f);
            rightCol.offsetMax = Vector2.zero;

            const float splitY = 0.36f;

            // Arriba derecha: EFECTO ACTIVO AHORA (gran +/- X + desglose debajo)
            var effectBg = CreateImage(rightCol, "ActiveEffectBox", ColorEfectoBg);
            var effectRect = effectBg.rectTransform;
            effectRect.anchorMin = new Vector2(0f, splitY);
            effectRect.anchorMax = new Vector2(1f, 1f);
            effectRect.offsetMin = new Vector2(0f, DividerThickness * 0.5f);
            effectRect.offsetMax = Vector2.zero;

            var effectHeader = CreateText(effectRect, "ActiveEffectHeader", "EFECTO AHORA", 12.5f, FontStyles.Bold, TextAlignmentOptions.Top, ColorAzulTexto);
            effectHeader.characterSpacing = 1.5f;
            var headerRect = effectHeader.rectTransform;
            headerRect.anchorMin = new Vector2(0f, 1f);
            headerRect.anchorMax = new Vector2(1f, 1f);
            headerRect.pivot = new Vector2(0.5f, 1f);
            headerRect.anchoredPosition = new Vector2(0f, -6f);
            headerRect.sizeDelta = new Vector2(-12f, 18f);
            _activeEffectHeaderObj = effectHeader.gameObject;

            _activeLevelTotalText = CreateText(effectRect, "ActiveLevelTotalText", string.Empty, 38f, FontStyles.Bold, TextAlignmentOptions.Center, ColorTinta);
            _activeLevelTotalText.enableAutoSizing = true;
            _activeLevelTotalText.fontSizeMin = 22f;
            _activeLevelTotalText.fontSizeMax = 38f;
            _activeLevelTotalText.textWrappingMode = TextWrappingModes.NoWrap;
            var totalRect = _activeLevelTotalText.rectTransform;
            totalRect.anchorMin = new Vector2(0f, 0.45f);
            totalRect.anchorMax = new Vector2(1f, 1f);
            totalRect.offsetMin = new Vector2(8f, 0f);
            totalRect.offsetMax = new Vector2(-8f, -24f);

            _activeEffectBreakdownText = CreateText(effectRect, "ActiveEffectBreakdownText", string.Empty, 15.5f, FontStyles.Normal, TextAlignmentOptions.Top, ColorTintaSuave);
            _activeEffectBreakdownText.enableAutoSizing = true;
            _activeEffectBreakdownText.fontSizeMin = 11.5f;
            _activeEffectBreakdownText.fontSizeMax = 15.5f;
            _activeEffectBreakdownText.textWrappingMode = TextWrappingModes.Normal;
            var breakdownRect = _activeEffectBreakdownText.rectTransform;
            breakdownRect.anchorMin = new Vector2(0f, 0f);
            breakdownRect.anchorMax = new Vector2(1f, 0.47f);
            breakdownRect.offsetMin = new Vector2(8f, 6f);
            breakdownRect.offsetMax = new Vector2(-8f, 0f);

            // Divisor horizontal entre Efecto y Palo
            var hDiv = CreateImage(rightCol, "Divider_Right", ColorTinta);
            var hDivRect = hDiv.rectTransform;
            hDivRect.anchorMin = new Vector2(0f, splitY);
            hDivRect.anchorMax = new Vector2(1f, splitY);
            hDivRect.pivot = new Vector2(0.5f, 0.5f);
            hDivRect.anchoredPosition = Vector2.zero;
            hDivRect.sizeDelta = new Vector2(0f, DividerThickness);

            // Abajo derecha: PALO (logo + etiqueta corta)
            var suitBg = CreateImage(rightCol, "SuitBox", ColorMarfil);
            var suitRect = suitBg.rectTransform;
            suitRect.anchorMin = new Vector2(0f, 0f);
            suitRect.anchorMax = new Vector2(1f, splitY);
            suitRect.offsetMin = Vector2.zero;
            suitRect.offsetMax = new Vector2(0f, -DividerThickness * 0.5f);

            _suitIconImage = CreateIconImage(suitRect, "SuitLogo");
            var logoRect = _suitIconImage.rectTransform;
            logoRect.anchorMin = new Vector2(0.15f, 0.30f);
            logoRect.anchorMax = new Vector2(0.85f, 0.94f);
            logoRect.offsetMin = Vector2.zero;
            logoRect.offsetMax = Vector2.zero;

            _suitLabelText = CreateText(suitRect, "SuitLabel", string.Empty, 14f, FontStyles.Bold, TextAlignmentOptions.Center, ColorMadera);
            _suitLabelText.enableAutoSizing = true;
            _suitLabelText.fontSizeMin = 11.5f;
            _suitLabelText.fontSizeMax = 14.5f;
            _suitLabelText.textWrappingMode = TextWrappingModes.NoWrap;
            var suitLblRect = _suitLabelText.rectTransform;
            suitLblRect.anchorMin = new Vector2(0f, 0f);
            suitLblRect.anchorMax = new Vector2(1f, 0.30f);
            suitLblRect.offsetMin = new Vector2(4f, 2f);
            suitLblRect.offsetMax = new Vector2(-4f, 0f);
        }

        private void RefreshSuitIconsOnLadder()
        {
            if (_rankCells == null || _rankCells.Length < 9) return;
            CardTooltipAssets assets = CardTooltipAssets.Instance;
            if (assets == null) return;

            // Slot 3: 7 de Copas y Bastos
            SetIcon(_rankCells[3].PrimaryIcon, assets.GetSuitSprite(Suit.Copas));
            SetIcon(_rankCells[3].SecondaryIcon, assets.GetSuitSprite(Suit.Bastos));
            // Slot 5: 7 de Oros
            SetIcon(_rankCells[5].PrimaryIcon, assets.GetSuitSprite(Suit.Oros));
            // Slot 6: 7 de Espadas
            SetIcon(_rankCells[6].PrimaryIcon, assets.GetSuitSprite(Suit.Espadas));
            // Slot 7: 1 (As) de Bastos
            SetIcon(_rankCells[7].PrimaryIcon, assets.GetSuitSprite(Suit.Bastos));
            // Slot 8: 1 (As) de Espadas
            SetIcon(_rankCells[8].PrimaryIcon, assets.GetSuitSprite(Suit.Espadas));
        }

        private static void SetIcon(Image img, Sprite sprite)
        {
            if (img == null) return;
            img.sprite = sprite;
            img.enabled = sprite != null;
        }

        private static RectTransform CreateContainer(RectTransform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static Image CreateImage(RectTransform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static Image CreateIconImage(RectTransform parent, string name)
        {
            var img = CreateImage(parent, name, Color.white);
            img.preserveAspect = true;
            return img;
        }

        private static void CreateHorizontalDivider(RectTransform parent, string name, float yOffset)
        {
            var div = CreateImage(parent, name, ColorTinta);
            var rect = div.rectTransform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, yOffset);
            rect.sizeDelta = new Vector2(0f, DividerThickness);
        }

        private static TextMeshProUGUI CreateText(
            RectTransform parent,
            string name,
            string text,
            float fontSize,
            FontStyles style,
            TextAlignmentOptions alignment,
            Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset != null) tmp.font = TMP_Settings.defaultFontAsset;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.alignment = alignment;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
