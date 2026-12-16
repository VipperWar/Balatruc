using System.Collections;
using UnityEngine;

namespace CraftCards
{
    /// <summary>
    /// Handles the 3D flip animation (e.g. for booster pack openings).
    /// </summary>
    public class CardFlipper : MonoBehaviour
    {
        [Tooltip("The sprite to use for the back of the card")]
        [SerializeField] private Sprite _cardBackSprite;
        [SerializeField] private float _flipDuration = 0.5f;
        
        private GameObject _cardBackObj;
        private GameObject _visualsContainer;

        private void Awake()
        {
            EnsureInitialized();
        }

        /// <summary>
        /// Configures the back sprite and flip duration at runtime (e.g. when adding CardFlipper dynamically).
        /// </summary>
        public void Configure(Sprite cardBackSprite, float flipDuration = 0.45f)
        {
            _cardBackSprite = cardBackSprite;
            _flipDuration = Mathf.Max(0.05f, flipDuration);
            EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            if (_visualsContainer == null)
            {
                Transform vis = transform.Find("Visuals");
                if (vis != null) _visualsContainer = vis.gameObject;
            }

            if (_cardBackSprite != null && _cardBackObj == null)
            {
                _cardBackObj = new GameObject("CardBack_Auto", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                _cardBackObj.transform.SetParent(this.transform, false);
                _cardBackObj.transform.SetSiblingIndex(_visualsContainer != null ? _visualsContainer.transform.GetSiblingIndex() + 1 : transform.childCount - 1);

                var rt = _cardBackObj.GetComponent<RectTransform>();
                if (_visualsContainer != null)
                {
                    var visRT = _visualsContainer.GetComponent<RectTransform>();
                    if (visRT != null)
                    {
                        rt.anchorMin = visRT.anchorMin;
                        rt.anchorMax = visRT.anchorMax;
                        rt.pivot = visRT.pivot;
                        rt.sizeDelta = visRT.sizeDelta;
                        rt.anchoredPosition = visRT.anchoredPosition;
                        rt.localScale = visRT.localScale;
                    }
                    else
                    {
                        rt.anchorMin = Vector2.zero;
                        rt.anchorMax = Vector2.one;
                        rt.sizeDelta = Vector2.zero;
                        rt.localScale = _visualsContainer.transform.localScale;
                    }
                }
                else
                {
                    rt.anchorMin = Vector2.zero;
                    rt.anchorMax = Vector2.one;
                    rt.sizeDelta = Vector2.zero;
                }

                var img = _cardBackObj.GetComponent<UnityEngine.UI.Image>();
                img.sprite = _cardBackSprite;
                img.preserveAspect = true;
                img.raycastTarget = false;

                _cardBackObj.SetActive(false);
            }
            else if (_cardBackObj != null && _cardBackSprite != null)
            {
                var img = _cardBackObj.GetComponent<UnityEngine.UI.Image>();
                if (img != null) img.sprite = _cardBackSprite;
            }
        }
        
        public void SetupFaceDown()
        {
            if (_cardBackObj != null) 
            {
                _cardBackObj.SetActive(true);
                _cardBackObj.transform.localRotation = Quaternion.identity;
            }
            if (_visualsContainer != null) 
            {
                _visualsContainer.SetActive(false);
                _visualsContainer.transform.localRotation = Quaternion.Euler(0, 180f, 0); // Face is backwards
            }
        }

        public void Flip()
        {
            StartCoroutine(FlipRoutine());
        }
        
        private IEnumerator FlipRoutine()
        {
            float elapsed = 0f;
            
            if (_cardBackObj != null) _cardBackObj.SetActive(true);
            if (_visualsContainer != null) _visualsContainer.SetActive(true);
            
            while (elapsed < _flipDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / _flipDuration;
                
                // Card back rotates from 0 to 180 (hiding it)
                if (_cardBackObj != null)
                    _cardBackObj.transform.localRotation = Quaternion.Euler(0, Mathf.Lerp(0, 180f, t), 0);
                    
                // Card face rotates from 180 to 360/0 (revealing it)
                if (_visualsContainer != null)
                    _visualsContainer.transform.localRotation = Quaternion.Euler(0, Mathf.Lerp(180f, 360f, t), 0);
                
                // Swap visibility at halfway
                if (t >= 0.5f)
                {
                    if (_cardBackObj != null) _cardBackObj.SetActive(false);
                    if (_visualsContainer != null) _visualsContainer.SetActive(true);
                }
                else
                {
                    if (_cardBackObj != null) _cardBackObj.SetActive(true);
                    if (_visualsContainer != null) _visualsContainer.SetActive(false);
                }
                
                yield return null;
            }
            
            if (_cardBackObj != null) _cardBackObj.SetActive(false);
            if (_visualsContainer != null) 
            {
                _visualsContainer.SetActive(true);
                _visualsContainer.transform.localRotation = Quaternion.identity;
            }
        }
    }
}
