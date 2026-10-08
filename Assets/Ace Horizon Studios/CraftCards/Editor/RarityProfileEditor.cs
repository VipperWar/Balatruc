#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

namespace CraftCards.Editor
{
    [CustomEditor(typeof(RarityProfile))]
    public class RarityProfileEditor : UnityEditor.Editor
    {
        private Texture2D _banner;
        private GUIStyle _headerStyle;

        private SerializedProperty _rarityName;
        private SerializedProperty _frameTint;
        private SerializedProperty _frameOverride;
        private SerializedProperty _backgroundOverride;
        private SerializedProperty _backgroundTint;
        private SerializedProperty _fontOverride;
        private SerializedProperty _nameColor;
        private SerializedProperty _isHolographic;
        private SerializedProperty _holoTexture;
        private SerializedProperty _blendMode;
        private SerializedProperty _animationType;
        private SerializedProperty _speed;
        private SerializedProperty _tiling;
        private SerializedProperty _rainbowMode;
        private SerializedProperty _minAlpha;
        private SerializedProperty _maxAlpha;
        private SerializedProperty _brightness;
        private SerializedProperty _distortionAmount;
        private SerializedProperty _enableScanlines;
        private SerializedProperty _enableRimLight;
        private SerializedProperty _scanlineDensity;
        private SerializedProperty _scanlineSpeed;
        private SerializedProperty _rimStrength;

        private void OnEnable()
        {
            _banner = Resources.Load<Texture2D>("CraftCardsBanner");
            _rarityName = serializedObject.FindProperty("rarityName");
            _frameTint = serializedObject.FindProperty("frameTint");
            _frameOverride = serializedObject.FindProperty("frameOverride");
            _backgroundOverride = serializedObject.FindProperty("backgroundOverride");
            _backgroundTint = serializedObject.FindProperty("backgroundTint");
            _fontOverride = serializedObject.FindProperty("fontOverride");
            _nameColor = serializedObject.FindProperty("nameColor");
            _isHolographic = serializedObject.FindProperty("isHolographic");
            _holoTexture = serializedObject.FindProperty("holoTexture");
            _blendMode = serializedObject.FindProperty("blendMode");
            _animationType = serializedObject.FindProperty("animationType");
            _speed = serializedObject.FindProperty("speed");
            _tiling = serializedObject.FindProperty("tiling");
            _rainbowMode = serializedObject.FindProperty("rainbowMode");
            _minAlpha = serializedObject.FindProperty("minAlpha");
            _maxAlpha = serializedObject.FindProperty("maxAlpha");
            _brightness = serializedObject.FindProperty("brightness");
            _distortionAmount = serializedObject.FindProperty("distortionAmount");
            _enableScanlines = serializedObject.FindProperty("enableScanlines");
            _enableRimLight = serializedObject.FindProperty("enableRimLight");
            _scanlineDensity = serializedObject.FindProperty("scanlineDensity");
            _scanlineSpeed = serializedObject.FindProperty("scanlineSpeed");
            _rimStrength = serializedObject.FindProperty("rimStrength");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            InitStyles();
            DrawBanner();
            EditorGUILayout.Space(10);

            DrawSection("Base Style", DrawBaseStyle);
            DrawSection("Holographic Settings", DrawHolographicSettings);

            EditorGUILayout.Space(15);

            if (GUILayout.Button("Update Scene Visuals", GUILayout.Height(30)))
                ForceUpdateVisuals();

            serializedObject.ApplyModifiedProperties();
        }

