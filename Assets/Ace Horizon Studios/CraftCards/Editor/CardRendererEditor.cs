#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

namespace CraftCards.Editor
{
    [CustomEditor(typeof(CardRenderer))]
    public class CardRendererEditor : UnityEditor.Editor
    {
        private Texture2D _banner;

        // Properties
        private SerializedProperty _nameText;
        private SerializedProperty _descriptionText;
        private SerializedProperty _backgroundImage;
        private SerializedProperty _illustrationImage;
        private SerializedProperty _frameImage;
        private SerializedProperty _gemImage;
        private SerializedProperty _gemIconImage;
        private SerializedProperty _holoOverlayImage;
        private SerializedProperty _holoController;
        private SerializedProperty _statsContainer;
        private SerializedProperty _statPrefab;

        // Layout Properties
        private SerializedProperty _regularArtSize;
        private SerializedProperty _regularArtPosition;
        private SerializedProperty _fullArtSize;
        private SerializedProperty _fullArtPosition;

        private void OnEnable()
        {
            _banner = Resources.Load<Texture2D>("CraftCardsBanner");
            _nameText = serializedObject.FindProperty("_nameText");
            _descriptionText = serializedObject.FindProperty("_descriptionText");
            _backgroundImage = serializedObject.FindProperty("_backgroundImage");
            _illustrationImage = serializedObject.FindProperty("_illustrationImage");
            _frameImage = serializedObject.FindProperty("_frameImage");
            _gemImage = serializedObject.FindProperty("_gemImage");
            _gemIconImage = serializedObject.FindProperty("_gemIconImage");
            _holoOverlayImage = serializedObject.FindProperty("_holoOverlayImage");
            _holoController = serializedObject.FindProperty("_holoController");
            _statsContainer = serializedObject.FindProperty("_statsContainer");
            _statPrefab = serializedObject.FindProperty("_statPrefab");

            // Link new properties
            _regularArtSize = serializedObject.FindProperty("_regularArtSize");
            _regularArtPosition = serializedObject.FindProperty("_regularArtPosition");
            _fullArtSize = serializedObject.FindProperty("_fullArtSize");
            _fullArtPosition = serializedObject.FindProperty("_fullArtPosition");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            if (_banner != null)
            {
                Rect rect = GUILayoutUtility.GetRect(0, 150);
                GUI.DrawTexture(rect, _banner, ScaleMode.ScaleToFit);
            }
            else
            {
                GUILayout.Label("CARD RENDERER", EditorStyles.boldLabel);
            }

            EditorGUILayout.Space(10);

            // 1. Text
            DrawSection("1. Typography", () => {
                EditorGUILayout.PropertyField(_nameText);
                EditorGUILayout.PropertyField(_descriptionText);
            });

            // 2. Layers
            DrawSection("2. Visual Layers", () => {
                EditorGUILayout.PropertyField(_illustrationImage);
                EditorGUILayout.PropertyField(_frameImage);
                EditorGUILayout.PropertyField(_backgroundImage);
                EditorGUILayout.HelpBox("Order: Background < Illustration < Frame", MessageType.Info);
            });

            // 3. Art Layout (NEW SECTION)
            DrawSection("3. Art Layout Calibration", () => {
                EditorGUILayout.LabelField("Regular Mode", EditorStyles.boldLabel);
                EditorGUILayout.PropertyField(_regularArtSize, new GUIContent("Size"));
                EditorGUILayout.PropertyField(_regularArtPosition, new GUIContent("Position Offset"));

                EditorGUILayout.Space(5);
                EditorGUILayout.LabelField("Full Art Mode", EditorStyles.boldLabel);
                EditorGUILayout.PropertyField(_fullArtSize, new GUIContent("Size"));
                EditorGUILayout.PropertyField(_fullArtPosition, new GUIContent("Position Offset"));

                EditorGUILayout.HelpBox("Adjust these values to perfectly align your pixel art inside the frame.", MessageType.None);
            });

            // 4. Decorations
            DrawSection("4. Decorations", () => {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.PropertyField(_gemImage);
                EditorGUILayout.PropertyField(_gemIconImage);
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.LabelField("Holographic System", EditorStyles.boldLabel);
                EditorGUILayout.PropertyField(_holoOverlayImage);
                EditorGUILayout.PropertyField(_holoController);
            });

            // 5. Stats
            DrawSection("5. Statistics", () => {
                EditorGUILayout.PropertyField(_statsContainer);
                EditorGUILayout.PropertyField(_statPrefab);
            });

            // Debug
            if (Application.isPlaying)
            {
                EditorGUILayout.Space(10);
                CardRenderer renderer = (CardRenderer)target;
                if (renderer.Data != null)
                {
                    if (GUILayout.Button($"Refresh: {renderer.Data.cardName}"))
                    {
                        renderer.Initialize(renderer.Data);
                    }
                }
            }

            serializedObject.ApplyModifiedProperties();
        }

        private void DrawSection(string title, System.Action content)
        {
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
            EditorGUILayout.BeginVertical("helpbox");
            content.Invoke();
            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(5);
        }
    }
}
#endif