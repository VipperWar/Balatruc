#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

namespace CraftCards.Editor
{
    [CustomEditor(typeof(CardData))]
    public class CardDataEditor : UnityEditor.Editor
    {
        private Texture2D _banner;
        private Texture2D _checkerboardTex;

        private GUIStyle _previewLabelStyle;
        private GUIStyle _sectionStyle;
        private bool _stylesInitialized = false;

        private SerializedProperty _id;
        private SerializedProperty _cardName;
        private SerializedProperty _rarity;
        private SerializedProperty _description;
        private SerializedProperty _illustration;
        private SerializedProperty _isFullArt;
        private SerializedProperty _baseFrame;
        private SerializedProperty _useRarityTintColor;
        private SerializedProperty _backgroundColor;
        private SerializedProperty _gemColor;
        private SerializedProperty _gemIcon;
        private SerializedProperty _stats;
        private SerializedProperty _tags;
        private SerializedProperty _rewardNodeTypes;
        private SerializedProperty _rewardRarityOverrideKey;
        private SerializedProperty _requiresTarget;
        private SerializedProperty _playEffects;

        private bool _showIdentity = true;
        private bool _showGameplay = true;
        private bool _showVisuals = true;
        private bool _showStats = true;
        private bool _showTags = true;
        private bool _showIntegration = false; // Collapsed by default

        private void OnEnable()
        {
            _banner = Resources.Load<Texture2D>("CraftCardsBanner");
            _checkerboardTex = CreateCheckerboardTexture();

            _id = serializedObject.FindProperty("id");
            _cardName = serializedObject.FindProperty("cardName");
            _rarity = serializedObject.FindProperty("rarity");
            _description = serializedObject.FindProperty("description");
            _illustration = serializedObject.FindProperty("illustration");
            _isFullArt = serializedObject.FindProperty("isFullArt");
            _baseFrame = serializedObject.FindProperty("baseFrame");
            _useRarityTintColor = serializedObject.FindProperty("useRarityTintColor");
            _backgroundColor = serializedObject.FindProperty("backgroundColor");
            _gemColor = serializedObject.FindProperty("gemColor");
            _gemIcon = serializedObject.FindProperty("gemIcon");
            _stats = serializedObject.FindProperty("stats");
            _tags = serializedObject.FindProperty("tags");
            _rewardNodeTypes = serializedObject.FindProperty("rewardNodeTypes");
            _rewardRarityOverrideKey =
                serializedObject.FindProperty("rewardRarityOverrideKey");
            _requiresTarget = serializedObject.FindProperty("requiresTarget");
            _playEffects = serializedObject.FindProperty("playEffects");
        }

        // Cleanup texture memory to prevent leaks
        private void OnDisable()
        {
            if (_checkerboardTex != null)
            {
                DestroyImmediate(_checkerboardTex);
                _checkerboardTex = null;
            }
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            InitStyles();

            DrawBanner();
            EditorGUILayout.Space(5);

            DrawPreviewSection();
            EditorGUILayout.Space(10);

            DrawSettingsContent();
            DrawFooter();

            serializedObject.ApplyModifiedProperties();
        }

        // ---------------------------------------------------------------
        // PREVIEW
        // ---------------------------------------------------------------

        private void DrawPreviewSection()
        {
            EditorGUILayout.BeginVertical("helpbox");
            GUILayout.Label("LIVE PREVIEW", EditorStyles.centeredGreyMiniLabel);

            float scale = 1.8f;
            float displayW = 89f * scale;
            float displayH = 128f * scale;

            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            Rect rect = GUILayoutUtility.GetRect(displayW, displayH);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            if (Event.current.type == EventType.Repaint)
                DrawCardRender(rect);

            EditorGUILayout.EndVertical();
        }

        // ---------------------------------------------------------------
        // SETTINGS
        // ---------------------------------------------------------------

