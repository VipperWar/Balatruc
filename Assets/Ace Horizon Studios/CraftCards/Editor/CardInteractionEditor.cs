#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

namespace CraftCards.Editor
{
    [CustomEditor(typeof(CardInteraction))]
    public class CardInteractionEditor : UnityEditor.Editor
    {
        private Texture2D _banner;

        private SerializedProperty _visualTarget;
        private SerializedProperty _isDraggable;
        private SerializedProperty _isClickable;
        private SerializedProperty _moveSettings;
        private SerializedProperty _juiceSettings;
        private SerializedProperty _onCardClicked;

        // MovementSettings children
        private SerializedProperty _hoverScale;
        private SerializedProperty _hoverYOffset;
        private SerializedProperty _moveSpeed;
        private SerializedProperty _rotationSpeed;
        private SerializedProperty _tiltIntensity;
        private SerializedProperty _hoverExitDebounce;

        // JuiceSettings children
        private SerializedProperty _spawnScaleCurve;
        private SerializedProperty _spawnRotationShake;
        private SerializedProperty _spawnDuration;
        private SerializedProperty _zoneHoverScale;
        private SerializedProperty _zonePulseSpeed;
        private SerializedProperty _selectScaleCurve;
        private SerializedProperty _selectAlphaCurve;
        private SerializedProperty _selectDuration;
        private SerializedProperty _lockedAlpha;

        private bool _showMovement = true;
        private bool _showJuice = true;

        private void OnEnable()
        {
            _banner = Resources.Load<Texture2D>("CraftCardsBanner");

            _visualTarget = serializedObject.FindProperty("_visualTarget");
            _isDraggable = serializedObject.FindProperty("_isDraggable");
            _isClickable = serializedObject.FindProperty("_isClickable");
            _moveSettings = serializedObject.FindProperty("_moveSettings");
            _juiceSettings = serializedObject.FindProperty("_juiceSettings");
            _onCardClicked = serializedObject.FindProperty("OnCardClicked");

            // MovementSettings fields
            _hoverScale = _moveSettings.FindPropertyRelative("hoverScale");
            _hoverYOffset = _moveSettings.FindPropertyRelative("hoverYOffset");
            _moveSpeed = _moveSettings.FindPropertyRelative("moveSpeed");
            _rotationSpeed = _moveSettings.FindPropertyRelative("rotationSpeed");
            _tiltIntensity = _moveSettings.FindPropertyRelative("tiltIntensity");
            _hoverExitDebounce = _moveSettings.FindPropertyRelative("hoverExitDebounce");

            // JuiceSettings fields
            _spawnScaleCurve = _juiceSettings.FindPropertyRelative("spawnScaleCurve");
            _spawnRotationShake = _juiceSettings.FindPropertyRelative("spawnRotationShake");
            _spawnDuration = _juiceSettings.FindPropertyRelative("spawnDuration");
            _zoneHoverScale = _juiceSettings.FindPropertyRelative("zoneHoverScale");
            _zonePulseSpeed = _juiceSettings.FindPropertyRelative("zonePulseSpeed");
            _selectScaleCurve = _juiceSettings.FindPropertyRelative("selectScaleCurve");
            _selectAlphaCurve = _juiceSettings.FindPropertyRelative("selectAlphaCurve");
            _selectDuration = _juiceSettings.FindPropertyRelative("selectDuration");
            _lockedAlpha = _juiceSettings.FindPropertyRelative("lockedAlpha");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            DrawBanner();
            EditorGUILayout.Space(10);

            // --- Presets ---
            DrawPresetBar();
            EditorGUILayout.Space(5);

            // --- 1. Architecture ---
            DrawSection("Architecture", () =>
            {
                EditorGUILayout.PropertyField(_visualTarget);
                if (_visualTarget.objectReferenceValue == null)
                {
                    EditorGUILayout.HelpBox(
                        "Recommended: Assign a child 'Visuals' object to enable " +
                        "smooth hovering without jitter.",
                        MessageType.Warning);
                }
            });

            // --- 2. Interaction Rules ---
            DrawSection("Interaction Rules", () =>
            {
                EditorGUILayout.PropertyField(_isDraggable);
                EditorGUILayout.PropertyField(_isClickable);

                // Locked state info
                if (Application.isPlaying)
                {
                    var target = (CardInteraction)this.target;
                    EditorGUILayout.Space(4);
                    EditorGUILayout.BeginHorizontal();

                    GUI.color = target.IsLocked
                        ? new Color(1f, 0.6f, 0.6f)
                        : new Color(0.6f, 1f, 0.6f);
                    EditorGUILayout.LabelField(
                        $"Runtime State: {(target.IsLocked ? "LOCKED" : "UNLOCKED")}",
                        EditorStyles.boldLabel);
                    GUI.color = Color.white;

                    if (GUILayout.Button(
                        target.IsLocked ? "Unlock" : "Lock",
                        GUILayout.Width(60)))
                    {
                        target.SetLocked(!target.IsLocked);
                    }

                    EditorGUILayout.EndHorizontal();
                }
            });

            // --- 3. Physics & Motion ---
            _showMovement = DrawFoldout("Physics & Motion", _showMovement);
            if (_showMovement)
            {
                EditorGUILayout.BeginVertical("helpbox");

                EditorGUILayout.LabelField("Hover", EditorStyles.miniBoldLabel);
                EditorGUILayout.PropertyField(_hoverScale);
                EditorGUILayout.PropertyField(_hoverYOffset);

                EditorGUILayout.Space(4);
                EditorGUILayout.LabelField("Movement", EditorStyles.miniBoldLabel);
                EditorGUILayout.PropertyField(_moveSpeed);
                EditorGUILayout.PropertyField(_rotationSpeed);
                EditorGUILayout.PropertyField(_tiltIntensity);

                EditorGUILayout.Space(4);

                EditorGUILayout.LabelField("Anti-Flicker", EditorStyles.miniBoldLabel);
                EditorGUILayout.PropertyField(
                    _hoverExitDebounce,
                    new GUIContent(
                        "Hover Exit Debounce",
                        "Seconds before confirming pointer exit. " +
                        "Increase on mobile or low framerates to prevent hover flicker."));

                EditorGUILayout.HelpBox(
                    "Default: 0.05s (PC) — Recommended: 0.1s+ (Mobile)",
                    MessageType.None);

                EditorGUILayout.EndVertical();
            }

            // --- 4. Juice & VFX ---
            _showJuice = DrawFoldout("Juice & VFX", _showJuice);
            if (_showJuice)
            {
                EditorGUILayout.BeginVertical("helpbox");

                EditorGUILayout.LabelField("Spawn Animation", EditorStyles.miniBoldLabel);
                EditorGUILayout.PropertyField(_spawnScaleCurve);
                EditorGUILayout.PropertyField(_spawnRotationShake);
                EditorGUILayout.PropertyField(_spawnDuration);

                EditorGUILayout.Space(4);
                EditorGUILayout.LabelField("Drop Zone Feedback",
                    EditorStyles.miniBoldLabel);
                EditorGUILayout.PropertyField(_zoneHoverScale);
                EditorGUILayout.PropertyField(_zonePulseSpeed);

                EditorGUILayout.Space(4);
                EditorGUILayout.LabelField("Selection Animation",
                    EditorStyles.miniBoldLabel);
                EditorGUILayout.PropertyField(_selectScaleCurve);
                EditorGUILayout.PropertyField(_selectAlphaCurve);
                EditorGUILayout.PropertyField(_selectDuration);

                EditorGUILayout.Space(4);

                EditorGUILayout.LabelField("Locked State", EditorStyles.miniBoldLabel);
                EditorGUILayout.PropertyField(
                    _lockedAlpha,
                    new GUIContent(
                        "Locked Alpha",
                        "Transparency applied when SetLocked(true) is called. " +
                        "Provides visual feedback that this card cannot be interacted with."));

                EditorGUILayout.EndVertical();
            }

            // --- 5. Events ---
            DrawSection("Events", () =>
            {
                EditorGUILayout.PropertyField(_onCardClicked);
            });

            // --- 6. Runtime Debug ---
            if (Application.isPlaying)
            {
                DrawSection("Runtime Debug", () =>
                {
                    var card = (CardInteraction)target;
                    EditorGUILayout.LabelField(
                        $"Is Dragging:  {card.IsDragging}",
                        EditorStyles.miniLabel);
                    EditorGUILayout.LabelField(
                        $"Is Hovering:  {card.IsHovering}",
                        EditorStyles.miniLabel);
                    EditorGUILayout.LabelField(
                        $"Is Locked:    {card.IsLocked}",
                        EditorStyles.miniLabel);

                    EditorGUILayout.Space(4);

                    if (GUILayout.Button("Trigger Selection Effect"))
                        card.TriggerSelectionEffect();

                    EditorGUILayout.BeginHorizontal();
                    if (GUILayout.Button("Reset Visual State"))
                        card.ResetVisualState();
                    if (GUILayout.Button("Set Hover ON"))
                        card.SetHoverState(true);
                    if (GUILayout.Button("Set Hover OFF"))
                        card.SetHoverState(false);
                    EditorGUILayout.EndHorizontal();
                });
            }

            serializedObject.ApplyModifiedProperties();
        }

