#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

namespace CraftCards.Editor
{
    [CustomEditor(typeof(DeckManager))]
    public class DeckManagerEditor : UnityEditor.Editor
    {
        private Texture2D _banner;

        private SerializedProperty _handManager;
        private SerializedProperty _cardPrefab;
        private SerializedProperty _drawOriginPoint;
        private SerializedProperty _startingDeck;

        // Deterministic seed
        private SerializedProperty _useDeterministicSeed;
        private SerializedProperty _seed;

        // Events
        private SerializedProperty _onDeckEmpty;
        private SerializedProperty _onDeckCountChanged;

        private bool _showEvents = false;

        private void OnEnable()
        {
            _banner = Resources.Load<Texture2D>("CraftCardsBanner");

            _handManager = serializedObject.FindProperty("_handManager");
            _cardPrefab = serializedObject.FindProperty("_cardPrefab");
            _drawOriginPoint = serializedObject.FindProperty("_drawOriginPoint");
            _startingDeck = serializedObject.FindProperty("_startingDeck");
            _useDeterministicSeed = serializedObject.FindProperty("_useDeterministicSeed");
            _seed = serializedObject.FindProperty("_seed");
            _onDeckEmpty = serializedObject.FindProperty("OnDeckEmpty");
            _onDeckCountChanged = serializedObject.FindProperty("OnDeckCountChanged");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            DrawBanner();
            EditorGUILayout.Space(10);

            // --- 1. Scene Connections ---
            DrawSection("Scene Connections", () =>
            {
                EditorGUILayout.PropertyField(_handManager);
                EditorGUILayout.PropertyField(_drawOriginPoint);
                EditorGUILayout.PropertyField(_cardPrefab);

                if (_handManager.objectReferenceValue == null)
                    EditorGUILayout.HelpBox(
                        "HandManager is required to spawn drawn cards!",
                        MessageType.Error);

                if (_cardPrefab.objectReferenceValue == null)
                    EditorGUILayout.HelpBox(
                        "Card Prefab is required to instantiate cards!",
                        MessageType.Error);
            });

            // --- 2. Deck Content ---
            DrawSection("Deck Library", () =>
            {
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label(
                    $"Total Slots: {_startingDeck.arraySize}",
                    EditorStyles.boldLabel);

                // Count nulls and warn
                int nullCount = CountNullEntries();
                if (nullCount > 0)
                {
                    GUI.color = new Color(1f, 0.7f, 0.3f);
                    GUILayout.Label(
                        $" {nullCount} empty slot(s)",
                        EditorStyles.miniLabel);
                    GUI.color = Color.white;
                }

                GUILayout.FlexibleSpace();

                if (GUILayout.Button("Clear", EditorStyles.miniButton))
                    _startingDeck.ClearArray();

                EditorGUILayout.EndHorizontal();

                EditorGUILayout.PropertyField(_startingDeck, true);

                EditorGUILayout.HelpBox(
                    "Cards are shuffled into a runtime queue on Start. " +
                    "Empty slots are automatically skipped with a warning.",
                    MessageType.Info);
            });

            // --- 3. Deterministic Shuffle ---
            DrawSection("Shuffle Settings", () =>
            {
                EditorGUILayout.PropertyField(
                    _useDeterministicSeed,
                    new GUIContent(
                        "Deterministic Shuffle",
                        "Uses a fixed seed for reproducible shuffles. " +
                        "Useful for daily runs or replay systems."));

                if (_useDeterministicSeed.boolValue)
                {
                    EditorGUI.indentLevel++;
                    EditorGUILayout.PropertyField(
                        _seed,
                        new GUIContent(
                            "Seed",
                            "The shuffle seed. " +
                            "At runtime, call InitializeDeckWithSeed(int) " +
                            "to set this from an external system (e.g. a map seed)."));
                    EditorGUI.indentLevel--;

                    EditorGUILayout.HelpBox(
                        "CRAFTMAP TIP:\n" +
                        "Sync with map generation:\n" +
                        "  int seed = MapManager.Instance.CurrentSeed;\n" +
                        "  deckManager.InitializeDeckWithSeed(seed);",
                        MessageType.None);
                }
                else
                {
                    EditorGUILayout.HelpBox(
                        "Using Unity's Random — non-deterministic shuffle.",
                        MessageType.None);
                }
            });

            // --- 4. Events ---
            _showEvents = EditorGUILayout.Foldout(
                _showEvents, "Events", true, EditorStyles.foldoutHeader);

            if (_showEvents)
            {
                EditorGUILayout.BeginVertical("helpbox");
                EditorGUILayout.PropertyField(_onDeckEmpty);
                EditorGUILayout.PropertyField(_onDeckCountChanged);
                EditorGUILayout.HelpBox(
                    "OnDeckEmpty: Connect to game over logic, reshuffle, etc.\n" +
                    "OnDeckCountChanged: Connect to UI counter displays.",
                    MessageType.None);
                EditorGUILayout.EndVertical();
            }

            EditorGUILayout.Space(5);

            // --- 5. Debug ---
            if (Application.isPlaying)
            {
                DrawSection("Runtime Debug", () =>
                {
                    var deck = (DeckManager)target;

                    EditorGUILayout.BeginHorizontal();
                    GUI.color = deck.RemainingCards > 0
                        ? new Color(0.6f, 1f, 0.6f)
                        : new Color(1f, 0.6f, 0.6f);
                    EditorGUILayout.LabelField(
                        $"Cards Remaining: {deck.RemainingCards}",
                        EditorStyles.boldLabel);
                    GUI.color = Color.white;
                    EditorGUILayout.EndHorizontal();

                    EditorGUILayout.Space(4);

                    EditorGUILayout.BeginHorizontal();
                    if (GUILayout.Button("Draw Card", GUILayout.Height(28)))
                        deck.DrawCard();

                    if (GUILayout.Button("Reinitialize Deck", GUILayout.Height(28)))
                        deck.InitializeDeck();
                    EditorGUILayout.EndHorizontal();
                });
            }

            serializedObject.ApplyModifiedProperties();
        }

        // ---------------------------------------------------------------
        // HELPERS
        // ---------------------------------------------------------------

        private int CountNullEntries()
        {
            int count = 0;
            for (int i = 0; i < _startingDeck.arraySize; i++)
            {
                if (_startingDeck.GetArrayElementAtIndex(i).objectReferenceValue == null)
                    count++;
            }
            return count;
        }

        private void DrawBanner()
        {
            if (_banner != null)
            {
                Rect rect = GUILayoutUtility.GetRect(0, 150);
                GUI.DrawTexture(rect, _banner, ScaleMode.ScaleToFit);
            }
            else
            {
                GUILayout.Space(10);
                GUILayout.Label("DECK MANAGER", EditorStyles.boldLabel);
            }
        }

        private void DrawSection(string title, System.Action content)
        {
            EditorGUILayout.Space(5);
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
            EditorGUILayout.BeginVertical("helpbox");
            content.Invoke();
            EditorGUILayout.EndVertical();
        }
    }
}
#endif