using UnityEngine;
using TMPro;

namespace CraftCards
{
    /// <summary>
    /// Simple controller for the "Classic TCG" demo scene.
    /// Updates the UI counter and handles basic input.
    /// </summary>
    public class DemoController : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private DeckManager _deckManager;
        [SerializeField] private TMP_Text _deckCounterText;

        private void Start()
        {
            if (_deckManager)
            {
                _deckManager.OnDeckCountChanged.AddListener(UpdateDeckText);
                UpdateDeckText(_deckManager.RemainingCards);
            }
        }

        private void OnDestroy()
        {
            if (_deckManager)
            {
                _deckManager.OnDeckCountChanged.RemoveListener(UpdateDeckText);
            }
        }

        private void UpdateDeckText(int remainingCards)
        {
            if (_deckCounterText)
            {
                _deckCounterText.text = $"Cards Left: {remainingCards}";
            }
        }

        private void Update()
        {
            // Debug Input shortcut
            if (Input.GetKeyDown(KeyCode.Space))
            {
                OnDrawButtonPressed();
            }
        }

        /// <summary>
        /// Linked to the UI "Draw" Button.
        /// </summary>
        public void OnDrawButtonPressed()
        {
            if (_deckManager)
            {
                _deckManager.DrawCard();
            }
        }

        /// <summary>
        /// Linked to the UI "Reset" Button.
        /// </summary>
        public void OnReloadScenePressed()
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().name
            );
        }
    }
}