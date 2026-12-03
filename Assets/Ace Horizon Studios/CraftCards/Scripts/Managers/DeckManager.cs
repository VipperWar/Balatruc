using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace CraftCards
{
    /// <summary>
    /// Manages the logical deck of cards, shuffling, and drawing mechanics.
    /// </summary>
    public class DeckManager : MonoBehaviour
    {
        #region Inspector

        [Header("Scene References")]
        [SerializeField] protected HandManager _handManager;
        [SerializeField] protected Transform _drawOriginPoint;

        [Header("Configuration")]
        [SerializeField] protected GameObject _cardPrefab;

        [Header("Deck Data")]
        [SerializeField] protected List<CardData> _startingDeck = new List<CardData>();

        [Header("Deterministic Shuffle")]
        [Tooltip(
            "If enabled, the deck shuffle uses a fixed seed instead of Unity's Random. " +
            "Useful for daily runs or replay systems. " +
            "Compatible with CraftMap's seed system when both use the same value.")]
        [SerializeField] protected bool _useDeterministicSeed = false;

        [Tooltip("Seed used when Deterministic Shuffle is enabled. " +
                 "Set at runtime via InitializeDeckWithSeed(seed) " +
                 "to sync with a map generation seed.")]
        [SerializeField] protected int _seed = 0;

        [Header("Events")]
        [Tooltip("Fired when the last card is drawn.")]
        public UnityEvent OnDeckEmpty;

        [Tooltip("Fired whenever a card is drawn. Int = remaining count.")]
        public UnityEvent<int> OnDeckCountChanged;

        #endregion

        #region Internal State
        protected Queue<CardData> _runtimeDeck = new Queue<CardData>();
        #endregion

        #region Properties
        public int RemainingCards => _runtimeDeck.Count;
        public GameObject CardPrefab => _cardPrefab;
        public HandManager HandManager
        {
            get => _handManager;
            set => _handManager = value;
        }
        public CardInteraction LastDrawnCard { get; protected set; }
        public CardData LastDrawnData { get; protected set; }
        public IReadOnlyList<CardData> StartingDeck => _startingDeck;
        #endregion

        /// <summary>
        /// Replaces the starting deck with a custom card list and reinitializes/shuffles the runtime deck.
        /// </summary>
        public void SetStartingDeck(IEnumerable<CardData> newDeck, bool reinitialize = true)
        {
            _startingDeck.Clear();
            if (newDeck != null)
            {
                foreach (var card in newDeck)
                {
                    if (card != null) _startingDeck.Add(card);
                }
            }

            if (reinitialize)
            {
                InitializeDeck();
            }
        }

        // ---------------------------------------------------------------
        // UNITY LIFECYCLE
        // ---------------------------------------------------------------

        /// <summary>
        /// Called by Unity before the first frame update.
        /// If you override this method in a subclass, you must call base.Start()
        /// to ensure events and UI are initialized correctly.
        /// </summary>
        protected virtual void Start()
        {
            if (_runtimeDeck.Count == 0)
            {
                InitializeDeck();
            }

            if (_runtimeDeck.Count == 0)
            {
                Debug.LogWarning(
                    "[DeckManager] Deck is empty after initialization. " +
                    "Add CardData entries to the Starting Deck list.");
            }
        }

        // ---------------------------------------------------------------
        // PUBLIC API
        // ---------------------------------------------------------------

        /// <summary>
        /// Shuffles and loads the starting deck using Unity's Random (non-deterministic).
        /// </summary>
        public void InitializeDeck()
        {
            if (_useDeterministicSeed)
                InitializeDeckWithSeed(_seed);
            else
                InitializeDeckInternal(null);
        }

        /// <summary>
        /// Shuffles and loads the starting deck using a deterministic seed.
        /// Pass the same seed used by a map generation system to keep runs synchronized.
        /// </summary>
        public void InitializeDeckWithSeed(int seed)
        {
            _seed = seed;
            InitializeDeckInternal(new System.Random(seed));
        }

        /// <summary>
        /// Draws the top card from the deck and spawns it into the hand.
        /// </summary>
        [ContextMenu("Draw Card")]
        public virtual void DrawCard()
        {
            HandleDrawStart();
            if (_runtimeDeck.Count == 0)
            {
                Debug.LogWarning("[DeckManager] Cannot draw: The Deck is empty.");
                OnDeckEmpty?.Invoke();
                return;
            }

            if (_handManager == null || _cardPrefab == null)
            {
                Debug.LogError("[DeckManager] Missing references in Inspector.");
                return;
            }

            CardData data = _runtimeDeck.Dequeue();

            if (data == null)
            {
                Debug.LogWarning(
                    "[DeckManager] Dequeued a null CardData entry. Skipping.");
                OnDeckCountChanged?.Invoke(_runtimeDeck.Count);
                return;
            }

            Vector3 spawnPos = _drawOriginPoint
                ? _drawOriginPoint.position
                : transform.position;

            GameObject newCard = Instantiate(
                _cardPrefab, spawnPos, Quaternion.identity, _handManager.transform);

            var renderer = newCard.GetComponent<CardRenderer>();
            var interaction = newCard.GetComponent<CardInteraction>();

            if (renderer) renderer.Initialize(data);
            if (interaction) _handManager.RegisterCard(interaction);

            LastDrawnCard = interaction;
            LastDrawnData = data;

            OnDeckCountChanged?.Invoke(_runtimeDeck.Count);

            if (_runtimeDeck.Count == 0)
                OnDeckEmpty?.Invoke();
        
            HandleCardDrawn();
        }

        /// <summary>
        /// Draws the top CardData from the deck without spawning a visual GameObject.
        /// Useful for hidden hands (such as an AI/Rival hand) where cards only spawn when played.
        /// </summary>
        public virtual CardData DrawCardData()
        {
            HandleDrawStart();
            if (_runtimeDeck.Count == 0)
            {
                Debug.LogWarning("[DeckManager] Cannot draw data: The Deck is empty.");
                OnDeckEmpty?.Invoke();
                return null;
            }

            CardData data = _runtimeDeck.Dequeue();
            LastDrawnCard = null;
            LastDrawnData = data;

            OnDeckCountChanged?.Invoke(_runtimeDeck.Count);

            if (_runtimeDeck.Count == 0)
                OnDeckEmpty?.Invoke();

            HandleCardDrawn();
            return data;
        }

        /// <summary>
        /// Override this hook to inject logic right before a card is drawn.
        /// </summary>
        protected virtual void HandleDrawStart() { }

        /// <summary>
        /// Override this hook to inject logic immediately after a card has been drawn and spawned.
        /// </summary>
        protected virtual void HandleCardDrawn() { }

        // ---------------------------------------------------------------
        // PRIVATE
        // ---------------------------------------------------------------

        /// <summary>
        /// Core initialization. Uses System.Random if rng is provided,
        /// otherwise uses Unity's Random for non-deterministic shuffle.
        /// </summary>
        private void InitializeDeckInternal(System.Random rng)
        {
            _runtimeDeck.Clear();

            var tempDeck = new List<CardData>();
            int nullCount = 0;

            foreach (var card in _startingDeck)
            {
                if (card != null) tempDeck.Add(card);
                else nullCount++;
            }

            if (nullCount > 0)
            {
                Debug.LogWarning(
                    $"[DeckManager] Starting Deck contains {nullCount} null " +
                    "entry(ies). They were skipped. " +
                    "Please fill all slots in the Inspector.");
            }

            // Fisher-Yates Shuffle
            for (int i = 0; i < tempDeck.Count; i++)
            {
                CardData temp = tempDeck[i];

                int randomIndex = rng != null
                    ? rng.Next(i, tempDeck.Count)          // deterministic
                    : Random.Range(i, tempDeck.Count);     // Unity random

                tempDeck[i] = tempDeck[randomIndex];
                tempDeck[randomIndex] = temp;
            }

            foreach (var card in tempDeck)
                _runtimeDeck.Enqueue(card);
        }
    }
}