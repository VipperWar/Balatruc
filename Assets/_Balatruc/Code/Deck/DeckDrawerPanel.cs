using System;
using Balatruc.Presentation.Audio;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Balatruc.Deck
{
    /// <summary>
    /// Panel desplegable independiente que se levanta desde la parte inferior sobre las cartas.
    /// Al abrirse, el panel (azul-gris claro) sube sin llegar al tope superior de la pantalla y el botón
    /// marrón (madera) acompaña el borde superior del panel para servir ahora como botón de cierre.
    /// Incluye un <see cref="ScrollRect"/> con recorte <see cref="RectMask2D"/> para mostrar todas las cartas
    /// de la colección del jugador (incluso repetidas) sin límite de cantidad.
    /// </summary>
    public sealed class DeckDrawerPanel : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] private RectTransform drawerArea;
        [SerializeField] private RectTransform panelBody;
        [SerializeField] private RectTransform toggleButtonRect;
        [SerializeField] private Button toggleButton;
        [SerializeField] private TextMeshProUGUI toggleButtonLabel;

        [Header("Contenido Desplazable")]
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private RectTransform viewportRect;
        [SerializeField] private RectTransform scrollContent;
        [SerializeField] private TextMeshProUGUI emptyLabel;

        [Header("Textos")]
        [SerializeField] private string closedLabel = "Cartas";
        [SerializeField] private string openLabel = "Cerrar";

        [Header("Animación")]
        [SerializeField, Min(1f)] private float animationSpeed = 12f;
        [SerializeField, Min(0f)] private float closedButtonBottomOffset = 16f;

        /// <summary>Indica si el panel desplegable está abierto (o abriéndose).</summary>
        public bool IsOpen { get; private set; }

        /// <summary>Indica si el contenido excede el alto del panel y por tanto se puede hacer scroll.</summary>
        public bool CanScroll { get; private set; }

        /// <summary>Indica si el botón del desplegable está bloqueado temporalmente (p. ej. durante un intercambio).</summary>
        public bool IsLocked { get; private set; }

        /// <summary>Se dispara cuando el usuario pulsa manualmente el botón del desplegable.</summary>
        public event Action<DeckDrawerPanel> UserToggled;

        /// <summary>Contenedor raíz del cuerpo azul-gris del desplegable.</summary>
        public RectTransform ContentRoot => panelBody;

        /// <summary>Contenedor interior desplazable donde se instancian las cartas de la colección.</summary>
        public RectTransform ScrollContent => scrollContent != null ? scrollContent : panelBody;

        /// <summary>Área visible (viewport) del scroll.</summary>
        public RectTransform ViewportRect => viewportRect != null ? viewportRect : panelBody;

        private float _progress;
        private float _targetProgress;
        private bool _scrollAllowedByCount = true;

        private void Awake()
        {
            if (drawerArea == null) drawerArea = transform as RectTransform;
            EnsureViewportReceivesScroll();
        }

        private void OnEnable()
        {
            if (toggleButton != null)
            {
                toggleButton.onClick.AddListener(Toggle);
            }
            ApplyImmediate(IsOpen);
            UpdateScrollability();
        }

        private void OnRectTransformDimensionsChange()
        {
            if (isActiveAndEnabled)
            {
                UpdateScrollability();
            }
        }

        private void OnDisable()
        {
            if (toggleButton != null)
            {
                toggleButton.onClick.RemoveListener(Toggle);
            }
        }

        private void Update()
        {
            if (Mathf.Approximately(_progress, _targetProgress)) return;

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float t = 1f - Mathf.Exp(-animationSpeed * dt);
            _progress = Mathf.Lerp(_progress, _targetProgress, t);

            if (Mathf.Abs(_progress - _targetProgress) < 0.002f)
            {
                _progress = _targetProgress;
            }

            ApplyVisuals(_progress);
        }

        /// <summary>Alterna entre abierto y cerrado de forma independiente.</summary>
        public void Toggle()
        {
            if (IsLocked) return;
            SfxPlayer.PlayDealCard(pitch: IsOpen ? 0.94f : 1.04f, pitchJitter: 0.03f);
            UserToggled?.Invoke(this);
            SetOpen(!IsOpen);
        }

        /// <summary>Bloquea o desbloquea la interacción manual con el botón del desplegable.</summary>
        public void SetLocked(bool locked)
        {
            IsLocked = locked;
            if (toggleButton != null)
            {
                toggleButton.interactable = !locked;
            }
        }

        /// <summary>Abre o cierra el panel con animación suave.</summary>
        public void SetOpen(bool open, bool resetScroll = true)
        {
            IsOpen = open;
            _targetProgress = open ? 1f : 0f;
            UpdateButtonLabel();
            UpdateScrollability();
            if (open && resetScroll) ResetScrollToTop();
        }

        /// <summary>Aplica el estado abierto/cerrado inmediatamente sin animación.</summary>
        public void ApplyImmediate(bool open)
        {
            IsOpen = open;
            _progress = open ? 1f : 0f;
            _targetProgress = _progress;
            UpdateButtonLabel();
            ApplyVisuals(_progress);
            UpdateScrollability();
            if (open) ResetScrollToTop();
        }

        /// <summary>Muestra u oculta el mensaje de colección vacía.</summary>
        public void SetEmptyState(bool isEmpty)
        {
            if (emptyLabel != null)
            {
                emptyLabel.gameObject.SetActive(isEmpty);
            }
        }

        /// <summary>Ajusta la altura total del contenido desplazable y habilita el scroll solo si corresponde.</summary>
        public void SetContentHeight(float height, bool allowScroll = true)
        {
            _scrollAllowedByCount = allowScroll;
            if (scrollContent != null)
            {
                Vector2 size = scrollContent.sizeDelta;
                size.y = Mathf.Max(0f, height);
                scrollContent.sizeDelta = size;
            }
            UpdateScrollability();
            ResetScrollToTop();
        }

        /// <summary>Devuelve la altura útil del viewport cuando el desplegable está completamente abierto.</summary>
        public float GetFullViewportHeight()
        {
            return Mathf.Max(100f, GetMaxPanelHeight() - 8f);
        }

        /// <summary>
        /// Habilita el scroll (incluida la rueda del ratón y la barra lateral) únicamente cuando el número de cartas
        /// supera el límite del panel y el contenido excede la altura visible. En caso contrario, bloquea el scroll.
        /// </summary>
        public void UpdateScrollability()
        {
            float contentHeight = scrollContent != null ? scrollContent.sizeDelta.y : 0f;
            float fullViewportHeight = GetFullViewportHeight();
            CanScroll = _scrollAllowedByCount && contentHeight > fullViewportHeight + 1f;

            if (scrollRect != null)
            {
                scrollRect.vertical = CanScroll;
                if (!CanScroll)
                {
                    scrollRect.StopMovement();
                }

                if (scrollRect.verticalScrollbar != null)
                {
                    scrollRect.verticalScrollbar.gameObject.SetActive(CanScroll);
                }
            }

            if (viewportRect != null)
            {
                Vector2 offsetMax = viewportRect.offsetMax;
                offsetMax.x = CanScroll ? -18f : 0f;
                viewportRect.offsetMax = offsetMax;
            }

            if (!CanScroll && scrollContent != null)
            {
                Vector2 pos = scrollContent.anchoredPosition;
                pos.y = 0f;
                scrollContent.anchoredPosition = pos;
            }
        }

        private void EnsureViewportReceivesScroll()
        {
            if (viewportRect == null) return;
            var img = viewportRect.GetComponent<Image>();
            if (img == null)
            {
                img = viewportRect.gameObject.AddComponent<Image>();
                img.color = new Color(1f, 1f, 1f, 0f);
            }
            img.raycastTarget = true;
        }

        /// <summary>Devuelve el ancho disponible del viewport (con fallback si aún no se ha calculado el layout).</summary>
        public float GetViewportWidth(float fallbackWidth)
        {
            RectTransform rect = ViewportRect;
            if (rect != null && rect.rect.width > 50f) return rect.rect.width;
            if (drawerArea != null && drawerArea.rect.width > 50f) return drawerArea.rect.width - 24f;
            return fallbackWidth;
        }

        public void ResetScrollToTop()
        {
            if (scrollRect != null)
            {
                scrollRect.verticalNormalizedPosition = 1f;
            }
        }

        private void ApplyVisuals(float normalizedOpen)
        {
            float maxPanelHeight = GetMaxPanelHeight();
            float currentHeight = maxPanelHeight * Mathf.Clamp01(normalizedOpen);

            if (panelBody != null)
            {
                bool visible = currentHeight > 0.5f;
                if (panelBody.gameObject.activeSelf != visible)
                {
                    panelBody.gameObject.SetActive(visible);
                }

                Vector2 size = panelBody.sizeDelta;
                size.y = currentHeight;
                panelBody.sizeDelta = size;
            }

            if (toggleButtonRect != null)
            {
                Vector2 pos = toggleButtonRect.anchoredPosition;
                pos.y = Mathf.Max(closedButtonBottomOffset * (1f - Mathf.Clamp01(normalizedOpen)), currentHeight);
                toggleButtonRect.anchoredPosition = pos;
            }
        }

        private float GetMaxPanelHeight()
        {
            float areaHeight = drawerArea != null ? drawerArea.rect.height : 0f;
            if (areaHeight < 100f)
            {
                areaHeight = 984f;
            }

            float buttonHeight = toggleButtonRect != null ? toggleButtonRect.sizeDelta.y : 52f;
            return Mathf.Max(0f, areaHeight - buttonHeight);
        }

        private void UpdateButtonLabel()
        {
            if (toggleButtonLabel == null) return;
            string desired = IsOpen ? openLabel : closedLabel;
            if (toggleButtonLabel.text != desired)
            {
                toggleButtonLabel.text = desired;
            }
        }

        /// <summary>Lo usan las herramientas de editor al montar la escena GestionMazo.</summary>
        public void SetUp(
            RectTransform area,
            RectTransform body,
            RectTransform buttonRect,
            Button button,
            TextMeshProUGUI label,
            ScrollRect scroll,
            RectTransform viewport,
            RectTransform content,
            TextMeshProUGUI emptyStateLabel,
            string labelWhenClosed,
            string labelWhenOpen)
        {
            drawerArea = area;
            panelBody = body;
            toggleButtonRect = buttonRect;
            toggleButton = button;
            toggleButtonLabel = label;
            scrollRect = scroll;
            viewportRect = viewport;
            scrollContent = content;
            emptyLabel = emptyStateLabel;
            closedLabel = labelWhenClosed;
            openLabel = labelWhenOpen;
            ApplyImmediate(false);
        }
    }
}
