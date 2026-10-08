using System.Collections.Generic;
using UnityEngine;

namespace CraftCards
{
    /// <summary>
    /// ScriptableObject that holds all the data for a single card.
    /// </summary>
    [CreateAssetMenu(fileName = "NewCard",
                     menuName = "CraftCards/Card Data",
                     order = 1)]
    public class CardData : ScriptableObject
    {
        #region Identity
        [Header("Core Identity")]
        [Tooltip("Unique identifier for database or save systems.")]
        public string id;

        [Tooltip("Name displayed on the card title.")]
        public string cardName;

        [Tooltip("Rarity profile that defines frame style, colors, and holo effects.")]
        public RarityProfile rarity;
        #endregion

        #region Content
        [Header("Description & Keywords")]
        [TextArea(3, 10)]
        [Tooltip("Main card text. Keywords defined in KeywordDB are auto-colored.")]
        public string description;
        #endregion

        [Header("Gameplay Effects")]
        [Tooltip("List of effects executed when this card is played.")]
        public List<CardEffectSO> playEffects = new List<CardEffectSO>();

        [Tooltip("Does this card require a target to be played?")]
        public bool requiresTarget = false;

        #region Visuals
        [Header("Visual Assets")]
        [Tooltip("The main artwork for the character or item.")]
        public Sprite illustration;

        [Tooltip("If true, illustration uses Full Art dimensions.")]
        public bool isFullArt = false;

        [Tooltip("Base frame sprite. Overridden by Rarity Profile if set.")]
        public Sprite baseFrame;

        [Tooltip("If enabled, frame is tinted by the Rarity Profile color.")]
        public bool useRarityTintColor = true;

        [Header("Background")]
        public Color backgroundColor = new Color(0.2f, 0.2f, 0.2f);
        #endregion

        #region Statistics
        [Header("Gem Configuration")]
        public Color gemColor = Color.cyan;
        public Sprite gemIcon;

        [Header("Stats")]
        [Tooltip("List of dynamic attributes (Attack, Defense, Mana).")]
        public List<CardStat> stats = new List<CardStat>();
        #endregion

        #region Tagging & Filtering
        [Header("Tags")]
        [Tooltip(
            "Arbitrary string tags for this card. " +
            "Used by DropZone tag validation and reward filtering systems. " +
            "Examples: 'Fire', 'Support', 'Rare', 'Attack'")]
        public List<string> tags = new List<string>();
        #endregion

        #region Map Integration
        [Header("Map Integration")]
        [Tooltip(
            "Node types where this card can appear as a reward. " +
            "Leave empty to allow this card in any context.\n\n" +
            "If using CraftMap, match these strings to NodeType enum values:\n" +
            "Enemy, EliteEnemy, RestSite, Treasure, Shop, Mystery, Boss, Start\n\n" +
            "This field has no effect without a filtering system — " +
            "it is data only.")]
        public List<string> rewardNodeTypes = new List<string>();

        [Tooltip(
            "Override the rarity visuals when this card is dropped as a reward " +
            "from a specific context (e.g. Boss always drops Legendary visual). " +
            "Leave null to use the card's default rarity.\n\n" +
            "String key matches a RarityProfile name, loaded at runtime by " +
            "your reward system. This field is a hint — no automatic behavior.")]
        public string rewardRarityOverrideKey = string.Empty;
        #endregion

        // ---------------------------------------------------------------
        // UTILITY
        // ---------------------------------------------------------------

        /// <summary>
        /// Returns true if this card has the specified tag (case-insensitive).
        /// </summary>
        public bool HasTag(string tag)
        {
            if (string.IsNullOrEmpty(tag)) return false;
            foreach (var t in tags)
            {
                if (string.Equals(t, tag,
                    System.StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        /// <summary>
        /// Returns true if this card can appear as a reward on the given node type.
        /// Pass the node type name as string (e.g. "RestSite", "Treasure").
        /// If rewardNodeTypes is empty, the card is valid for all contexts.
        /// </summary>
        public bool IsValidForNodeType(string nodeTypeName)
        {
            if (rewardNodeTypes == null || rewardNodeTypes.Count == 0)
                return true;

            foreach (var nt in rewardNodeTypes)
            {
                if (string.Equals(nt, nodeTypeName,
                    System.StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }
    }

    [System.Serializable]
    public struct CardStat
    {
        [Tooltip("Name of the stat (e.g. ATK).")]
        public string statName;

        [Tooltip("Numeric value.")]
        public int value;

        [Tooltip("Icon representing this stat.")]
        public Sprite icon;
    }
}