        private void DrawSettingsContent()
        {
            // IDENTITY
            _showIdentity = DrawSectionHeader("Identity & Rarity", _showIdentity);
            if (_showIdentity)
            {
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.PropertyField(_id);
                EditorGUILayout.PropertyField(_cardName);

                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.PropertyField(_rarity);
                if (_rarity.objectReferenceValue != null)
                {
                    var r = (RarityProfile)_rarity.objectReferenceValue;
                    var c = GUI.color;
                    GUI.color = r.frameTint;
                    GUILayout.Label(
                        EditorGUIUtility.IconContent("d_FilterSelectedOnly"),
                        GUILayout.Width(20));
                    GUI.color = c;
                }
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.Space(5);
                EditorGUILayout.LabelField("Description", EditorStyles.miniBoldLabel);
                EditorGUILayout.PropertyField(_description, GUIContent.none);
                EditorGUILayout.EndVertical();
            }

            // GAMEPLAY EFFECTS
            _showGameplay = DrawSectionHeader("Gameplay & Effects", _showGameplay);
            if (_showGameplay)
            {
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.PropertyField(_requiresTarget);
                EditorGUILayout.PropertyField(_playEffects, true);
                EditorGUILayout.HelpBox(
                    "Assign CardEffectSO derived assets to create the gameplay logic of this card.",
                    MessageType.Info);
                EditorGUILayout.EndVertical();
            }

            // VISUALS
            _showVisuals = DrawSectionHeader("Visual Configuration", _showVisuals);
            if (_showVisuals)
            {
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.PropertyField(_illustration);

                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.PrefixLabel("Layout Style");
                bool isFull = _isFullArt.boolValue;
                if (GUILayout.Toggle(!isFull, "Regular (72x56)",
                    EditorStyles.miniButtonLeft)) _isFullArt.boolValue = false;
                if (GUILayout.Toggle(isFull, "Full Art (74x108)",
                    EditorStyles.miniButtonRight)) _isFullArt.boolValue = true;
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.Space(5);
                EditorGUILayout.PropertyField(_baseFrame);
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.PropertyField(_useRarityTintColor);
                EditorGUILayout.PropertyField(_backgroundColor);
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndVertical();
            }

            // STATS
            _showStats = DrawSectionHeader("Statistics & Cost", _showStats);
            if (_showStats)
            {
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.PropertyField(_gemColor);
                EditorGUILayout.PropertyField(_gemIcon, GUIContent.none,
                    GUILayout.Width(50));
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.PropertyField(_stats, true);
                EditorGUILayout.EndVertical();
            }

            // TAGS
            _showTags = DrawSectionHeader("Tags & Filtering", _showTags);
            if (_showTags)
            {
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.PropertyField(_tags, true);
                EditorGUILayout.HelpBox(
                    "Tags are used by DropZone validation and reward filtering. " +
                    "Examples: Fire, Support, Attack, Rare",
                    MessageType.None);
                EditorGUILayout.EndVertical();
            }

            // MAP INTEGRATION
            _showIntegration = DrawSectionHeader(
                "Map Integration", _showIntegration);
            if (_showIntegration)
            {
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);

                bool craftMapInstalled = TypeExists("CraftMap.MapManager");

                if (craftMapInstalled)
                {
                    GUI.color = new Color(0.6f, 1f, 0.6f);
                    EditorGUILayout.LabelField(
                        "✓ CraftMap detected in this project.",
                        EditorStyles.miniLabel);
                    GUI.color = Color.white;
                }
                else
                {
                    EditorGUILayout.HelpBox(
                        "These fields are data-only and work with any map system. " +
                        "For automatic integration, consider CraftMap — " +
                        "the companion asset for roguelike map generation.",
                        MessageType.None);
                }

                EditorGUILayout.Space(4);
                EditorGUILayout.PropertyField(_rewardNodeTypes, true);
                EditorGUILayout.PropertyField(_rewardRarityOverrideKey);

                if (!craftMapInstalled)
                {
                    EditorGUILayout.Space(4);
                    GUI.backgroundColor = new Color(0.2f, 0.8f, 0.3f);
                    if (GUILayout.Button(
                        "Get CraftMap — Roguelike Map Engine",
                        GUILayout.Height(26)))
                    {
                        Application.OpenURL(
                            "https://assetstore.unity.com/publishers/135380");
                    }
                    GUI.backgroundColor = Color.white;
                }

                EditorGUILayout.EndVertical();
            }
        }

        // ---------------------------------------------------------------
        // RENDER
        // ---------------------------------------------------------------

