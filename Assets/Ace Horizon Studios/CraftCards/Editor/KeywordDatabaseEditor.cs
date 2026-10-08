#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using CraftCards;

namespace CraftCards.Editor
{
    [CustomEditor(typeof(KeywordDatabase))]
    public class KeywordDatabaseEditor : UnityEditor.Editor
    {
        private Texture2D _banner;
        private SerializedProperty _keywords;

        private void OnEnable()
        {
            _banner = Resources.Load<Texture2D>("CraftCardsBanner");
            _keywords = serializedObject.FindProperty("keywords");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            if (_banner != null)
            {
                Rect rect = GUILayoutUtility.GetRect(0, 200);
                GUI.DrawTexture(rect, _banner, ScaleMode.ScaleToFit);
            }

            EditorGUILayout.Space(10);

            EditorGUILayout.BeginVertical("helpbox");
            EditorGUILayout.LabelField("Dictionary Configuration", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Words defined here will be automatically colored in Card Descriptions.", MessageType.Info);

            // Custom List Drawing logic could go here, but PropertyField is stable for now
            // To make it truly premium, we just ensure it's framed nicely
            EditorGUILayout.PropertyField(_keywords, true);

            EditorGUILayout.EndVertical();

            // Quick Add Button
            if (GUILayout.Button("+ Add New Keyword", GUILayout.Height(30)))
            {
                _keywords.InsertArrayElementAtIndex(_keywords.arraySize);
                var element = _keywords.GetArrayElementAtIndex(_keywords.arraySize - 1);
                element.FindPropertyRelative("word").stringValue = "New Word";
                element.FindPropertyRelative("color").colorValue = Color.yellow;
            }

            serializedObject.ApplyModifiedProperties();
        }
    }
}
#endif