using UnityEngine;
using UnityEngine.Events;
using System.Collections;

namespace CraftCards.Integration
{
    /// <summary>
    /// Bridge component connecting any map/progression system to CraftCards screens.
    /// </summary>
    public class RoguelikeIntegrationBridge : MonoBehaviour
    {
        #region Inspector

        [Header("CraftCards — Screen References")]
        [Tooltip("The UpgradeScreenController from CraftCards Demo.")]
        [SerializeField] private Demo.UpgradeScreenController _upgradeScreen;

        [Tooltip("The BoosterController from CraftCards Demo.")]
        [SerializeField] private Demo.BoosterController _boosterController;

        [Header("Screen Root GameObjects")]
        [Tooltip("Root of the card selection/upgrade screen UI.")]
        [SerializeField] private GameObject _cardScreenRoot;

        [Tooltip("Root of the booster/loot screen UI.")]
        [SerializeField] private GameObject _boosterScreenRoot;

        [Header("Transition Settings")]
        [Range(0f, 2f)]
        [Tooltip("Delay before showing screen after node event fires.")]
        [SerializeField] private float _showDelay = 0.5f;

        [Header("Node Type Mapping")]
        [Tooltip(
            "Node type strings that trigger the Upgrade/Selection screen.\n" +
            "Default CraftMap values: RestSite, Shop, Mystery")]
        [SerializeField]
        private string[] _upgradeNodeTypes =
            { "RestSite", "Shop", "Mystery" };

        [Tooltip(
            "Node type strings that trigger the Booster/Loot screen.\n" +
            "Default CraftMap values: Treasure")]
        [SerializeField]
        private string[] _treasureNodeTypes =
            { "Treasure" };

        [Tooltip(
            "Node type strings that hide all screens (no reward).\n" +
            "Default CraftMap values: Enemy, EliteEnemy, Boss, Start")]
        [SerializeField]
        private string[] _noRewardNodeTypes =
            { "Enemy", "EliteEnemy", "Boss", "Start" };

        [Header("UnityEvent Hooks — Connect your Map System here")]
        [Tooltip("Fire when player enters a node that gives card upgrades.")]
        public UnityEvent OnUpgradeNodeEntered;

        [Tooltip("Fire when player enters a node that gives loot.")]
        public UnityEvent OnTreasureNodeEntered;

        [Tooltip("Fired when the player confirms a card selection. " +
                 "String = CardData.id")]
        public UnityEvent<string> OnCardSelected;

        #endregion

        #region Internal State
        private Coroutine _activeRoutine;
        #endregion

        // ---------------------------------------------------------------
        // UNITY LIFECYCLE
        // ---------------------------------------------------------------

        private void Start()
        {
            HideAllScreens();

            OnUpgradeNodeEntered.AddListener(ShowUpgradeScreen);
            OnTreasureNodeEntered.AddListener(ShowTreasureScreen);

            if (_upgradeScreen != null)
                _upgradeScreen.OnUpgradeConfirmed.AddListener(OnUpgradeConfirmed);
        }

        private void OnDestroy()
        {
            if (_upgradeScreen != null)
                _upgradeScreen.OnUpgradeConfirmed.RemoveListener(OnUpgradeConfirmed);
        }

        // ---------------------------------------------------------------
        // PUBLIC API
        // ---------------------------------------------------------------

        /// <summary>
        /// Main entry point for any map system.
        /// Pass the node type as a string — matches against configured arrays.
        ///
        /// CRAFTMAP USAGE:
        ///   bridge.HandleNodeType(nodeData.nodeType.ToString());
        /// </summary>
        public void HandleNodeType(string nodeTypeName)
        {
            if (string.IsNullOrEmpty(nodeTypeName)) return;

            if (MatchesArray(nodeTypeName, _upgradeNodeTypes))
            {
                if (_upgradeScreen != null)
                    _upgradeScreen.SetCurrentNodeType(nodeTypeName);
                ShowUpgradeScreen();
                return;
            }

            if (MatchesArray(nodeTypeName, _treasureNodeTypes))
            {
                ShowTreasureScreen();
                return;
            }

            if (MatchesArray(nodeTypeName, _noRewardNodeTypes))
            {
                HideAllScreens();
                return;
            }

            // Unknown type — hide screens by default
            HideAllScreens();
        }

        public void ShowUpgradeScreen()
        {
            if (_activeRoutine != null) StopCoroutine(_activeRoutine);
            _activeRoutine = StartCoroutine(ShowRoutine(true));
        }

        public void ShowTreasureScreen()
        {
            if (_activeRoutine != null) StopCoroutine(_activeRoutine);
            _activeRoutine = StartCoroutine(ShowRoutine(false));
        }

        public void HideAllScreens()
        {
            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
                _activeRoutine = null;
            }

            SetVisible(_cardScreenRoot, false);
            SetVisible(_boosterScreenRoot, false);
        }

        // ---------------------------------------------------------------
        // PRIVATE
        // ---------------------------------------------------------------

        private IEnumerator ShowRoutine(bool showUpgrade)
        {
            yield return new WaitForSeconds(_showDelay);

            SetVisible(_cardScreenRoot, showUpgrade);
            SetVisible(_boosterScreenRoot, !showUpgrade);

            if (showUpgrade && _upgradeScreen != null)
                _upgradeScreen.RerollOptions();
        }

        private void OnUpgradeConfirmed(string cardId)
        {
            OnCardSelected?.Invoke(cardId);
        }

        private static void SetVisible(GameObject root, bool visible)
        {
            if (root != null) root.SetActive(visible);
        }

        private static bool MatchesArray(string value, string[] array)
        {
            if (array == null) return false;
            foreach (var entry in array)
            {
                if (string.Equals(value, entry,
                    System.StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

#if UNITY_EDITOR
        [ContextMenu("TEST: Simulate Upgrade Node (RestSite)")]
        private void TestUpgrade() => HandleNodeType("RestSite");

        [ContextMenu("TEST: Simulate Treasure Node")]
        private void TestTreasure() => HandleNodeType("Treasure");

        [ContextMenu("TEST: Simulate Enemy Node (No Reward)")]
        private void TestEnemy() => HandleNodeType("Enemy");

        [ContextMenu("TEST: Hide All Screens")]
        private void TestHide() => HideAllScreens();
#endif
    }
}