        private void DrawCardRender(Rect rect)
        {
            CardData card = (CardData)target;

            if (_checkerboardTex != null)
            {
                Rect coords = new Rect(0, 0, rect.width / 20f, rect.height / 20f);
                GUI.DrawTextureWithTexCoords(rect, _checkerboardTex, coords);
            }

            Color bgColor = card.backgroundColor;
            Sprite bgSprite = null;

            if (card.rarity != null)
            {
                if (card.useRarityTintColor) bgColor = card.rarity.backgroundTint;
                if (card.rarity.backgroundOverride != null)
                    bgSprite = card.rarity.backgroundOverride;
            }

            EditorGUI.DrawRect(rect, bgColor);
            if (bgSprite != null) GUI.DrawTexture(rect, bgSprite.texture);

            if (card.illustration != null)
            {
                float canvasW = 89f, canvasH = 128f;
                Vector2 targetSize = card.isFullArt
                    ? new Vector2(74, 108)
                    : new Vector2(72, 56);

                float drawW = rect.width * (targetSize.x / canvasW);
                float drawH = rect.height * (targetSize.y / canvasH);
                float x = rect.x + (rect.width - drawW) / 2f;
                float y = card.isFullArt
                    ? rect.y + (rect.height - drawH) / 2f
                    : rect.y + (rect.height * 0.2f);

                GUI.DrawTexture(new Rect(x, y, drawW, drawH),
                    card.illustration.texture, ScaleMode.ScaleToFit);
            }

            Sprite frame = card.baseFrame;
            Color frameTint = Color.white;

            if (card.rarity != null)
            {
                if (card.rarity.frameOverride != null) frame = card.rarity.frameOverride;
                if (card.useRarityTintColor) frameTint = card.rarity.frameTint;
            }

            if (frame != null)
            {
                var c = GUI.color; GUI.color = frameTint;
                GUI.DrawTexture(rect, frame.texture);
                GUI.color = c;
            }

            if (_previewLabelStyle != null)
            {
                Rect titleRect = new Rect(
                    rect.x, rect.y + (rect.height * 0.05f), rect.width, 20);

                _previewLabelStyle.normal.textColor = Color.black;
                titleRect.position += Vector2.one;
                GUI.Label(titleRect, card.cardName, _previewLabelStyle);

                _previewLabelStyle.normal.textColor = card.rarity != null
                    ? card.rarity.nameColor
                    : Color.white;
                titleRect.position -= Vector2.one;
                GUI.Label(titleRect, card.cardName, _previewLabelStyle);
            }

            if (card.stats != null && card.stats.Count > 0)
            {
                float scaleX = rect.width / 178f;
                float scaleY = rect.height / 256f;
                float badgeW = 30f * scaleX;
                float badgeH = 30f * scaleY;
                float marginX = 7f * scaleX;
                float marginY = 7f * scaleY;
                float spacing = 4f * scaleX;

                var statLabelStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold,
                    fontSize = Mathf.Max(9, Mathf.RoundToInt(17f * Mathf.Min(scaleX, scaleY)))
                };
                statLabelStyle.normal.textColor = new Color32(20, 32, 38, 255);

                for (int i = 0; i < card.stats.Count; i++)
                {
                    var stat = card.stats[i];
                    Rect badgeRect = new Rect(
                        rect.x + marginX + i * (badgeW + spacing),
                        rect.y + marginY,
                        badgeW,
                        badgeH);

                    if (stat.icon != null && stat.icon.texture != null)
                    {
                        GUI.DrawTexture(badgeRect, stat.icon.texture, ScaleMode.ScaleToFit);
                    }

                    GUI.Label(badgeRect, stat.value.ToString(), statLabelStyle);
                }
            }
        }

        // ---------------------------------------------------------------
        // HELPERS
        // ---------------------------------------------------------------

        private void InitStyles()
        {
            if (_stylesInitialized) return;

            _previewLabelStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.UpperCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 10,
                wordWrap = false
            };

            _sectionStyle = new GUIStyle(EditorStyles.toolbar);
            _stylesInitialized = true;
        }

        private bool DrawSectionHeader(string title, bool isExpanded)
        {
            EditorGUILayout.Space(5);
            Rect rect = GUILayoutUtility.GetRect(1, 24);
            return EditorGUI.Foldout(rect, isExpanded,
                new GUIContent($"  {title}"), true, _sectionStyle);
        }

        private void DrawBanner()
        {
            if (_banner != null)
            {
                Rect rect = GUILayoutUtility.GetRect(0, 200);
                GUI.DrawTexture(rect, _banner, ScaleMode.ScaleToFit);
            }
        }

        private void DrawFooter()
        {
            EditorGUILayout.Space(15);
            if (GUILayout.Button("Force Update Active Visuals", GUILayout.Height(30)))
                ForceUpdateVisuals();
        }

        private void ForceUpdateVisuals()
        {
            CardData currentData = (CardData)target;
#if UNITY_2023_1_OR_NEWER
            var activeCards = Object.FindObjectsByType<CardRenderer>(
                FindObjectsSortMode.None);
#else
            var activeCards = Object.FindObjectsOfType<CardRenderer>();
#endif
            foreach (var card in activeCards)
            {
                if (card.Data == currentData)
                    card.RefreshVisualsInEditor(currentData);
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

        private Texture2D CreateCheckerboardTexture()
        {
            var tex = new Texture2D(2, 2);
            tex.SetPixels(new Color[]
            {
                new Color(0.7f, 0.7f, 0.7f),
                new Color(0.5f, 0.5f, 0.5f),
                new Color(0.5f, 0.5f, 0.5f),
                new Color(0.7f, 0.7f, 0.7f)
            });
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.Apply();
            tex.hideFlags = HideFlags.HideAndDontSave;
            return tex;
        }
    }
}
#endif