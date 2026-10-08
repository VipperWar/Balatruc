#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

namespace CraftCards.Editor
{
    [InitializeOnLoad]
    public class CraftCardsWelcomeWindow : EditorWindow
    {
        public const string VERSION = "1.2.0";

        private const string SHOW_AT_STARTUP_KEY = "CraftCards_Welcome_v" + VERSION;
        private const string SESSION_SHOWN_KEY = "CraftCards_Welcome_SessionShown";
        private const string CRAFTMAP_DETECT_TYPE = "CraftMap.MapManager";

        private const string CRAFTCARDS_YOUTUBE = "https://www.youtube.com/watch?v=2UsFVoDHSRk";
        private const string CRAFTMAP_YOUTUBE = "https://www.youtube.com/watch?v=OSFTJlDaoqs&t=2s";
        private const string CRAFTMAP_STORE_URL = "https://assetstore.unity.com/publishers/135380";
        private const string CRAFTREWARDS_STORE_URL = "https://assetstore.unity.com/packages/slug/371728";
        private const string STUDIO_WEBSITE = "https://www.acehorizonstudio.com";

        private Texture2D _craftCardsBanner;
        private Texture2D _craftCardsThumbnail;
        private Texture2D _craftMapThumbnail;
        private Texture2D _craftRewardsThumbnail;
        private Texture2D _iconCheck;
        private Texture2D _iconCross;
        private Texture2D _iconDoc;
        private Texture2D _iconWeb;
        private Texture2D _iconPlay;

        private GUIStyle _tabActiveStyle;
        private GUIStyle _tabInactiveStyle;
        private GUIStyle _cardStyle;
        private GUIStyle _sectionHeaderStyle;
        private GUIStyle _titleStyle;
        private GUIStyle _subtitleStyle;
        private GUIStyle _bodyStyle;
        private GUIStyle _badgeStyle;
        private bool _stylesInitialized = false;

        private static bool _showAtStartup = true;
        private bool _craftMapInstalled = false;
        private Vector2 _scrollPosition;
        private int _selectedTab = 0;

        private bool _tmpReady;
        private readonly string[] _tabLabels = { "  Welcome  ", "  News & Updates  " };

        static CraftCardsWelcomeWindow()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;

                bool alreadyShown = SessionState.GetBool(SESSION_SHOWN_KEY, false);
                if (alreadyShown) return;

                SessionState.SetBool(SESSION_SHOWN_KEY, true);

                if (!EditorPrefs.HasKey(SHOW_AT_STARTUP_KEY))
                    EditorPrefs.SetBool(SHOW_AT_STARTUP_KEY, true);