        private void DrawBaseStyle()
        {
            EditorGUILayout.PropertyField(_rarityName);
            EditorGUILayout.Space(5);
            EditorGUILayout.LabelField("Overrides", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PropertyField(_frameOverride, new GUIContent("Frame Sprite"));
            EditorGUILayout.PropertyField(_frameTint, GUIContent.none, GUILayout.Width(50));
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PropertyField(_backgroundOverride, new GUIContent("BG Sprite"));
            EditorGUILayout.PropertyField(_backgroundTint, GUIContent.none,
                GUILayout.Width(50));
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(5);
            EditorGUILayout.PropertyField(_fontOverride);
            EditorGUILayout.PropertyField(_nameColor);
        }

        private void DrawHolographicSettings()
        {
            GUI.backgroundColor = _isHolographic.boolValue
                ? new Color(0.7f, 1f, 0.7f)
                : Color.white;
            EditorGUILayout.PropertyField(_isHolographic,
                new GUIContent("Enable Hologram"));
            GUI.backgroundColor = Color.white;

            if (!_isHolographic.boolValue)
            {
                EditorGUILayout.HelpBox(
                    "Enable to unlock premium VFX settings.", MessageType.Info);
                return;
            }

            EditorGUILayout.Space(10);
            DrawPresets();
            EditorGUILayout.Space(10);

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.BeginVertical();
            EditorGUILayout.PropertyField(_blendMode);
            EditorGUILayout.PropertyField(_brightness);
            EditorGUILayout.EndVertical();
            EditorGUILayout.PropertyField(_holoTexture, GUIContent.none,
                GUILayout.Width(60), GUILayout.Height(60));
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.LabelField("Animation", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_animationType);
            var p = (RarityProfile)target;
            EditorGUILayout.HelpBox(p.GetAnimationDescription(), MessageType.None);
            EditorGUILayout.PropertyField(_speed);
            EditorGUILayout.PropertyField(_tiling);
            EditorGUILayout.PropertyField(_distortionAmount);

            EditorGUILayout.Space(5);
            EditorGUILayout.LabelField("Appearance", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_rainbowMode);

            float min = _minAlpha.floatValue;
            float max = _maxAlpha.floatValue;
            EditorGUILayout.MinMaxSlider("Opacity", ref min, ref max, 0f, 1f);
            _minAlpha.floatValue = min;
            _maxAlpha.floatValue = max;

            EditorGUILayout.Space(5);
            EditorGUILayout.LabelField("Post Processing", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_enableScanlines);
            if (_enableScanlines.boolValue)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(_scanlineDensity);
                EditorGUILayout.PropertyField(_scanlineSpeed);
                EditorGUI.indentLevel--;
            }
            EditorGUILayout.PropertyField(_enableRimLight);
            if (_enableRimLight.boolValue)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(_rimStrength);
                EditorGUI.indentLevel--;
            }
        }

        private void DrawPresets()
        {
            EditorGUILayout.LabelField("Quick Presets", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("Golden Foil"))
                ApplyPreset(HoloAnimationType.DiagonalRain, 0.5f, false, 0.3f, 0.6f);

            if (GUILayout.Button("Rainbow"))
                ApplyPreset(HoloAnimationType.RainbowLoop, 1f, true, 0.5f, 0.8f);

            if (GUILayout.Button("Cyberpunk"))
            {
                ApplyPreset(HoloAnimationType.GlitchJump, 2f, false, 0.4f, 0.9f);
                _enableScanlines.boolValue = true;
                _distortionAmount.floatValue = 1.0f;
            }

            EditorGUILayout.EndHorizontal();
        }

        private void ApplyPreset(HoloAnimationType anim, float spd,
            bool rainbow, float minA, float maxA)
        {
            _animationType.enumValueIndex = (int)anim;
            _speed.floatValue = spd;
            _rainbowMode.boolValue = rainbow;
            _minAlpha.floatValue = minA;
            _maxAlpha.floatValue = maxA;
        }

        /// <summary>
        /// Previous version applied to ALL HoloEffects in the scene.
        /// </summary>
        private void ForceUpdateVisuals()
        {
            RarityProfile profile = (RarityProfile)target;

#if UNITY_2023_1_OR_NEWER
            var cards = Object.FindObjectsByType<CardRenderer>(FindObjectsSortMode.None);
#else
            var cards = Object.FindObjectsOfType<CardRenderer>();
#endif
            int updated = 0;
            foreach (var card in cards)
            {
                if (card.Data == null || card.Data.rarity != profile) continue;
                card.Initialize(card.Data);
                updated++;
            }

            Debug.Log($"[CraftCards] Updated {updated} card(s) using profile " +
                      $"'{profile.rarityName}'.");
        }

        private void DrawBanner()
        {
            if (_banner != null)
            {
                Rect rect = GUILayoutUtility.GetRect(0, 200);
                GUI.DrawTexture(rect, _banner, ScaleMode.ScaleToFit);
            }
            else
            {
                GUILayout.Space(10);
                GUILayout.Label("RARITY PROFILE", EditorStyles.boldLabel);
                Rect rect = EditorGUILayout.GetControlRect(false, 1);
                EditorGUI.DrawRect(rect, Color.gray);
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

        private void InitStyles()
        {
            if (_headerStyle == null)
                _headerStyle = new GUIStyle(EditorStyles.boldLabel);
        }
    }
}
#endif