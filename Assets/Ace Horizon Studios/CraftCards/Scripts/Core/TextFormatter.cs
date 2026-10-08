using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace CraftCards
{
    /// <summary>
    /// Static utility responsible for parsing strings and applying Rich Text formatting
    /// based on the KeywordDatabase.
    /// </summary>
    public static class TextFormatter
    {
        // --- Cache ---
        private static KeywordDatabase _database;

        // Compiled regex cache: keyword → (pattern, replacement)
        private static readonly Dictionary<string, (Regex pattern, string colorHex, bool bold, bool italic)>
            _compiledCache = new Dictionary<string, (Regex, string, bool, bool)>();

        private static bool _cacheBuilt = false;

        // ---------------------------------------------------------------
        // PUBLIC API
        // ---------------------------------------------------------------

        /// <summary>
        /// Formats the input text by replacing keywords with their colored/styled versions.
        /// Regex patterns are compiled once and cached until InvalidateCache() is called.
        /// </summary>
        public static string Format(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;

            EnsureCacheReady();

            if (_compiledCache.Count == 0) return text;

            string result = text;

            foreach (var kvp in _compiledCache)
            {
                var (pattern, colorHex, bold, italic) = kvp.Value;

                string replacement = kvp.Key;
                if (bold) replacement = $"<b>{replacement}</b>";
                if (italic) replacement = $"<i>{replacement}</i>";
                replacement = $"<color=#{colorHex}>{replacement}</color>";

                result = pattern.Replace(result, replacement);
            }

            return result;
        }

        /// <summary>
        /// Forces the cache to be rebuilt on the next Format() call.
        /// Call this in the Editor when KeywordDB is modified at runtime.
        /// </summary>
        public static void InvalidateCache()
        {
            _compiledCache.Clear();
            _cacheBuilt = false;
            _database = null;
        }

        // ---------------------------------------------------------------
        // PRIVATE
        // ---------------------------------------------------------------

        private static void EnsureCacheReady()
        {
            // Check if static reference was destroyed (domain reload in editor)
            if (_database != null && !ReferenceEquals(_database, null))
            {
                // Unity overrides == operator; use ReferenceEquals to detect
                // destroyed objects without triggering Unity's null check overhead
                try
                {
                    // Accessing .name forces Unity to check if object is alive
                    var _ = _database.name;
                }
                catch
                {
                    // Object was destroyed — invalidate
                    InvalidateCache();
                }
            }

            if (_cacheBuilt) return;

            // Load database
            _database = KeywordDatabase.LoadDefault();

            if (_database == null)
            {
                Debug.LogWarning(
                    "[CraftCards] KeywordDB not found! " +
                    "Ensure a 'KeywordDB' asset exists inside a 'Resources' folder.");
                return;
            }

            BuildCache();
        }

        private static void BuildCache()
        {
            _compiledCache.Clear();

            foreach (var entry in _database.keywords)
            {
                if (string.IsNullOrEmpty(entry.word)) continue;
                if (_compiledCache.ContainsKey(entry.word)) continue;

                // Compile once with RegexOptions.Compiled for runtime performance
                var pattern = new Regex(
                    $@"\b{Regex.Escape(entry.word)}\b",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled);

                string colorHex = ColorUtility.ToHtmlStringRGB(entry.color);

                _compiledCache[entry.word] = (pattern, colorHex, entry.bold, entry.italic);
            }

            _cacheBuilt = true;
        }

#if UNITY_EDITOR
        /// <summary>
        /// Called automatically when the Editor reloads scripts or assets.
        /// Prevents stale Regex cache after hot-reload.
        /// </summary>
        [UnityEditor.Callbacks.DidReloadScripts]
        private static void OnScriptsReloaded()
        {
            InvalidateCache();
        }
#endif
    }
}