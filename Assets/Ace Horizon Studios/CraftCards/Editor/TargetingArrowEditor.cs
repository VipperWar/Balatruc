#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

namespace CraftCards.Editor
{
    [CustomEditor(typeof(TargetingArrow))]
    public class TargetingArrowEditor : UnityEditor.Editor
    {
        private Texture2D _banner;
        
        private SerializedProperty _segmentCount;
        private SerializedProperty _curveHeight;
        private SerializedProperty _dotSprite;
        private SerializedProperty _dotSize;

        private void OnEnable()
        {
            _banner = Resources.Load<Texture2D>("CraftCardsBanner");
            
            _segmentCount = serializedObject.FindProperty("_segmentCount");
            _curveHeight = serializedObject.FindProperty("_curveHeight");
            _dotSprite = serializedObject.FindProperty("_dotSprite");
            _dotSize = serializedObject.FindProperty("_dotSize");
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
            
            EditorGUILayout.BeginVertical("helpbox");
            GUILayout.Label("Spline Configuration", EditorStyles.boldLabel);
            EditorGUILayout.Space(4);
            
                EditorGUILayout.PropertyField(_segmentCount);
                EditorGUILayout.PropertyField(_curveHeight);
                EditorGUILayout.PropertyField(_dotSprite);
                EditorGUILayout.PropertyField(_dotSize);
            
            EditorGUILayout.EndVertical();

            serializedObject.ApplyModifiedProperties();
        }
    }
}
#endif
