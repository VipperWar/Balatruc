using System.IO;
using Balatruc.Presentation.Cards;
using UnityEditor;
using UnityEngine;

namespace Balatruc.EditorTools
{
    /// <summary>
    /// Crea y enlaza <c>Assets/_Balatruc/Resources/CardTooltipAssets.asset</c> con los logos de palos
    /// y añade <see cref="CardTooltipTrigger"/> al prefab global <c>Card_Template.prefab</c>.
    /// </summary>
    public static class CardTooltipSetup
    {
        private const string AssetsPath = "Assets/_Balatruc/Resources/CardTooltipAssets.asset";
        private const string CardTemplatePath = "Assets/Ace Horizon Studios/CraftCards/Prefabs/Cards/Card_Template.prefab";
        private const string SuitLogosFolder = "Assets/_Balatruc/Art/Cards/Fondos/Palos";
        private const string LogoOrosPath = SuitLogosFolder + "/logo_oros.png";
        private const string LogoCopasPath = SuitLogosFolder + "/logo_copas.png";
        private const string LogoEspadasPath = SuitLogosFolder + "/logo_espadas.png";
        private const string LogoBastosPath = SuitLogosFolder + "/logo_bastos.png";
        private const string LogoDeportesPath = SuitLogosFolder + "/logo_deportes.png";
        private const string LogoJuegosMesaPath = SuitLogosFolder + "/logo_juegos_mesa.png";
        private const string LogoAnimePath = SuitLogosFolder + "/logo_anime.png";
        private const string LogoCriaturasPath = SuitLogosFolder + "/logo_criaturas.png";
        private const string SpecialCardsArtFolder = "Assets/_Balatruc/Art/Cards/Special";
        private const string ExodiaLeftLegPath = SpecialCardsArtFolder + "/exodia-pierna-izquierda.png";
        private const string ExodiaRightLegPath = SpecialCardsArtFolder + "/exodia-pierna-derecha.png";
        private const string ExodiaLeftArmPath = SpecialCardsArtFolder + "/exodia-brazo-izquierdo.png";
        private const string ExodiaRightArmPath = SpecialCardsArtFolder + "/exodia-brazo-derecho.png";
        private const string ExodiaHeadPath = SpecialCardsArtFolder + "/exodia-cabeza.png";

        [MenuItem("Balatruc/Cartas/Configurar ventana de ayuda (Tooltip)")]
        public static void SetupMenu()
        {
            string report = SetupAll();
            Debug.Log($"[CardTooltipSetup] {report}");
        }

        public static string SetupAll()
        {
            Sprite oros = LoadOrConfigureSprite(LogoOrosPath);
            Sprite copas = LoadOrConfigureSprite(LogoCopasPath);
            Sprite espadas = LoadOrConfigureSprite(LogoEspadasPath);
            Sprite bastos = LoadOrConfigureSprite(LogoBastosPath);
            Sprite deportes = LoadOrConfigureSprite(LogoDeportesPath);
            Sprite juegosMesa = LoadOrConfigureSprite(LogoJuegosMesaPath);
            Sprite anime = LoadOrConfigureSprite(LogoAnimePath);
            Sprite criaturas = LoadOrConfigureSprite(LogoCriaturasPath);

            string dir = Path.GetDirectoryName(AssetsPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var assets = AssetDatabase.LoadAssetAtPath<CardTooltipAssets>(AssetsPath);
            if (assets == null)
            {
                assets = ScriptableObject.CreateInstance<CardTooltipAssets>();
                AssetDatabase.CreateAsset(assets, AssetsPath);
            }

            // Palos españoles + logos dedicados de palos especiales (Deportes, JuegosMesa, Anime, Criaturas).
            assets.SetLogos(
                oros,
                copas,
                espadas,
                bastos,
                deportes: deportes,
                juegosMesa: juegosMesa,
                anime: anime,
                criaturas: criaturas);

            Sprite exodiaLeftLeg = LoadOrConfigureSprite(ExodiaLeftLegPath);
            Sprite exodiaRightLeg = LoadOrConfigureSprite(ExodiaRightLegPath);
            Sprite exodiaLeftArm = LoadOrConfigureSprite(ExodiaLeftArmPath);
            Sprite exodiaRightArm = LoadOrConfigureSprite(ExodiaRightArmPath);
            Sprite exodiaHead = LoadOrConfigureSprite(ExodiaHeadPath);
            assets.SetExodiaStageSprites(exodiaLeftLeg, exodiaRightLeg, exodiaLeftArm, exodiaRightArm, exodiaHead);

            EditorUtility.SetDirty(assets);

            bool prefabUpdated = AttachTriggerToCardTemplate();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            return $"CardTooltipAssets listo en {AssetsPath} (Oros={oros != null}, Copas={copas != null}, " +
                   $"Espadas={espadas != null}, Bastos={bastos != null}, Deportes={deportes != null}, " +
                   $"JuegosMesa={juegosMesa != null}, Anime={anime != null}, Criaturas={criaturas != null}); " +
                   $"Card_Template actualizado={prefabUpdated}.";
        }

        private static bool AttachTriggerToCardTemplate()
        {
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(CardTemplatePath);
            if (prefabRoot == null)
            {
                Debug.LogWarning($"[CardTooltipSetup] No se encontró {CardTemplatePath}.");
                return false;
            }

            try
            {
                bool added = false;
                if (prefabRoot.GetComponent<CardTooltipTrigger>() == null)
                {
                    prefabRoot.AddComponent<CardTooltipTrigger>();
                    added = true;
                }

                if (added)
                {
                    PrefabUtility.SaveAsPrefabAsset(prefabRoot, CardTemplatePath);
                }

                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }

        private static Sprite LoadOrConfigureSprite(string path)
        {
            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                bool changed = false;
                if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; changed = true; }
                if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; changed = true; }
                if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; changed = true; }
                if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }
                if (changed) importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
