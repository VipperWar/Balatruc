#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

namespace CraftCards.Editor
{
    [CustomEditor(typeof(CraftCards.Integration.RoguelikeIntegrationBridge))]
    public class RoguelikeIntegrationBridgeEditor : UnityEditor.Editor
    {
        private Texture2D _banner;
        private bool _craftMapDetected = false;

        private SerializedProperty _upgradeScreen;
        private SerializedProperty _boosterController;
        private SerializedProperty _cardScreenRoot;
        private SerializedProperty _boosterScreenRoot;
        private SerializedProperty _showDelay;
        private SerializedProperty _upgradeNodeTypes;
        private SerializedProperty _treasureNodeTypes;
        private SerializedProperty _noRewardNodeTypes;
        private SerializedProperty _onUpgradeNodeEntered;
        private SerializedProperty _onTreasureNodeEntered;
        private SerializedProperty _onCardSelected;

        private bool _showNodeMapping = true;
        private bool _showEvents = false;

        private void OnEnable()
        {
            _banner = Resources.Load<Texture2D>("CraftCardsBanner");
            _craftMapDetected = TypeExists("CraftMap.MapManager");

            _upgradeScreen = serializedObject.FindProperty("_upgradeScreen");
            _boosterController = serializedObject.FindProperty("_boosterController");
            _cardScreenRoot = serializedObject.FindProperty("_cardScreenRoot");
            _boosterScreenRoot = serializedObject.FindProperty("_boosterScreenRoot");
            _showDelay = serializedObject.FindProperty("_showDelay");
            _upgradeNodeTypes = serializedObject.FindProperty("_upgradeNodeTypes");
            _treasureNodeTypes = serializedObject.FindProperty("_treasureNodeTypes");
            _noRewardNodeTypes = serializedObject.FindProperty("_noRewardNodeTypes");
            _onUpgradeNodeEntered = serializedObject.FindProperty("OnUpgradeNodeEntered");
            _onTreasureNodeEntered = serializedObject.FindProperty("OnTreasureNodeEntered");
            _onCardSelected = serializedObject.FindProperty("OnCardSelected");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            DrawBanner();
            EditorGUILayout.Space(8);

            // --- Status Panel ---
            DrawCraftMapStatusPanel();
            EditorGUILayout.Space(8);

            // --- 1. CraftCards References ---
            DrawSection("CraftCards Components", () =>
            {
                EditorGUILayout.PropertyField(
                    _upgradeScreen,
                    new GUIContent(
                        "Upgrade Screen",
                        "The UpgradeScreenController that shows card choices."));

                EditorGUILayout.PropertyField(
                    _boosterController,
                    new GUIContent(
                        "Booster Controller",
                        "The BoosterController that shows loot pack opening."));

                bool missingUpgrade = _upgradeScreen.objectReferenceValue == null;
                bool missingBooster = _boosterController.objectReferenceValue == null;

                if (missingUpgrade && missingBooster)
                    EditorGUILayout.HelpBox(
                        "Assign at least one screen controller.",
                        MessageType.Error);
                else if (missingUpgrade)
                    EditorGUILayout.HelpBox(
                        "Upgrade Screen not assigned. " +
                        "RestSite / Shop nodes will have no effect.",
                        MessageType.Warning);
                else if (missingBooster)
                    EditorGUILayout.HelpBox(
                        "Booster Controller not assigned. " +
                        "Treasure nodes will have no effect.",
                        MessageType.Warning);
            });

            // --- 2. Screen GameObjects ---
            DrawSection("Screen Root GameObjects", () =>
            {
                EditorGUILayout.PropertyField(
                    _cardScreenRoot,
                    new GUIContent(
                        "Card Screen Root",
                        "The root GameObject of the card selection UI. " +
                        "Will be shown/hidden based on node type."));

                EditorGUILayout.PropertyField(
                    _boosterScreenRoot,
                    new GUIContent(
                        "Booster Screen Root",
                        "The root GameObject of the booster/loot UI. " +
                        "Will be shown/hidden based on node type."));
            });

            // --- 3. Transition ---
            DrawSection("Transition", () =>
            {
                EditorGUILayout.PropertyField(
                    _showDelay,
                    new GUIContent(
                        "Show Delay",
                        "Seconds between node event and screen appearing. " +
                        "Use to allow map transition animations to complete."));
            });

            // --- 4. Node Type Mapping ---
            _showNodeMapping = EditorGUILayout.Foldout(
                _showNodeMapping,
                "Node Type Mapping",
                true,
                EditorStyles.foldoutHeader);

            if (_showNodeMapping)
            {
                EditorGUILayout.BeginVertical("helpbox");

                EditorGUILayout.HelpBox(
                    "Configure which node type strings trigger each screen.\n" +
                    "Strings are matched case-insensitively.\n" +
                    "Default values match CraftMap's NodeType enum names.",
                    MessageType.Info);

                EditorGUILayout.Space(4);

                EditorGUILayout.PropertyField(
                    _upgradeNodeTypes,
                    new GUIContent(
                        "→ Upgrade Screen",
                        "Node types that show the card selection/upgrade screen."),
                    true);

                EditorGUILayout.Space(4);

                EditorGUILayout.PropertyField(
                    _treasureNodeTypes,
                    new GUIContent(
                        "→ Booster Screen",
                        "Node types that show the loot/booster opening screen."),
                    true);

                EditorGUILayout.Space(4);

                EditorGUILayout.PropertyField(
                    _noRewardNodeTypes,
                    new GUIContent(
                        "→ Hide All (No Reward)",
                        "Node types that hide all screens. " +
                        "Typically combat and start nodes."),
                    true);

                EditorGUILayout.EndVertical();
            }

            // --- 5. Events ---
            _showEvents = EditorGUILayout.Foldout(
                _showEvents,
                "UnityEvent Hooks",
                true,
                EditorStyles.foldoutHeader);

            if (_showEvents)
            {
                EditorGUILayout.BeginVertical("helpbox");

                EditorGUILayout.HelpBox(
                    "Alternative to calling HandleNodeType() directly.\n" +
                    "Connect buttons or other triggers from any system.",
                    MessageType.None);

                EditorGUILayout.PropertyField(_onUpgradeNodeEntered);
                EditorGUILayout.PropertyField(_onTreasureNodeEntered);
                EditorGUILayout.PropertyField(_onCardSelected);
                EditorGUILayout.EndVertical();
            }

            // --- 6. Integration Code Reference ---
            if (_craftMapDetected)
                DrawCraftMapCodeReference();

            // --- 7. Play Mode Test ---
            if (Application.isPlaying)
                DrawPlayModeTests();

            serializedObject.ApplyModifiedProperties();
        }

