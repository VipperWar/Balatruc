#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

namespace CraftCards.Editor
{
    [CustomEditor(typeof(DropZone))]
    public class DropZoneEditor : UnityEditor.Editor
    {
        private Texture2D _banner;

        private SerializedProperty _type;
        private SerializedProperty _destroyOnDrop;

        // Stacking
        private SerializedProperty _maxCards;
        private SerializedProperty _stackOffset;
        private SerializedProperty _stackRotationOffset;

        // Tag validation
        private SerializedProperty _acceptedTags;

        // Events
        private SerializedProperty _onCardDropped;
        private SerializedProperty _onCardRejected;

        private bool _showEvents = true;

        private void OnEnable()
        {
            _banner = Resources.Load<Texture2D>("CraftCardsBanner");

            _type = serializedObject.FindProperty("_type");
            _destroyOnDrop = serializedObject.FindProperty("_destroyOnDrop");
            _maxCards = serializedObject.FindProperty("_maxCards");
            _stackOffset = serializedObject.FindProperty("_stackOffset");
            _stackRotationOffset = serializedObject.FindProperty("_stackRotationOffset");
            _acceptedTags = serializedObject.FindProperty("_acceptedTags");
            _onCardDropped = serializedObject.FindProperty("OnCardDropped");
            _onCardRejected = serializedObject.FindProperty("OnCardRejected");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            if (_banner != null)
            {
                Rect rect = GUILayoutUtility.GetRect(0, 150);
                GUI.DrawTexture(rect, _banner, ScaleMode.ScaleToFit);
            }

            EditorGUILayout.Space(8);

            // --- 1. Zone Identity ---
            DrawSection("Zone Identity", () =>
            {
                EditorGUILayout.PropertyField(_type);
                DrawZoneTypeHint();

                EditorGUILayout.Space(4);
                EditorGUILayout.PropertyField(_destroyOnDrop);

                if (_destroyOnDrop.boolValue)
                    EditorGUILayout.HelpBox(
                        "Card GameObject will be destroyed immediately on drop. " +
                        "Use for Graveyard / Discard zones.",
                        MessageType.Warning);
            });

            // --- 2. Stacking Settings ---
            DrawSection("Stacking Settings", () =>
            {
                EditorGUILayout.PropertyField(
                    _maxCards,
                    new GUIContent(
                        "Max Cards",
                        "Maximum cards allowed in this zone. " +
                        "0 = unlimited."));

                if (_maxCards.intValue > 0)
                {
                    // Runtime card count
                    if (Application.isPlaying)
                    {
                        var zone = (DropZone)target;
                        float fill = (float)zone.CardCount / _maxCards.intValue;

                        EditorGUILayout.BeginHorizontal();
                        EditorGUI.ProgressBar(
                            EditorGUILayout.GetControlRect(false, 16),
                            fill,
                            $"{zone.CardCount} / {_maxCards.intValue}");
                        EditorGUILayout.EndHorizontal();
                    }
                }

                EditorGUILayout.Space(4);
                EditorGUILayout.PropertyField(
                    _stackOffset,
                    new GUIContent(
                        "Stack Offset",
                        "Pixel offset applied to each successive card. " +
                        "Prevents stacking. E.g. (30, 0) = horizontal spread."));

                EditorGUILayout.PropertyField(
                    _stackRotationOffset,
                    new GUIContent(
                        "Stack Rotation",
                        "Degrees of rotation per card. " +
                        "Alternates direction for a natural spread."));

                EditorGUILayout.HelpBox(
                    "Gizmos show a 3-card stack preview in Scene View.",
                    MessageType.None);
            });

            // --- 3. Tag Validation ---
            DrawSection("Tag Validation", () =>
            {
                EditorGUILayout.PropertyField(_acceptedTags, true);

                if (_acceptedTags.arraySize == 0)
                {
                    EditorGUILayout.HelpBox(
                        "No tag filter active — all cards are accepted.",
                        MessageType.Info);
                }
                else
                {
                    EditorGUILayout.HelpBox(
                        "Only cards whose Tags list contains at least one " +
                        "matching tag will be accepted.\n" +
                        "Tags are defined in CardData → Tags & Filtering.",
                        MessageType.None);
                }
            });

            // --- 4. Events ---
            _showEvents = EditorGUILayout.Foldout(
                _showEvents, "Events", true, EditorStyles.foldoutHeader);

            if (_showEvents)
            {
                EditorGUILayout.BeginVertical("helpbox");
                EditorGUILayout.PropertyField(_onCardDropped);
                EditorGUILayout.PropertyField(_onCardRejected);
                EditorGUILayout.HelpBox(
                    "OnCardDropped: Card successfully placed in this zone.\n" +
                    "OnCardRejected: Card failed tag or capacity validation.",
                    MessageType.None);
                EditorGUILayout.EndVertical();
            }

            EditorGUILayout.Space(5);

            // --- 5. Runtime State ---
            if (Application.isPlaying)
            {
                DrawSection("Runtime State", () =>
                {
                    var zone = (DropZone)target;

                    EditorGUILayout.BeginHorizontal();
                    GUILayout.Label("Cards in Zone:", EditorStyles.boldLabel);

                    GUI.color = zone.CardCount == 0
                        ? Color.gray
                        : new Color(0.6f, 1f, 0.6f);
                    GUILayout.Label(
                        zone.CardCount.ToString(), EditorStyles.boldLabel);
                    GUI.color = Color.white;
                    EditorGUILayout.EndHorizontal();

                    if (GUILayout.Button("Clear Zone", GUILayout.Height(26)))
                        zone.ClearZone(false);

                    if (GUILayout.Button("Clear Zone + Destroy Cards",
                        GUILayout.Height(26)))
                        zone.ClearZone(true);
                });
            }

            serializedObject.ApplyModifiedProperties();
        }

        // ---------------------------------------------------------------
        // HELPERS
        // ---------------------------------------------------------------

        private void DrawZoneTypeHint()
        {
            DropZone.ZoneType currentType =
                (DropZone.ZoneType)_type.enumValueIndex;

            switch (currentType)
            {
                case DropZone.ZoneType.Graveyard:
                    EditorGUILayout.HelpBox(
                        "Graveyard: Cards dropped here are removed from play. " +
                        "Consider enabling 'Destroy On Drop'.",
                        MessageType.Info);
                    break;

                case DropZone.ZoneType.Board:
                    EditorGUILayout.HelpBox(
                        "Board: Main play area. " +
                        "Cards stay here until removed by game logic.",
                        MessageType.None);
                    break;

                case DropZone.ZoneType.Hand:
                    EditorGUILayout.HelpBox(
                        "Hand: Returns cards to hand. " +
                        "Consider pairing with HandManager.RegisterCard().",
                        MessageType.None);
                    break;

                case DropZone.ZoneType.Void:
                    EditorGUILayout.HelpBox(
                        "Void: Cards disappear without game logic. " +
                        "Useful for tutorial discard prompts.",
                        MessageType.None);
                    break;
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