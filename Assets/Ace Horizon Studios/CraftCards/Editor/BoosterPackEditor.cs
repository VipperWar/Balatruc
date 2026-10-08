#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using CraftCards.Demo;

namespace CraftCards.Editor
{
    [CustomEditor(typeof(BoosterPack))]
    public class BoosterPackEditor : UnityEditor.Editor
    {
        private Texture2D _banner;

        private SerializedProperty _topPart;
        private SerializedProperty _bodyPart;
        private SerializedProperty _flashOverlay;
        private SerializedProperty _ripThreshold;
        private SerializedProperty _shakeIntensity;
        private SerializedProperty _ripParticles;
        private SerializedProperty _flashCurve;
        private SerializedProperty OnPackOpened;

        private void OnEnable()
        {
            _banner = Resources.Load<Texture2D>("CraftCardsBanner");
            _topPart = serializedObject.FindProperty("_topPart");
            _bodyPart = serializedObject.FindProperty("_bodyPart");
            _flashOverlay = serializedObject.FindProperty("_flashOverlay");
            _ripThreshold = serializedObject.FindProperty("_ripThreshold");
            _shakeIntensity = serializedObject.FindProperty("_shakeIntensity");
            _ripParticles = serializedObject.FindProperty("_ripParticles");
            _flashCurve = serializedObject.FindProperty("_flashCurve");
            OnPackOpened = serializedObject.FindProperty("OnPackOpened");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawBanner();
            EditorGUILayout.Space(10);

            // Presets Bar
            EditorGUILayout.LabelField("Physics Presets", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Paper (Easy)")) ApplyPreset(80f, 3f);
            if (GUILayout.Button("Foil (Medium)")) ApplyPreset(150f, 5f);
            if (GUILayout.Button("Plastic (Hard)")) ApplyPreset(250f, 10f);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.Space(5);

            // 1. Setup
            DrawSection("Pack Parts", () => {
                EditorGUILayout.PropertyField(_topPart);
                EditorGUILayout.PropertyField(_bodyPart);
                if (_topPart.objectReferenceValue == null || _bodyPart.objectReferenceValue == null)
                    EditorGUILayout.HelpBox("Assign both Top and Body RectTransforms.", MessageType.Warning);
            });

            // 2. Physics
            DrawSection("Rip Physics", () => {
                EditorGUILayout.PropertyField(_ripThreshold);
                EditorGUILayout.PropertyField(_shakeIntensity);
            });

            // 3. VFX
            DrawSection("Visual Effects", () => {
                EditorGUILayout.PropertyField(_flashOverlay);
                EditorGUILayout.PropertyField(_flashCurve);
                EditorGUILayout.PropertyField(_ripParticles);
            });

            // 4. Events
            DrawSection("Events", () => {
                EditorGUILayout.PropertyField(OnPackOpened);
            });

            serializedObject.ApplyModifiedProperties();
        }

        private void ApplyPreset(float threshold, float shake)
        {
            _ripThreshold.floatValue = threshold;
            _shakeIntensity.floatValue = shake;
        }

        private void DrawBanner()
        {
            if (_banner != null)
            {
                Rect rect = GUILayoutUtility.GetRect(0, 150);
                GUI.DrawTexture(rect, _banner, ScaleMode.ScaleToFit);
            }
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