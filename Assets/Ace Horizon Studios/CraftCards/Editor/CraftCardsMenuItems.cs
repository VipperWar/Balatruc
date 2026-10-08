#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.IO;

namespace CraftCards.Editor
{
    public static class CraftCardsMenuItems
    {
        private const string MENU_ROOT = "Tools/CraftCards/";

        [MenuItem(MENU_ROOT + "Create/Card Data", false, 20)]
        public static void CreateCardData()
        {
            EditorApplication.ExecuteMenuItem("Assets/Create/CraftCards/Card Data");
        }

        [MenuItem(MENU_ROOT + "Create/Rarity Profile", false, 21)]
        public static void CreateRarityProfile()
        {
            EditorApplication.ExecuteMenuItem(
                "Assets/Create/CraftCards/Rarity Profile");
        }

        [MenuItem(MENU_ROOT + "Create/Keyword Database", false, 22)]
        public static void CreateKeywordDatabase()
        {
            EditorApplication.ExecuteMenuItem(
                "Assets/Create/CraftCards/Keyword Database");
        }

        [MenuItem(MENU_ROOT + "Demo Scenes/Classic TCG", false, 40)]
        public static void OpenClassicDemo()
        {
            OpenScene("01_ClassicGame");
        }

        [MenuItem(MENU_ROOT + "Demo Scenes/Roguelike Choice", false, 41)]
        public static void OpenRoguelikeDemo()
        {
            OpenScene("02_RoguelikeChoice");
        }

        [MenuItem(MENU_ROOT + "Demo Scenes/Booster Opening", false, 42)]
        public static void OpenBoosterDemo()
        {
            OpenScene("03_BoosterOpening");
        }

        [MenuItem(MENU_ROOT + "Utilities/Invalidate Keyword Cache", false, 60)]
        public static void InvalidateKeywordCache()
        {
            TextFormatter.InvalidateCache();
            Debug.Log("[CraftCards] Keyword cache invalidated.");
        }

        [MenuItem(MENU_ROOT + "Utilities/Refresh All Active Cards", false, 61)]
        public static void RefreshAllActiveCards()
        {
            if (!Application.isPlaying)
            {
                EditorUtility.DisplayDialog(
                    "CraftCards",
                    "This action requires Play Mode.", "OK");
                return;
            }

#if UNITY_2023_1_OR_NEWER
            var cards = Object.FindObjectsByType<CardRenderer>(
                FindObjectsSortMode.None);
#else
            var cards = Object.FindObjectsOfType<CardRenderer>();
#endif
            int count = 0;
            foreach (var card in cards)
            {
                if (card.Data != null)
                {
                    card.Initialize(card.Data);
                    count++;
                }
            }

            Debug.Log($"[CraftCards] Refreshed {count} active card(s).");
        }

        [MenuItem(MENU_ROOT + "Documentation/Open Manual (PDF)", false, 80)]
        public static void OpenManual()
        {
            string[] guids = AssetDatabase.FindAssets(
                "CraftCards_Manual t:DefaultAsset");

            if (guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                string fullPath = Path.GetFullPath(path);
                Application.OpenURL("file:///" + fullPath);
            }
            else
            {
                EditorUtility.DisplayDialog(
                    "Manual Not Found",
                    "Could not find 'CraftCards_Manual.pdf'.\n" +
                    "Please check the _Documentation folder.", "OK");
            }
        }

        [MenuItem(MENU_ROOT + "Documentation/Visit Website", false, 81)]
        public static void OpenWebsite()
        {
            Application.OpenURL("https://www.acehorizonstudio.com");
        }

        [MenuItem(MENU_ROOT + "Documentation/Leave a Review", false, 82)]
        public static void OpenReview()
        {
            Application.OpenURL(
                "https://assetstore.unity.com/publishers/135380");
        }

        private static void OpenScene(string sceneNamePartial)
        {
            string[] guids = AssetDatabase.FindAssets("t:Scene " + sceneNamePartial);

            if (guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    EditorSceneManager.OpenScene(path);
            }
            else
            {
                EditorUtility.DisplayDialog(
                    "Scene Not Found",
                    $"Could not find scene '{sceneNamePartial}'.", "OK");
            }
        }
    }
}
#endif