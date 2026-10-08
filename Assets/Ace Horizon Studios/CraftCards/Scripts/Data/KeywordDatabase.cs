using UnityEngine;
using System.Collections.Generic;

namespace CraftCards
{
    /// <summary>
    /// Stores global keywords for the TextFormatter system.
    /// Allows defining specific colors and styles for words like "Fire", "Damage", etc.
    /// </summary>
    [CreateAssetMenu(menuName = "CraftCards/Keyword Database", fileName = "KeywordDB")]
    public class KeywordDatabase : ScriptableObject
    {
        [System.Serializable]
        public struct KeywordEntry
        {
            [Tooltip("The word to detect in descriptions (Case Insensitive).")]
            public string word;

            [Tooltip("The color to apply to the text.")]
            public Color color;

            [Tooltip("Should the text be bold?")]
            public bool bold;

            [Tooltip("Should the text be italicized?")]
            public bool italic;
        }

        [Header("Configuration")]
        [Tooltip("List of all keywords to highlight.")]
        public List<KeywordEntry> keywords = new List<KeywordEntry>();

        /// <summary>
        /// Loads the default database from the Resources folder.
        /// Ensure the file is named 'KeywordDB'.
        /// </summary>
        public static KeywordDatabase LoadDefault()
        {
            return Resources.Load<KeywordDatabase>("KeywordDB");
        }
    }
}