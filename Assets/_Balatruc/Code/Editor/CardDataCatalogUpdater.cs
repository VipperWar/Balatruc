using System;
using System.Collections.Generic;
using System.IO;
using Balatruc.Deck;
using CraftCards;
using UnityEditor;
using UnityEngine;

namespace Balatruc.EditorTools
{
    /// <summary>
    /// Mantiene actualizado <c>Assets/_Balatruc/Resources/CardDataCatalog.asset</c> con todos los <see cref="CardData"/>
    /// del proyecto (baraja española + cartas especiales + reyes) para que <see cref="PlayerCardCollection"/> pueda
    /// resolver cualquier carta por id en ejecución y en build.
    /// </summary>
    public sealed class CardDataCatalogUpdater : AssetPostprocessor
    {
        public const string CatalogPath = "Assets/_Balatruc/Resources/CardDataCatalog.asset";
        private const string CardsRootFolder = "Assets/_Balatruc/Content/Cards";
        private const string SpanishCardsFolder = CardsRootFolder + "/espanyola";
        private const string ReyEspadasPath = SpanishCardsFolder + "/Rey_Espadas.asset";
        private const string ReyOrosPath = SpanishCardsFolder + "/Rey_Oros.asset";

        [MenuItem("Balatruc/Mazo/Actualizar catálogo de cartas")]
        public static void UpdateCatalogMenu()
        {
            CardDataCatalog catalog = UpdateCatalog();
            Debug.Log($"[CardDataCatalogUpdater] Catálogo actualizado en {CatalogPath}: {catalog.Cards.Count} cartas " +
                      $"({catalog.DefaultActiveKings.Count} reyes por defecto, {catalog.DefaultDeckCards.Count} cartas de baraja española).", catalog);
        }

        public static CardDataCatalog UpdateCatalog()
        {
            string dir = Path.GetDirectoryName(CatalogPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var catalog = AssetDatabase.LoadAssetAtPath<CardDataCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<CardDataCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            string[] allGuids = AssetDatabase.FindAssets("t:CardData", new[] { CardsRootFolder });
            var allCards = new List<CardData>();
            var defaultDeck = new List<CardData>();

            for (int i = 0; i < allGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(allGuids[i]);
                if (string.IsNullOrEmpty(path)) continue;
                CardData card = AssetDatabase.LoadAssetAtPath<CardData>(path);
                if (card == null) continue;

                allCards.Add(card);

                if (path.StartsWith(SpanishCardsFolder, StringComparison.OrdinalIgnoreCase) && !CardDataCatalog.IsKing(card))
                {
                    defaultDeck.Add(card);
                }
            }

            allCards.Sort((a, b) => string.Compare(CardDataCatalog.GetCardKey(a), CardDataCatalog.GetCardKey(b), StringComparison.OrdinalIgnoreCase));
            defaultDeck.Sort((a, b) => string.Compare(a.id, b.id, StringComparison.OrdinalIgnoreCase));

            var defaultKings = new List<CardData>(2);
            var reyEspadas = AssetDatabase.LoadAssetAtPath<CardData>(ReyEspadasPath);
            var reyOros = AssetDatabase.LoadAssetAtPath<CardData>(ReyOrosPath);
            if (reyEspadas != null) defaultKings.Add(reyEspadas);
            if (reyOros != null) defaultKings.Add(reyOros);

            catalog.SetData(allCards, defaultKings, defaultDeck);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            return catalog;
        }

        private static void OnPostprocessAllAssets(
            string[] importedAssets,
            string[] deletedAssets,
            string[] movedAssets,
            string[] movedFromAssetPaths)
        {
            if (AffectsCards(importedAssets) || AffectsCards(deletedAssets) || AffectsCards(movedAssets) || AffectsCards(movedFromAssetPaths))
            {
                EditorApplication.delayCall += () =>
                {
                    if (!EditorApplication.isCompiling) UpdateCatalog();
                };
            }
        }

        private static bool AffectsCards(string[] paths)
        {
            if (paths == null) return false;
            for (int i = 0; i < paths.Length; i++)
            {
                if (paths[i].StartsWith(CardsRootFolder, StringComparison.OrdinalIgnoreCase) &&
                    paths[i].EndsWith(".asset", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
