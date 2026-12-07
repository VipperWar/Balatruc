using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CraftCards
{
    /// <summary>
    /// Handles the visual representation of a card.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class CardRenderer : MonoBehaviour
    {
        #region Inspector References

        [Header("Text Components")]
        [SerializeField] protected TMP_Text _nameText;
        [SerializeField] protected TMP_Text _descriptionText;

        [Header("Visual Layers (Order Matters)")]
        [SerializeField] protected Image _backgroundImage;
        [SerializeField] protected Image _illustrationImage;
        [SerializeField] protected Image _frameImage;

        [Header("Gem Components")]
        [SerializeField] protected Image _gemImage;
        [SerializeField] protected Image _gemIconImage;

        [Header("Special Effects")]
        [SerializeField] protected Image _holoOverlayImage;
        [SerializeField] protected HoloEffect _holoController;

        [Header("Stats System")]
        [SerializeField] protected Transform _statsContainer;
        [SerializeField] protected GameObject _statPrefab;

        #endregion

        #region Layout Configuration

        [Header("Art Layout Settings")]
        [SerializeField] protected Vector2 _regularArtSize = new Vector2(72, 56);
        [SerializeField] protected Vector2 _regularArtPosition = new Vector2(0, 15);
        [SerializeField] protected Vector2 _fullArtSize = new Vector2(74, 108);
        [SerializeField] protected Vector2 _fullArtPosition = Vector2.zero;

        #endregion

        #region Properties
        public CardData Data { get; private set; }
        public Vector2 FullArtSize
        {
            get => _fullArtSize;
            set => _fullArtSize = value;
        }
        #endregion

        // ---------------------------------------------------------------
        // PUBLIC API
        // ---------------------------------------------------------------

        /// <summary>
        /// Fully initializes the card visuals using the provided data.
        /// Passing null shows a placeholder/empty state.
        /// </summary>
        public void Initialize(CardData data)
        {
            Data = data;

            if (data == null)
            {
                ApplyNullState();
                return;
            }

            ApplyCoreData();
            ApplyVisuals();
            ApplyStats();
        }

        // ---------------------------------------------------------------
        // PRIVATE — Core
        // ---------------------------------------------------------------

        /// <summary>
        /// Applies a placeholder visual when data is null.
        /// Useful during development when card slots are not yet filled.
        /// </summary>
        protected virtual void ApplyNullState()
        {
            if (_nameText) _nameText.text = "???";
            if (_descriptionText) _descriptionText.text = "No data assigned.";
            if (_illustrationImage)
            {
                _illustrationImage.sprite = null;
                _illustrationImage.color = new Color(0.3f, 0.3f, 0.3f);
            }
            if (_backgroundImage) _backgroundImage.color = new Color(0.15f, 0.15f, 0.15f);
            if (_gemImage) _gemImage.color = Color.gray;
            if (_holoOverlayImage) _holoOverlayImage.gameObject.SetActive(false);
            if (_statsContainer) _statsContainer.gameObject.SetActive(false);
        }

        protected virtual void ApplyCoreData()
        {
            if (_nameText)
                _nameText.text = Data.cardName;

            if (_descriptionText)
                _descriptionText.text = TextFormatter.Format(Data.description);

            if (_gemImage)
                _gemImage.color = Data.gemColor;

            if (_gemIconImage)
            {
                bool hasIcon = Data.gemIcon != null;
                _gemIconImage.gameObject.SetActive(hasIcon);
                if (hasIcon) _gemIconImage.sprite = Data.gemIcon;
            }
        }

        protected virtual void ApplyVisuals()
        {
            // Illustration
            if (_illustrationImage)
            {
                _illustrationImage.sprite = Data.illustration;
                _illustrationImage.color = Color.white;

                RectTransform artRect = _illustrationImage.rectTransform;
                if (Data.isFullArt)
                {
                    artRect.sizeDelta = _fullArtSize;
                    artRect.anchoredPosition = _fullArtPosition;
                }
                else
                {
                    artRect.sizeDelta = _regularArtSize;
                    artRect.anchoredPosition = _regularArtPosition;
                }
            }

            Sprite targetFrame = Data.baseFrame;
            Sprite targetBG = null;
            Color targetFrameTint = Color.white;
            Color targetBGTint = Data.backgroundColor;
            bool isHolo = false;

            if (Data.rarity != null)
            {
                if (Data.rarity.frameOverride != null)
                    targetFrame = Data.rarity.frameOverride;

                if (Data.useRarityTintColor)
                    targetFrameTint = Data.rarity.frameTint;

                if (Data.rarity.backgroundOverride != null)
                    targetBG = Data.rarity.backgroundOverride;

                if (Data.useRarityTintColor)
                    targetBGTint = Data.rarity.backgroundTint;

                isHolo = Data.rarity.isHolographic;
            }

            if (_frameImage)
            {
                bool hasFrame = targetFrame != null;
                _frameImage.gameObject.SetActive(hasFrame);
                if (hasFrame)
                {
                    _frameImage.sprite = targetFrame;
                    _frameImage.color = targetFrameTint;
                }
            }

            if (_backgroundImage)
            {
                if (targetBG != null) _backgroundImage.sprite = targetBG;
                _backgroundImage.color = targetBGTint;
            }

            if (_holoOverlayImage && _holoController)
            {
                if (isHolo && Data.rarity != null)
                {
                    _holoOverlayImage.gameObject.SetActive(true);
                    _holoController.Setup(Data.rarity);
                }
                else
                {
                    _holoOverlayImage.gameObject.SetActive(false);
                }
            }
        }

        protected virtual void ApplyStats()
        {
            if (_statsContainer == null) return;

            // on rapid successive calls (e.g. editor hot-reload)
            for (int i = _statsContainer.childCount - 1; i >= 0; i--)
            {
                var child = _statsContainer.GetChild(i);
                if (child != null)
                {
#if UNITY_EDITOR
                    if (!Application.isPlaying)
                        DestroyImmediate(child.gameObject);
                    else
                        Destroy(child.gameObject);
#else
                    Destroy(child.gameObject);
#endif
                }
            }

            if (Data.stats == null || Data.stats.Count == 0)
            {
                _statsContainer.gameObject.SetActive(false);
                return;
            }

            _statsContainer.gameObject.SetActive(true);
            if (_statPrefab == null) return;

            foreach (var stat in Data.stats)
            {
                GameObject statObj = Instantiate(_statPrefab, _statsContainer);

                var iconImg = statObj.transform.Find("Icon")?.GetComponent<Image>();
                var valueTxt = statObj.transform.Find("Value")?.GetComponent<TMP_Text>();

                if (iconImg == null) iconImg = statObj.GetComponentInChildren<Image>();
                if (valueTxt == null) valueTxt = statObj.GetComponentInChildren<TMP_Text>();

                if (iconImg && stat.icon != null) iconImg.sprite = stat.icon;
                if (valueTxt) valueTxt.text = stat.value.ToString();
            }
        }

#if UNITY_EDITOR
        public void RefreshVisualsInEditor(CardData data)
        {
            Initialize(data);
        }
#endif
    }
}