                if (EditorPrefs.GetBool(SHOW_AT_STARTUP_KEY, true))
                    ShowWindow();
            };
        }

        [MenuItem("Tools/CraftCards/Welcome Screen", false, 0)]
        public static void ShowWindow()
        {
            var window = GetWindow<CraftCardsWelcomeWindow>(
                true, "CraftCards", true);
            window.minSize = new Vector2(520, 680);
            window.maxSize = new Vector2(520, 680);
            window.Show();
        }

        private void OnEnable()
        {
            _showAtStartup = EditorPrefs.GetBool(SHOW_AT_STARTUP_KEY, true);
            _craftMapInstalled = TypeExists(CRAFTMAP_DETECT_TYPE);
            _tmpReady = TypeExists("TMPro.TMP_Text") && Resources.Load("TMP Settings") != null;

            _craftCardsBanner = Resources.Load<Texture2D>("CraftCardsBanner");
            _craftCardsThumbnail = Resources.Load<Texture2D>("CraftCardsThumbnail");
            _craftMapThumbnail = Resources.Load<Texture2D>("CraftMapThumbnail");
            _craftRewardsThumbnail = Resources.Load<Texture2D>("CraftRewardsThumbnail");

            _iconCheck = EditorGUIUtility.FindTexture("TestPassed");
            _iconCross = EditorGUIUtility.FindTexture("TestFailed");
            _iconDoc = EditorGUIUtility.IconContent("_Help").image as Texture2D;
            _iconWeb = EditorGUIUtility.IconContent(
                "BuildSettings.Web.Small").image as Texture2D;
            _iconPlay = EditorGUIUtility.IconContent(
                "d_PlayButton").image as Texture2D;
        }

        private void OnGUI()
        {
            InitStyles();
            DrawBanner();
            DrawTabs();

            _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition);

            if (_selectedTab == 0)
                DrawWelcomeTab();
            else
                DrawNewsTab();

            GUILayout.FlexibleSpace();
            DrawFooter();

            EditorGUILayout.EndScrollView();
        }

        private void DrawBanner()
        {
            if (_craftCardsBanner != null)
            {
                Rect rect = GUILayoutUtility.GetRect(0, 200);
                GUI.DrawTexture(rect, _craftCardsBanner, ScaleMode.ScaleToFit);
            }
            else
            {
                EditorGUILayout.BeginVertical(new GUIStyle
                {
                    normal = { background = MakeSolidTexture(new Color(0.12f, 0.12f, 0.12f)) }
                });
                GUILayout.Space(15);
                GUILayout.Label("CRAFT CARDS", new GUIStyle(EditorStyles.boldLabel)
                {
                    fontSize = 24,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = Color.white }
                });
                GUILayout.Label("Make Your Cards", new GUIStyle(EditorStyles.miniLabel)
                {
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = new Color(0.7f, 0.7f, 0.7f) }
                });
                GUILayout.Space(15);
                EditorGUILayout.EndVertical();
            }
        }

        private void DrawTabs()
        {
            GUILayout.Space(4);
            EditorGUILayout.BeginHorizontal();

            for (int i = 0; i < _tabLabels.Length; i++)
            {
                bool isActive = _selectedTab == i;
                GUIStyle style = isActive ? _tabActiveStyle : _tabInactiveStyle;

                string label = _tabLabels[i];
                if (i == 1 && !_craftMapInstalled)
                    label = _tabLabels[i] + "🆕";

                if (GUILayout.Button(label, style, GUILayout.Height(28)))
                    _selectedTab = i;
            }

            EditorGUILayout.EndHorizontal();

            Rect line = EditorGUILayout.GetControlRect(false, 1);
            EditorGUI.DrawRect(line, new Color(0.35f, 0.35f, 0.35f));
            GUILayout.Space(6);
        }

        private void DrawWelcomeTab()
        {
            DrawSectionHeader("System Check");
            DrawSystemCheck();
            GUILayout.Space(8);

            DrawSectionHeader("See It In Action");
            DrawVideoCard(
                _craftCardsThumbnail,
                "CraftCards — Official Trailer",
                "Watch the full feature showcase including the holographic\n" +
                "shader system, drag physics, and editor tools.",
                CRAFTCARDS_YOUTUBE);
            GUILayout.Space(8);

            DrawSectionHeader("Quick Start");
            DrawQuickStart();
            GUILayout.Space(8);

            DrawSectionHeader("Documentation & Support");
            DrawDocumentation();
            GUILayout.Space(8);
        }

        private void DrawSystemCheck()
        {
            EditorGUILayout.BeginVertical(_cardStyle);

            DrawStatusRow(
                "TextMeshPro",
                _tmpReady,
                "Package installed and Essentials imported.",
                "TMP Essentials not found. Click Fix to import.",
                () => {
                    EditorApplication.ExecuteMenuItem("Window/TextMeshPro/Import TMP Essentials");
                    _tmpReady = true; 
                });

            DrawDivider();

            DrawStatusRow(
                "Asset Resources",
                _craftCardsBanner != null,
                "Resources folder found and loaded.",
                "Resources folder missing — editor icons will not display.",
                null);

            EditorGUILayout.EndVertical();
        }

        private void DrawVideoCard(
            Texture2D thumbnail,
            string title,
            string description,
            string url)
        {
            EditorGUILayout.BeginVertical(_cardStyle);

            if (thumbnail != null)
            {
                Rect thumbRect = GUILayoutUtility.GetRect(0, 160);
                thumbRect.x += 2;
                thumbRect.width -= 4;

                GUI.DrawTexture(thumbRect, thumbnail, ScaleMode.ScaleAndCrop);

                if (_iconPlay != null)
                {
                    float btnSize = 48f;
                    Rect btnRect = new Rect(
                        thumbRect.x + (thumbRect.width - btnSize) * 0.5f,
                        thumbRect.y + (thumbRect.height - btnSize) * 0.5f,
                        btnSize, btnSize);

                    EditorGUI.DrawRect(new Rect(
                        btnRect.x - 4, btnRect.y - 4,
                        btnSize + 8, btnSize + 8),
                        new Color(0, 0, 0, 0.55f));

                    GUI.DrawTexture(btnRect, _iconPlay, ScaleMode.ScaleToFit);
                }

                EditorGUIUtility.AddCursorRect(thumbRect, MouseCursor.Link);

                if (Event.current.type == EventType.MouseDown &&
                    thumbRect.Contains(Event.current.mousePosition))
                {
                    Application.OpenURL(url);
                    Event.current.Use();
                }
            }
            else
            {
                Rect placeholderRect = GUILayoutUtility.GetRect(0, 100);
                EditorGUI.DrawRect(placeholderRect, new Color(0.1f, 0.1f, 0.1f));

                GUI.Label(placeholderRect, "▶  " + title, new GUIStyle(EditorStyles.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = Color.white }
                });

                EditorGUIUtility.AddCursorRect(placeholderRect, MouseCursor.Link);

                if (Event.current.type == EventType.MouseDown &&
                    placeholderRect.Contains(Event.current.mousePosition))
                {
                    Application.OpenURL(url);
                    Event.current.Use();
                }
            }

            GUILayout.Space(6);

            GUILayout.Label(title, _titleStyle);
            GUILayout.Space(2);
            GUILayout.Label(description, _bodyStyle);
            GUILayout.Space(6);

            if (GUILayout.Button(
                new GUIContent("  Watch on YouTube", _iconPlay),
                GUILayout.Height(28)))
                Application.OpenURL(url);

            EditorGUILayout.EndVertical();
        }

        private void DrawQuickStart()
        {
            EditorGUILayout.BeginVertical(_cardStyle);

            GUILayout.Label("Demo Scenes", EditorStyles.boldLabel);
            GUILayout.Space(6);

            EditorGUILayout.BeginHorizontal();
            DrawSceneButton("Classic TCG", "d_PlayButton", "Tabletop Setup", "01_ClassicGame");
            DrawSceneButton("Roguelike", "d_FilterSelectedOnly", "Upgrade Menu", "02_RoguelikeChoice");
            DrawSceneButton("Booster", "d_Package Manager", "Pack Opening", "03_BoosterOpening");
            EditorGUILayout.EndHorizontal();

            GUILayout.Space(10);
            DrawDivider();
            GUILayout.Space(6);

            GUILayout.Label("Create Assets", EditorStyles.boldLabel);
            GUILayout.Space(6);

            EditorGUILayout.BeginHorizontal();

            DrawCreateButton(
                "Card Data",
                "ScriptableObject Icon",
                "Assets/Create/CraftCards/Card Data");

            DrawCreateButton(
                "Rarity Profile",
                "ScriptableObject Icon",
                "Assets/Create/CraftCards/Rarity Profile");

            DrawCreateButton(
                "Keyword DB",
                "ScriptableObject Icon",
                "Assets/Create/CraftCards/Keyword Database");

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();
        }

        private void DrawDocumentation()
        {
            EditorGUILayout.BeginVertical(_cardStyle);

            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button(
                new GUIContent("  PDF Manual", _iconDoc),
                GUILayout.Height(34)))
                OpenManualPDF();

            GUILayout.Space(4);

            if (GUILayout.Button(
                new GUIContent("  Website", _iconWeb),
                GUILayout.Height(34)))
                Application.OpenURL(STUDIO_WEBSITE);

            GUILayout.Space(4);

            if (GUILayout.Button(
                new GUIContent("  Leave a Review", _iconWeb),
                GUILayout.Height(34)))
                Application.OpenURL(CRAFTMAP_STORE_URL);

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();
        }

        private void DrawNewsTab()
        {
            GUILayout.Space(4);

            DrawNewsCard();

            GUILayout.Space(10);

            if (_craftMapInstalled)
                DrawIntegrationPanel();
        }

        private void DrawNewsCard()
        {
            EditorGUILayout.BeginVertical(_cardStyle);

            EditorGUILayout.BeginHorizontal();

            GUILayout.Label(
                "NEW FROM ACE HORIZON STUDIOS",
                _badgeStyle);

            EditorGUILayout.EndHorizontal();

            GUILayout.Space(6);

            DrawVideoCard(
                _craftRewardsThumbnail,
                "CraftRewards: Gacha & Roguelike Reward Engine",
                "The ultimate loot engine. Weighted RNG, Draft selections, Gacha Pity systems, and full\n" +
                "Roguelike reward mechanics ready to drop into your project.",
                CRAFTREWARDS_STORE_URL);

            GUILayout.Space(8);
            
            DrawSectionHeader("What CraftRewards Adds");

            EditorGUILayout.BeginVertical(_cardStyle);

            DrawFeatureRow("Advanced Weighted RNG for drop tables & loot pools");
            DrawFeatureRow("Gacha Pity System (Soft & Hard Pity) for banner pulls");
            DrawFeatureRow("Roguelike Draft Mode (Choose 1 out of 3 cards)");
            DrawFeatureRow("Dynamic rarity calculation and cascading drops");
            DrawFeatureRow("Seamless integration with CraftCards & CraftMap");

            EditorGUILayout.EndVertical();

            GUILayout.Space(10);

            GUI.backgroundColor = new Color(0.85f, 0.52f, 0.18f); // Orange CTA for Rewards
            if (GUILayout.Button(
                "View CraftRewards on Unity Asset Store",
                GUILayout.Height(36)))
                Application.OpenURL(CRAFTREWARDS_STORE_URL);
            GUI.backgroundColor = Color.white;

            GUILayout.Space(16);
            DrawDivider();
            GUILayout.Space(16);

            DrawVideoCard(
                _craftMapThumbnail,
                "CraftMap — Roguelike Map Engine",
                "Procedural node maps, biome themes, fog of war and animated\n" +
                "bezier paths. The natural companion to CraftCards.",
                CRAFTMAP_YOUTUBE);

            GUILayout.Space(8);
            
            DrawLoopDiagram();
            
            GUILayout.Space(10);

            if (!_craftMapInstalled)
            {
                GUI.backgroundColor = new Color(0.18f, 0.52f, 0.26f); // Green CTA for Map
                if (GUILayout.Button(
                    "View CraftMap on Unity Asset Store",
                    GUILayout.Height(36)))
                    Application.OpenURL(CRAFTMAP_STORE_URL);
                GUI.backgroundColor = Color.white;
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawLoopDiagram()
        {
            EditorGUILayout.BeginVertical(_cardStyle);

            GUILayout.Label(
                "The Complete Ace Horizon Roguelike Loop",
                EditorStyles.boldLabel);

            GUILayout.Space(6);

            EditorGUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();

            DrawLoopStep("🗺", "CraftMap", "navigates\nthe map");
            DrawLoopArrow();
            DrawLoopStep("⚔", "CraftCards", "deckbuilding\n& battles");
            DrawLoopArrow();
            DrawLoopStep("🎁", "CraftRewards", "loot, drafts\n& gacha");
            DrawLoopArrow();
            DrawLoopStep("🔄", "Loop", "next\nnode");

            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();

            GUILayout.Space(4);

            EditorGUILayout.EndVertical();
        }

        private void DrawLoopStep(string emoji, string title, string subtitle)
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(80));

            GUILayout.Label(emoji, new GUIStyle(EditorStyles.label)
            {
                fontSize = 22,
                alignment = TextAnchor.MiddleCenter
            }, GUILayout.Height(30));

            GUILayout.Label(title, new GUIStyle(EditorStyles.miniLabel)
            {
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            });

            GUILayout.Label(subtitle, new GUIStyle(EditorStyles.miniLabel)
            {
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
                normal = { textColor = new Color(0.6f, 0.6f, 0.6f) }
            });

            EditorGUILayout.EndVertical();
        }

        private void DrawLoopArrow()
        {
            GUILayout.Label("→", new GUIStyle(EditorStyles.label)
            {
                fontSize = 18,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.5f, 0.5f, 0.5f) }
            }, GUILayout.Width(20), GUILayout.Height(60));
        }

        private void DrawIntegrationPanel()
        {
            EditorGUILayout.BeginVertical(_cardStyle);

            EditorGUILayout.BeginHorizontal();
            if (_iconCheck != null)
                GUILayout.Label(_iconCheck,
                    GUILayout.Width(18), GUILayout.Height(18));

            GUILayout.Label(
                "CraftMap is installed in this project.",
                EditorStyles.boldLabel);
            EditorGUILayout.EndHorizontal();

            GUILayout.Space(6);

            EditorGUILayout.HelpBox(
                "Integration Pattern:\n\n" +
                "1. Add RoguelikeIntegrationBridge to your scene.\n" +
                "2. Subscribe to MapManager.Instance.PlayerMoved.\n" +
                "3. Call bridge.HandleNodeType(node.nodeType.ToString()).\n\n" +
                "Cards are automatically filtered by node type using the\n" +
                "rewardNodeTypes field on each CardData asset.",
                MessageType.None);

            GUILayout.Space(4);

            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("Open Roguelike Demo", GUILayout.Height(28)))
                OpenScene("02_RoguelikeChoice");

            if (GUILayout.Button("Integration Guide", GUILayout.Height(28)))
                Application.OpenURL(STUDIO_WEBSITE);

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();
        }

        private void DrawFooter()
        {
            Rect line = EditorGUILayout.GetControlRect(false, 1);
            EditorGUI.DrawRect(line, new Color(0.35f, 0.35f, 0.35f, 0.5f));
            GUILayout.Space(6);

            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(8);

            bool newShow = EditorGUILayout.ToggleLeft(
                "Show on Startup", _showAtStartup,
                GUILayout.Width(130));

            if (newShow != _showAtStartup)
            {
                _showAtStartup = newShow;
                EditorPrefs.SetBool(SHOW_AT_STARTUP_KEY, _showAtStartup);
            }

            GUILayout.FlexibleSpace();

            GUILayout.Label(
                $"CraftCards v{VERSION}  |  © Ace Horizon Studios",
                EditorStyles.miniLabel);

            GUILayout.Space(8);
            EditorGUILayout.EndHorizontal();

            GUILayout.Space(6);
        }

        private void DrawStatusRow(
            string label,
            bool isReady,
            string successMsg,
            string failMsg,
            System.Action onFix)
        {
            EditorGUILayout.BeginHorizontal();

            GUILayout.Label(
                isReady ? _iconCheck : _iconCross,
                GUILayout.Width(20), GUILayout.Height(20));

            EditorGUILayout.BeginVertical();
            GUILayout.Label(label, EditorStyles.boldLabel);
            var prev = GUI.color;
            GUI.color = isReady
                ? new Color(0.55f, 0.9f, 0.55f)
                : new Color(1f, 0.55f, 0.55f);
            GUILayout.Label(isReady ? successMsg : failMsg, EditorStyles.miniLabel);
            GUI.color = prev;
            EditorGUILayout.EndVertical();

            if (!isReady && onFix != null)
            {
                if (GUILayout.Button("Fix", GUILayout.Width(50), GUILayout.Height(24)))
                    onFix.Invoke();
            }

            EditorGUILayout.EndHorizontal();
        }

        private void DrawSceneButton(
            string title,
            string iconName,
            string subtitle,
            string sceneName)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox, GUILayout.Width(154));
            GUILayout.Space(6);

            var icon = EditorGUIUtility.IconContent(iconName).image;
            if (icon != null)
            {
                EditorGUILayout.BeginHorizontal();
                GUILayout.FlexibleSpace();
                GUILayout.Label(icon, GUILayout.Width(28), GUILayout.Height(28));
                GUILayout.FlexibleSpace();
                EditorGUILayout.EndHorizontal();
            }

            GUILayout.Label(title, _titleStyle);
            GUILayout.Label(subtitle, _subtitleStyle);
            GUILayout.Space(4);

            if (GUILayout.Button("Open", EditorStyles.miniButton))
                OpenScene(sceneName);

            GUILayout.Space(6);
            EditorGUILayout.EndVertical();
        }

        private void DrawCreateButton(
            string label,
            string iconName,
            string menuPath)
        {
            var icon = EditorGUIUtility.IconContent(iconName).image;
            if (GUILayout.Button(
                new GUIContent($"  {label}", icon),
                GUILayout.Height(28)))
                EditorApplication.ExecuteMenuItem(menuPath);
        }

        private void DrawFeatureRow(string text)
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(4);

            var prev = GUI.color;
            GUI.color = new Color(0.4f, 0.9f, 0.5f);
            GUILayout.Label("✓", GUILayout.Width(14));
            GUI.color = prev;

            GUILayout.Label(text, _bodyStyle);
            EditorGUILayout.EndHorizontal();
        }

        private void DrawSectionHeader(string title)
        {
            GUILayout.Space(2);
            GUILayout.Label(title, _sectionHeaderStyle);
            Rect line = EditorGUILayout.GetControlRect(false, 1);
            EditorGUI.DrawRect(line, new Color(0.4f, 0.4f, 0.4f, 0.4f));
            GUILayout.Space(4);
        }

        private void DrawDivider()
        {
            Rect line = EditorGUILayout.GetControlRect(false, 1);
            EditorGUI.DrawRect(line, new Color(0.4f, 0.4f, 0.4f, 0.25f));
        }

        private void InitStyles()
        {
            if (_stylesInitialized) return;

            _tabActiveStyle = new GUIStyle(EditorStyles.toolbarButton)
            {
                fontStyle = FontStyle.Bold,
                fontSize = 11
            };

            _tabInactiveStyle = new GUIStyle(EditorStyles.toolbarButton)
            {
                fontStyle = FontStyle.Normal,
                fontSize = 11
            };

            _cardStyle = new GUIStyle(EditorStyles.helpBox)
            {
                padding = new RectOffset(10, 10, 8, 8),
                margin = new RectOffset(6, 6, 2, 2)
            };

            _sectionHeaderStyle = new GUIStyle(EditorStyles.label)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                padding = new RectOffset(6, 0, 0, 0)
            };

            _titleStyle = new GUIStyle(EditorStyles.label)
            {
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };

            _subtitleStyle = new GUIStyle(EditorStyles.miniLabel)
            {
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
                normal = { textColor = new Color(0.65f, 0.65f, 0.65f) }
            };

            _bodyStyle = new GUIStyle(EditorStyles.miniLabel)
            {
                wordWrap = true,
                normal = { textColor = new Color(0.75f, 0.75f, 0.75f) }
            };

            _badgeStyle = new GUIStyle(EditorStyles.miniLabel)
            {
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.4f, 0.85f, 0.5f) }
            };

            _stylesInitialized = true;
        }

        private void OpenScene(string sceneNamePartial)
        {
            string[] guids = AssetDatabase.FindAssets("t:Scene " + sceneNamePartial);

            if (guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    EditorSceneManager.OpenScene(path);
            }
            else
            {
                EditorUtility.DisplayDialog(
                    "Scene Not Found",
                    $"Could not find scene '{sceneNamePartial}'.\n" +
                    "Ensure the Samples folder is intact.",
                    "OK");
            }
        }

        private void OpenManualPDF()
        {
            string[] guids = AssetDatabase.FindAssets(
                "CraftCards_Manual t:DefaultAsset");

            if (guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                string fullPath = Path.GetFullPath(path);
                Application.OpenURL("file:///" + fullPath);
            }
            else
            {
                EditorUtility.DisplayDialog(
                    "Manual Not Found",
                    "Could not find 'CraftCards_Manual.pdf'.\n" +
                    "Check the _Documentation folder.",
                    "OK");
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

        private static Texture2D MakeSolidTexture(Color color)
        {
            var tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, color);
            tex.Apply();
            tex.hideFlags = HideFlags.HideAndDontSave;
            return tex;
        }
    }
}
#endif