        // ---------------------------------------------------------------
        // PANELS
        // ---------------------------------------------------------------

        private void DrawCraftMapStatusPanel()
        {
            EditorGUILayout.BeginVertical("helpbox");

            EditorGUILayout.BeginHorizontal();

            Texture2D statusIcon = _craftMapDetected
                ? EditorGUIUtility.FindTexture("TestPassed")
                : EditorGUIUtility.FindTexture("console.warnicon.sml");

            if (statusIcon != null)
                GUILayout.Label(statusIcon,
                    GUILayout.Width(20), GUILayout.Height(20));

            if (_craftMapDetected)
            {
                GUI.color = new Color(0.6f, 1f, 0.6f);
                GUILayout.Label(
                    "CraftMap detected — Full roguelike integration available.",
                    EditorStyles.boldLabel);
                GUI.color = Color.white;
            }
            else
            {
                GUILayout.Label(
                    "Works standalone with any map system via UnityEvents.",
                    EditorStyles.miniLabel);
            }

            EditorGUILayout.EndHorizontal();

            if (!_craftMapDetected)
            {
                EditorGUILayout.Space(4);
                GUI.backgroundColor = new Color(0.2f, 0.8f, 0.3f);
                if (GUILayout.Button(
                    "  Get CraftMap — Complete Your Roguelike",
                    GUILayout.Height(30)))
                {
                    Application.OpenURL(
                        "https://assetstore.unity.com/publishers/your-publisher-id");
                }
                GUI.backgroundColor = Color.white;
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawCraftMapCodeReference()
        {
            EditorGUILayout.Space(5);
            EditorGUILayout.LabelField(
                "CraftMap Integration", EditorStyles.boldLabel);

            EditorGUILayout.BeginVertical("helpbox");

            EditorGUILayout.HelpBox(
                "CraftMap detected. Add this to your Game Manager:\n\n" +
                "// Subscribe on Start:\n" +
                "MapManager.Instance.PlayerMoved += OnNodeReached;\n\n" +
                "// Handler:\n" +
                "void OnNodeReached(NodeData node) {\n" +
                "    bridge.HandleNodeType(\n" +
                "        node.nodeType.ToString());\n" +
                "}",
                MessageType.None);

            EditorGUILayout.EndVertical();
        }

        private void DrawPlayModeTests()
        {
            DrawSection("Play Mode Tests", () =>
            {
                var bridge =
                    (CraftCards.Integration.RoguelikeIntegrationBridge)target;

                EditorGUILayout.LabelField(
                    "Simulate Node Types:", EditorStyles.miniBoldLabel);

                EditorGUILayout.BeginHorizontal();

                if (GUILayout.Button("RestSite\n(Upgrade)", GUILayout.Height(36)))
                    bridge.HandleNodeType("RestSite");

                if (GUILayout.Button("Treasure\n(Booster)", GUILayout.Height(36)))
                    bridge.HandleNodeType("Treasure");

                if (GUILayout.Button("Enemy\n(No Reward)", GUILayout.Height(36)))
                    bridge.HandleNodeType("Enemy");

                if (GUILayout.Button("Hide All", GUILayout.Height(36)))
                    bridge.HideAllScreens();

                EditorGUILayout.EndHorizontal();

                EditorGUILayout.Space(4);
                EditorGUILayout.LabelField(
                    "Direct Screen Control:", EditorStyles.miniBoldLabel);

                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Show Upgrade Screen"))
                    bridge.ShowUpgradeScreen();
                if (GUILayout.Button("Show Treasure Screen"))
                    bridge.ShowTreasureScreen();
                EditorGUILayout.EndHorizontal();
            });
        }

        // ---------------------------------------------------------------
        // HELPERS
        // ---------------------------------------------------------------

        private void DrawSection(string title, System.Action content)
        {
            EditorGUILayout.Space(5);
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
            EditorGUILayout.BeginVertical("helpbox");
            content.Invoke();
            EditorGUILayout.EndVertical();
        }

        private void DrawBanner()
        {
            if (_banner != null)
            {
                Rect rect = GUILayoutUtility.GetRect(0, 100);
                GUI.DrawTexture(rect, _banner, ScaleMode.ScaleToFit);
            }
            else
            {
                GUILayout.Label("ROGUELIKE INTEGRATION BRIDGE",
                    EditorStyles.boldLabel);
            }
        }

        private bool TypeExists(string className)
        {
            foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
            {
                try
                {
                    foreach (var t in asm.GetTypes())
                        if (t.FullName == className) return true;
                }
                catch { }
            }
            return false;
        }
    }
}
#endif