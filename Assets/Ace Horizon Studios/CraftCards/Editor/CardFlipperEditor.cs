#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

namespace CraftCards.Editor
{
    [CustomEditor(typeof(CardFlipper))]
    public class CardFlipperEditor : UnityEditor.Editor
    {
        private Texture2D _banner;
        
        private SerializedProperty _cardBackSprite;
        private SerializedProperty _flipDuration;

        private void OnEnable()
        {
            _banner = Resources.Load<Texture2D>("CraftCardsBanner");
            
            _cardBackSprite = serializedObject.FindProperty("_cardBackSprite");
            _flipDuration = serializedObject.FindProperty("_flipDuration");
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
            GUILayout.Label("3D Flip Animation", EditorStyles.boldLabel);
            EditorGUILayout.Space(4);
            
                EditorGUILayout.PropertyField(_cardBackSprite);
                EditorGUILayout.PropertyField(_flipDuration);
            
            EditorGUILayout.EndVertical();

            serializedObject.ApplyModifiedProperties();
        }
    }
}
#endif
