#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

namespace CraftCards.Editor
{
    [CustomEditor(typeof(HandManager))]
    public class HandManagerEditor : UnityEditor.Editor
    {
        private Texture2D _banner;
        private GUIStyle _headerStyle;

        private SerializedProperty _layoutType;
        private SerializedProperty _arcAngle;
        private SerializedProperty _radius;
        private SerializedProperty _centerOffset;
        private SerializedProperty _linearSpacing;
        private SerializedProperty _linearOffset;

        // Events
        private SerializedProperty _onHandEmpty;
        private SerializedProperty _onCardCountChanged;

        private bool _showEvents = false;

        private void OnEnable()
        {
            _banner = Resources.Load<Texture2D>("CraftCardsBanner");

            _layoutType = serializedObject.FindProperty("layoutType");
            _arcAngle = serializedObject.FindProperty("_arcAngle");
            _radius = serializedObject.FindProperty("_radius");
            _centerOffset = serializedObject.FindProperty("_centerOffset");
            _linearSpacing = serializedObject.FindProperty("_linearSpacing");
            _linearOffset = serializedObject.FindProperty("_linearOffset");
            _onHandEmpty = serializedObject.FindProperty("OnHandEmpty");
            _onCardCountChanged = serializedObject.FindProperty("OnCardCountChanged");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            InitStyles();
            DrawBanner();
            EditorGUILayout.Space(10);

            // --- 1. Layout Type ---
            EditorGUILayout.BeginVertical("helpbox");
            EditorGUILayout.LabelField("Layout Mode", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_layoutType);
            EditorGUILayout.EndVertical();

            EditorGUILayout.Space(5);

            // --- 2. Layout Configuration (dynamic) ---
            HandLayoutType type = (HandLayoutType)_layoutType.enumValueIndex;

            if (type == HandLayoutType.Arc)
            {
                DrawSection("Arc Configuration", () =>
                {
                    EditorGUILayout.PropertyField(
                        _arcAngle,
                        new GUIContent(
                            "Arc Angle",
                            "Total spread angle of the card fan. " +
                            "Larger values = more spread."));

                    EditorGUILayout.PropertyField(
                        _radius,
                        new GUIContent(
                            "Radius",
                            "Distance from pivot point. " +
                            "Larger values = flatter arc."));

                    EditorGUILayout.PropertyField(
                        _centerOffset,
                        new GUIContent(
                            "Center Offset",
                            "Offset from this object's center. " +
                            "Move down to push arc below screen."));

                    EditorGUILayout.HelpBox(
                        "Select this object in Scene View to preview the arc " +
                        "with Gizmos.",
                        MessageType.Info);

                    // Arc presets
                    EditorGUILayout.Space(4);
                    EditorGUILayout.LabelField(
                        "Arc Presets", EditorStyles.miniBoldLabel);
                    EditorGUILayout.BeginHorizontal();

                    if (GUILayout.Button("Hearthstone"))
                        ApplyArcPreset(35f, 1500f, new Vector3(0, -1500, 0));

                    if (GUILayout.Button("Wide Fan"))
                        ApplyArcPreset(60f, 1200f, new Vector3(0, -1200, 0));

                    if (GUILayout.Button("Tight Fan"))
                        ApplyArcPreset(20f, 2000f, new Vector3(0, -2000, 0));

                    EditorGUILayout.EndHorizontal();
                });
            }
            else
            {
                DrawSection("Linear Configuration", () =>
                {
                    EditorGUILayout.PropertyField(
                        _linearSpacing,
                        new GUIContent(
                            "Card Spacing",
                            "Horizontal distance between cards in pixels."));

                    EditorGUILayout.PropertyField(
                        _linearOffset,
                        new GUIContent(
                            "Group Offset",
                            "Offset applied to the entire card group."));

                    EditorGUILayout.HelpBox(
                        "Linear mode is ideal for Roguelike upgrade screens " +
                        "and shop displays.",
                        MessageType.None);

                    // Linear presets
                    EditorGUILayout.Space(4);
                    EditorGUILayout.LabelField(
                        "Spacing Presets", EditorStyles.miniBoldLabel);
                    EditorGUILayout.BeginHorizontal();

                    if (GUILayout.Button("Compact (200px)"))
                    {
                        _linearSpacing.floatValue = 200f;
                        serializedObject.ApplyModifiedProperties();
                    }

                    if (GUILayout.Button("Standard (300px)"))
                    {
                        _linearSpacing.floatValue = 300f;
                        serializedObject.ApplyModifiedProperties();
                    }

                    if (GUILayout.Button("Wide (400px)"))
                    {
                        _linearSpacing.floatValue = 400f;
                        serializedObject.ApplyModifiedProperties();
                    }

                    EditorGUILayout.EndHorizontal();
                });
            }

            // --- 3. Events ---
            _showEvents = EditorGUILayout.Foldout(
                _showEvents, "Events", true, EditorStyles.foldoutHeader);

            if (_showEvents)
            {
                EditorGUILayout.BeginVertical("helpbox");
                EditorGUILayout.PropertyField(_onHandEmpty);
                EditorGUILayout.PropertyField(_onCardCountChanged);
                EditorGUILayout.HelpBox(
                    "OnHandEmpty: Useful for triggering draw animations " +
                    "or game state changes when the hand is cleared.\n\n" +
                    "OnCardCountChanged: Connect to a UI label to show " +
                    "remaining cards in hand.",
                    MessageType.None);
                EditorGUILayout.EndVertical();
            }

            EditorGUILayout.Space(5);

            // --- 4. Runtime State ---
            if (Application.isPlaying)
            {
                DrawSection("Runtime State", () =>
                {
                    var hand = (HandManager)target;

                    EditorGUILayout.BeginHorizontal();
                    GUILayout.Label("Cards in Hand:", EditorStyles.boldLabel);
                    GUI.color = hand.CardCount > 0
                        ? new Color(0.6f, 1f, 0.6f)
                        : Color.gray;
                    GUILayout.Label(hand.CardCount.ToString(), EditorStyles.boldLabel);
                    GUI.color = Color.white;
                    EditorGUILayout.EndHorizontal();

                    EditorGUILayout.LabelField(
                        $"Any Card Dragging: {hand.IsAnyCardDragging}",
                        EditorStyles.miniLabel);

                    EditorGUILayout.Space(4);

                    if (GUILayout.Button("Clear Hand", GUILayout.Height(26)))
                        hand.ClearHand();
                });
            }

            serializedObject.ApplyModifiedProperties();
        }

        // ---------------------------------------------------------------
        // HELPERS
        // ---------------------------------------------------------------

        private void ApplyArcPreset(float angle, float radius, Vector3 offset)
        {
            _arcAngle.floatValue = angle;
            _radius.floatValue = radius;
            _centerOffset.vector3Value = offset;
            serializedObject.ApplyModifiedProperties();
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
                GUILayout.Label("HAND MANAGER", EditorStyles.boldLabel);
                DrawLine(Color.gray);
            }
        }

        private void DrawSection(string title, System.Action content)
        {
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
            EditorGUILayout.BeginVertical("box");
            content.Invoke();
            EditorGUILayout.EndVertical();
        }

        private void DrawLine(Color color)
        {
            Rect rect = EditorGUILayout.GetControlRect(false, 1);
            EditorGUI.DrawRect(rect, color);
        }

        private void InitStyles()
        {
            if (_headerStyle == null)
                _headerStyle = new GUIStyle(EditorStyles.boldLabel);
        }
    }
}
#endif