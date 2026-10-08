using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace CraftCards.Demo
{
    /// <summary>
    /// Manages a Roguelike-style upgrade selection screen.
    /// </summary>
    public class UpgradeScreenController : MonoBehaviour
    {
        #region Inspector

        [Header("Configuration")]
        [SerializeField] private HandManager _handContainer;
        [SerializeField] private GameObject _cardPrefab;
        [SerializeField] private int _optionsCount = 3;

        [Header("Data Source")]
        [SerializeField] private List<CardData> _availableUpgrades;

        [Header("Map Integration")]
        [Tooltip(
            "Filter available upgrades by node type. " +
            "Only cards whose rewardNodeTypes list contains this value will be shown. " +
            "Leave empty to show all cards regardless of node type.\n\n" +
            "CRAFTMAP HINT:\n" +
            "  upgradeScreen.SetCurrentNodeType(\n" +
            "    node.nodeType.ToString());")]
        [SerializeField] private string _currentNodeType = string.Empty;

        [Header("Events")]
        [Tooltip("Fired when the player confirms an upgrade. " +
                 "String = CardData.id of selected card.")]
        public UnityEvent<string> OnUpgradeConfirmed;

        #endregion

        #region Internal State
        private bool _isSelecting = false;

        private readonly List<CardInteraction> _activeInteractions =
            new List<CardInteraction>();
        #endregion

        // ---------------------------------------------------------------
        // UNITY LIFECYCLE
        // ---------------------------------------------------------------

        private void Start()
        {
            RerollOptions();
        }

        // ---------------------------------------------------------------
        // PUBLIC API
        // ---------------------------------------------------------------

        /// <summary>
        /// Sets the current node type context for card filtering.
        /// Call this before RerollOptions() to filter cards by node type.
        ///
        /// CRAFTMAP INTEGRATION:
        ///   upgradeScreen.SetCurrentNodeType(node.nodeType.ToString());
        ///   upgradeScreen.RerollOptions();
        /// </summary>
        public void SetCurrentNodeType(string nodeType)
        {
            _currentNodeType = nodeType;
        }

        /// <summary>
        /// Clears current options and spawns a fresh set of random cards.
        /// Respects _currentNodeType filter if set.
        /// </summary>
        public void RerollOptions()
        {
            if (_isSelecting) return;
            if (_handContainer == null || _availableUpgrades == null ||
                _availableUpgrades.Count == 0) return;

            CleanupActiveInteractions();

            _handContainer.ClearHand();

            // Filter by node type if set
            var pool = GetFilteredPool();

            if (pool.Count == 0)
            {
                Debug.LogWarning(
                    $"[UpgradeScreenController] No cards available for node type " +
                    $"'{_currentNodeType}'. Showing all cards as fallback.");
                pool = new List<CardData>(_availableUpgrades);
            }

            List<CardData> picked = GetRandomCards(_optionsCount, pool);

            foreach (var data in picked)
                SpawnUpgradeCard(data);
        }

        // ---------------------------------------------------------------
        // PRIVATE
        // ---------------------------------------------------------------

        /// <summary>
        /// Returns cards filtered by _currentNodeType.
        /// If _currentNodeType is empty, returns all available upgrades.
        /// </summary>
        private List<CardData> GetFilteredPool()
        {
            if (string.IsNullOrEmpty(_currentNodeType))
                return new List<CardData>(_availableUpgrades);

            var filtered = new List<CardData>();
            foreach (var card in _availableUpgrades)
            {
                if (card != null && card.IsValidForNodeType(_currentNodeType))
                    filtered.Add(card);
            }
            return filtered;
        }

        /// <summary>
        /// Removes OnCardClicked listeners from all tracked interactions.
        /// Prevents listener accumulation across rerolls.
        /// </summary>
        private void CleanupActiveInteractions()
        {
            foreach (var interaction in _activeInteractions)
            {
                if (interaction == null) continue;
                interaction.OnCardClicked.RemoveListener(OnUpgradeSelected);
            }
            _activeInteractions.Clear();
        }

        private void SpawnUpgradeCard(CardData data)
        {
            GameObject newCardObj = Instantiate(_cardPrefab, _handContainer.transform);

            var renderer = newCardObj.GetComponent<CardRenderer>();
            if (renderer) renderer.Initialize(data);

            var interaction = newCardObj.GetComponent<CardInteraction>();
            if (interaction)
            {
                _handContainer.RegisterCard(interaction);

                _activeInteractions.Add(interaction);
                interaction.OnCardClicked.AddListener(OnUpgradeSelected);
            }
        }

        private void OnUpgradeSelected(CardInteraction selectedCard)
        {
            if (_isSelecting) return;
            StartCoroutine(SelectionRoutine(selectedCard));
        }

        private IEnumerator SelectionRoutine(CardInteraction selectedCard)
        {
            _isSelecting = true;

            var renderer = selectedCard.GetComponent<CardRenderer>();
            string selectedId = renderer != null && renderer.Data != null
                ? renderer.Data.id
                : string.Empty;

            // Fade out non-selected cards
            var allCards = _handContainer.GetComponentsInChildren<CardInteraction>();
            foreach (var card in allCards)
            {
                if (card == selectedCard) continue;

                var group = card.GetComponent<CanvasGroup>();
                if (group)
                {
                    group.alpha = 0.3f;
                    group.blocksRaycasts = false;
                }
            }

            yield return new WaitForSeconds(0.6f);

            // Fire confirmation event with card ID for external systems
            OnUpgradeConfirmed?.Invoke(selectedId);

            _isSelecting = false;

            CleanupActiveInteractions();
            RerollOptions();
        }

        private List<CardData> GetRandomCards(int count, List<CardData> pool)
        {
            var workPool = new List<CardData>(pool);
            var result = new List<CardData>();

            for (int i = 0; i < count; i++)
            {
                if (workPool.Count == 0) break;
                int idx = Random.Range(0, workPool.Count);
                result.Add(workPool[idx]);
                workPool.RemoveAt(idx);
            }
            return result;
        }
    }
}