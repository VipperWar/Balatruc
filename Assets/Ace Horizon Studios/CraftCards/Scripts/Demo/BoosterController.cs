using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CraftCards.Demo
{
    /// <summary>
    /// Orchestrates the Booster Opening Demo Scene.
    /// </summary>
    public class BoosterController : MonoBehaviour
    {
        #region Inspector

        [Header("Scene References")]
        [SerializeField] private BoosterPack _boosterPack;
        [SerializeField] private HandManager _handManager;
        [SerializeField] private Transform _spawnPoint;

        [Header("Generation Settings")]
        [SerializeField] private GameObject _cardPrefab;
        [SerializeField] private int _cardsToSpawn = 5;
        [SerializeField] private List<CardData> _possibleCards;
        [SerializeField] private float _spawnInterval = 0.2f;
        [SerializeField] private bool _useFlipAnimation = true;

        [Header("Deterministic Seed")]
        [Tooltip(
            "If enabled, card selection uses a fixed seed. " +
            "Sync with a map system seed for deterministic loot.\n\n" +
            "CRAFTMAP HINT:\n" +
            "  int seed = MapManager.Instance.CurrentSeed;\n" +
            "  boosterController.SetSeed(seed);")]
        [SerializeField] private bool _useDeterministicSeed = false;
        [SerializeField] private int _seed = 0;

        #endregion

        // ---------------------------------------------------------------
        // UNITY LIFECYCLE
        // ---------------------------------------------------------------

        private void Start()
        {
            _handManager.ClearHand();

            if (_boosterPack != null)
                _boosterPack.OnPackOpened.AddListener(StartSpawningCards);
        }

        // ---------------------------------------------------------------
        // PUBLIC API
        // ---------------------------------------------------------------

        /// <summary>
        /// Sets the seed for deterministic card selection.
        /// Call before the booster pack is opened.
        /// </summary>
        public void SetSeed(int seed)
        {
            _seed = seed;
            _useDeterministicSeed = true;
        }

        // ---------------------------------------------------------------
        // PRIVATE
        // ---------------------------------------------------------------

        private void StartSpawningCards()
        {
            StartCoroutine(SpawnRoutine());
        }

        private IEnumerator SpawnRoutine()
        {
            if (_possibleCards == null || _possibleCards.Count == 0)
            {
                Debug.LogError(
                    "[BoosterController] No cards assigned to Possible Cards list. " +
                    "Please assign CardData assets in the Inspector.");
                yield break;
            }

            // Build clean pool without nulls
            var cleanPool = new List<CardData>();
            foreach (var card in _possibleCards)
            {
                if (card != null) cleanPool.Add(card);
            }

            if (cleanPool.Count == 0)
            {
                Debug.LogError(
                    "[BoosterController] All entries in Possible Cards are null. " +
                    "Please assign valid CardData assets.");
                yield break;
            }

            // Set up RNG
            System.Random rng = _useDeterministicSeed
                ? new System.Random(_seed)
                : null;

            yield return new WaitForSeconds(0.2f);

            for (int i = 0; i < _cardsToSpawn; i++)
            {
                int index = rng != null
                    ? rng.Next(0, cleanPool.Count)
                    : Random.Range(0, cleanPool.Count);

                CardData data = cleanPool[index];

                GameObject newCard = Instantiate(
                    _cardPrefab,
                    _spawnPoint.position,
                    Quaternion.identity,
                    _handManager.transform);

                var renderer = newCard.GetComponent<CardRenderer>();
                if (renderer) renderer.Initialize(data);

                newCard.transform.rotation = Quaternion.Euler(
                    0, 0, Random.Range(-45f, 45f));
                newCard.transform.localScale = Vector3.zero;

                var interaction = newCard.GetComponent<CardInteraction>();
                if (interaction) 
                {
                    _handManager.RegisterCard(interaction);
                }

                if (_useFlipAnimation)
                {
                    var flipper = newCard.GetComponent<CardFlipper>();
                    if (flipper != null)
                    {
                        flipper.SetupFaceDown();
                        StartCoroutine(FlipCardAfterDelay(flipper, 0.4f));
                    }
                }

                yield return new WaitForSeconds(_spawnInterval);
            }
        }

        private IEnumerator FlipCardAfterDelay(CardFlipper flipper, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (flipper != null) flipper.Flip();
        }

        public void ResetScene()
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        }
    }
}