        // ---------------------------------------------------------------
        // PRESETS
        // ---------------------------------------------------------------

        private void DrawPresetBar()
        {
            EditorGUILayout.LabelField("Quick Physics Presets", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button(new GUIContent(
                "TCG Standard", "Balanced — good for most card games"),
                GUILayout.Height(26)))
                ApplyPreset(15f, 10f, 20f, 1.2f, 40f, 0.05f);

            if (GUILayout.Button(new GUIContent(
                "Action RPG", "Snappy — fast response"),
                GUILayout.Height(26)))
                ApplyPreset(30f, 20f, 30f, 1.1f, 30f, 0.03f);

            if (GUILayout.Button(new GUIContent(
                "Magical", "Floaty — smooth and dreamy"),
                GUILayout.Height(26)))
                ApplyPreset(5f, 5f, 10f, 1.3f, 60f, 0.1f);

            if (GUILayout.Button(new GUIContent(
                "Mobile", "Mobile-safe debounce"),
                GUILayout.Height(26)))
                ApplyPreset(12f, 8f, 15f, 1.15f, 35f, 0.15f);

            EditorGUILayout.EndHorizontal();
        }

        private void ApplyPreset(
            float speed, float rot, float tilt,
            float scale, float yOffset, float debounce)
        {
            _moveSpeed.floatValue = speed;
            _rotationSpeed.floatValue = rot;
            _tiltIntensity.floatValue = tilt;
            _hoverScale.floatValue = scale;
            _hoverYOffset.floatValue = yOffset;
            _hoverExitDebounce.floatValue = debounce;
            serializedObject.ApplyModifiedProperties();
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

        private bool DrawFoldout(string title, bool expanded)
        {
            EditorGUILayout.Space(5);
            expanded = EditorGUILayout.Foldout(expanded, title, true,
                EditorStyles.foldoutHeader);
            return expanded;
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
                var style = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 18,
                    fontStyle = FontStyle.Bold
                };
                style.normal.textColor = Color.gray;
                GUILayout.Label("CARD INTERACTION", style);
            }
        }
    }
}
#endif