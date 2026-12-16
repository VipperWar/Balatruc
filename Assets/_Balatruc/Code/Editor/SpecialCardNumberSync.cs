using System;
using System.Collections.Generic;
using System.IO;
using Balatruc.Core.Cards;
using Balatruc.Deck;
using CraftCards;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Balatruc.EditorTools
{
    /// <summary>
    /// Configura el distintivo circular de número base en CraftCards (<see cref="CardData.stats"/>)
    /// y sincroniza automáticamente todas las cartas especiales jugables desde <see cref="SpecialCardCatalog"/>.
    /// Los reyes pasivos y las cartas de la baraja española se dejan sin distintivo.
    /// </summary>
    public sealed class SpecialCardNumberSync : AssetPostprocessor
    {
        public const string NumberStatName = "Numero";

        private const string CardsRootFolder = "Assets/_Balatruc/Content/Cards";
        private const string BadgeSpritePath = "Assets/_Balatruc/Art/UI/badge_circulo_numero.png";
        private const string BadgePrefabPath = "Assets/_Balatruc/Prefabs/Cards/SpecialCardNumberBadge.prefab";
        private const string CardTemplatePath = "Assets/Ace Horizon Studios/CraftCards/Prefabs/Cards/Card_Template.prefab";
        private const string DefaultTmpFontGuid = "8f586378b4e144a9851e7b34d9b748ee";

        private static readonly Color32 CircleFillCream = new Color32(251, 244, 228, 255);
        private static readonly Color32 CircleBorderInk = new Color32(20, 32, 38, 255);
        private static readonly Color32 NumberTextInk = new Color32(20, 32, 38, 255);

        private const float BadgeDiameter = 30f;
        private static readonly Vector2 TopLeftBadgeOffset = new Vector2(-82f, 121f);

        private static bool _isSyncing;

        [MenuItem("Balatruc/Cartas/Sincronizar números de cartas especiales (CraftCards)")]
        public static void SyncAllFromMenu()
        {
            string summary = SetupAndSyncAll(forceUpdateStats: true);
            Debug.Log($"[SpecialCardNumberSync] {summary}");
        }

        [MenuItem("Balatruc/Cartas/Poner cartas especiales en el mazo del jugador (Prueba)")]
        public static void PutSpecialCardsInPlayerDeckMenu()
        {
            CardDataCatalog catalog = CardDataCatalogUpdater.UpdateCatalog();
            var playableSpecials = new List<CardData>();
            var specialKings = new List<CardData>();

            for (int i = 0; i < catalog.Cards.Count; i++)
            {
                CardData card = catalog.Cards[i];
                if (card == null) continue;
                if (!TryResolveSpecialModel(card, out _)) continue;

                if (CardDataCatalog.IsKing(card))
                    specialKings.Add(card);
                else
                    playableSpecials.Add(card);
            }

            // Completar hasta 22 cartas con una española para poder comparar lado a lado.
            CardData fiveOfSpades = catalog.Find("5_Espadas");
            if (fiveOfSpades != null)
            {
                playableSpecials.Add(fiveOfSpades);
            }

            List<CardData> activeKings = specialKings.Count >= 2
                ? new List<CardData> { specialKings[0], specialKings[1] }
                : new List<CardData>(catalog.DefaultActiveKings);

            PlayerCardCollection.SetActiveDeck(playableSpecials, activeKings);
            Debug.Log($"[SpecialCardNumberSync] Mazo activo del jugador actualizado con {playableSpecials.Count} cartas " +
                      $"({playableSpecials.Count - (fiveOfSpades != null ? 1 : 0)} especiales jugables) y {activeKings.Count} reyes especiales en {PlayerCardCollection.FilePath}.");
        }

        /// <summary>
        /// Crea o actualiza el sprite circular, el prefab del distintivo, el contenedor de stats de
        /// <c>Card_Template.prefab</c> y sincroniza el campo <see cref="CardData.stats"/> de las cartas especiales.
        /// </summary>
        public static string SetupAndSyncAll(bool forceUpdateStats = true)
        {
            if (_isSyncing) return "Sincronización ya en curso.";

            _isSyncing = true;
            try
            {
                Sprite badgeSprite = EnsureBadgeSprite();
                GameObject badgePrefab = EnsureBadgePrefab(badgeSprite);
                ConfigureCardTemplate(badgePrefab);

                int updated = SyncCardDataAssets(badgeSprite, forceUpdateStats, out int playableSpecialCount, out int kingCount);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                return $"Sincronización completada: {playableSpecialCount} cartas especiales jugables con número, " +
                       $"{kingCount} reyes pasivos sin distintivo ({updated} assets modificados).";
            }
            finally
            {
                _isSyncing = false;
            }
        }

        private static Sprite EnsureBadgeSprite()
        {
            string dir = Path.GetDirectoryName(BadgeSpritePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            const int size = 128;
            const float center = (size - 1) * 0.5f;
            const float outerRadius = 56f;
            const float borderWidth = 7.5f;
            const float innerRadius = outerRadius - borderWidth;
            const float shadowOuterRadius = outerRadius + 4f;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    // Suavizado antialiasing en borde interior (crema -> tinta) y exterior (tinta -> sombra/transparente).
                    float borderBlend = Mathf.Clamp01((dist - (innerRadius - 0.75f)) / 1.5f);
                    float circleAlpha = Mathf.Clamp01(((outerRadius + 0.75f) - dist) / 1.5f);

                    // Sombra exterior muy sutil para que el círculo destaque tanto sobre fondos claros como oscuros.
                    float shadowAlpha = 0f;
                    if (dist > outerRadius - 0.5f && dist < shadowOuterRadius)
                    {
                        float t = Mathf.Clamp01((shadowOuterRadius - dist) / (shadowOuterRadius - outerRadius));
                        shadowAlpha = t * t * 0.35f;
                    }

                    Color fill = CircleFillCream;
                    Color border = CircleBorderInk;
                    Color bodyColor = Color.Lerp(fill, border, borderBlend);

                    float finalAlpha = Mathf.Max(circleAlpha, shadowAlpha * (1f - circleAlpha) + circleAlpha);
                    Color finalColor;
                    if (circleAlpha > 0.001f)
                    {
                        float premulShadow = shadowAlpha * (1f - circleAlpha);
                        float totalA = circleAlpha + premulShadow;
                        finalColor = new Color(
                            (bodyColor.r * circleAlpha + 0f * premulShadow) / totalA,
                            (bodyColor.g * circleAlpha + 0f * premulShadow) / totalA,
                            (bodyColor.b * circleAlpha + 0f * premulShadow) / totalA,
                            totalA);
                    }
                    else
                    {
                        finalColor = new Color(0f, 0f, 0f, shadowAlpha);
                    }

                    pixels[y * size + x] = finalColor;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);

            byte[] pngBytes = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);

            File.WriteAllBytes(BadgeSpritePath, pngBytes);
            AssetDatabase.ImportAsset(BadgeSpritePath, ImportAssetOptions.ForceUpdate);

            if (AssetImporter.GetAtPath(BadgeSpritePath) is TextureImporter importer)
            {
                bool changed = false;
                if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; changed = true; }
                if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; changed = true; }
                if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; changed = true; }
                if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }
                if (importer.filterMode != FilterMode.Bilinear) { importer.filterMode = FilterMode.Bilinear; changed = true; }
                if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
                if (Math.Abs(importer.spritePixelsPerUnit - 100f) > 0.01f) { importer.spritePixelsPerUnit = 100f; changed = true; }

                if (changed) importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(BadgeSpritePath);
        }

        private static GameObject EnsureBadgePrefab(Sprite badgeSprite)
        {
            string dir = Path.GetDirectoryName(BadgePrefabPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var root = new GameObject("SpecialCardNumberBadge", typeof(RectTransform), typeof(LayoutElement));
            root.layer = 5; // UI

            var rootRect = (RectTransform)root.transform;
            rootRect.anchorMin = new Vector2(0.5f, 0.5f);
            rootRect.anchorMax = new Vector2(0.5f, 0.5f);
            rootRect.pivot = new Vector2(0.5f, 0.5f);
            rootRect.anchoredPosition = Vector2.zero;
            rootRect.sizeDelta = new Vector2(BadgeDiameter, BadgeDiameter);

            var layout = root.GetComponent<LayoutElement>();
            layout.minWidth = BadgeDiameter;
            layout.minHeight = BadgeDiameter;
            layout.preferredWidth = BadgeDiameter;
            layout.preferredHeight = BadgeDiameter;

            // Fondo circular ("Icon" para que CraftCards CardRenderer.ApplyStats lo detecte directamente).
            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            iconGo.layer = 5;
            iconGo.transform.SetParent(root.transform, false);

            var iconRect = (RectTransform)iconGo.transform;
            iconRect.anchorMin = Vector2.zero;
            iconRect.anchorMax = Vector2.one;
            iconRect.offsetMin = Vector2.zero;
            iconRect.offsetMax = Vector2.zero;
            iconRect.pivot = new Vector2(0.5f, 0.5f);

            var iconImg = iconGo.GetComponent<Image>();
            iconImg.sprite = badgeSprite;
            iconImg.color = Color.white;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
            iconImg.maskable = true;

            // Número centrado ("Value" para que CraftCards CardRenderer.ApplyStats lo rellene automáticamente).
            var valueGo = new GameObject("Value", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            valueGo.layer = 5;
            valueGo.transform.SetParent(root.transform, false);

            var valueRect = (RectTransform)valueGo.transform;
            valueRect.anchorMin = Vector2.zero;
            valueRect.anchorMax = Vector2.one;
            valueRect.offsetMin = Vector2.zero;
            valueRect.offsetMax = Vector2.zero;
            valueRect.pivot = new Vector2(0.5f, 0.5f);

            var tmp = valueGo.GetComponent<TextMeshProUGUI>();
            tmp.text = "0";
            tmp.fontSize = 18f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = NumberTextInk;
            tmp.raycastTarget = false;
            tmp.maskable = true;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;

            TMP_FontAsset font = ResolveDefaultFont();
            if (font != null) tmp.font = font;

            var tmpSo = new SerializedObject(tmp);
            SerializedProperty fontColor32 = tmpSo.FindProperty("m_fontColor32");
            if (fontColor32 != null) fontColor32.colorValue = NumberTextInk;
            tmpSo.ApplyModifiedPropertiesWithoutUndo();

            try
            {
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, BadgePrefabPath);
                return saved;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void ConfigureCardTemplate(GameObject badgePrefab)
        {
            if (badgePrefab == null) return;

            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(CardTemplatePath);
            if (prefabRoot == null)
            {
                Debug.LogWarning($"[SpecialCardNumberSync] No se encontró el prefab {CardTemplatePath}.");
                return;
            }

            try
            {
                Transform visuals = prefabRoot.transform.Find("Visuals");
                Transform statsTransform = visuals != null
                    ? (visuals.Find("StatsContainer ") ?? visuals.Find("StatsContainer"))
                    : null;

                if (statsTransform != null)
                {
                    statsTransform.SetAsLastSibling();
                    statsTransform.localScale = Vector3.one;

                    if (statsTransform is RectTransform statsRect)
                    {
                        statsRect.anchorMin = new Vector2(0.5f, 0.5f);
                        statsRect.anchorMax = new Vector2(0.5f, 0.5f);
                        statsRect.pivot = new Vector2(0f, 1f);
                        statsRect.anchoredPosition = TopLeftBadgeOffset;
                        statsRect.sizeDelta = new Vector2(BadgeDiameter, BadgeDiameter);
                    }

                    if (statsTransform.TryGetComponent<HorizontalLayoutGroup>(out var hlg))
                    {
                        hlg.padding = new RectOffset(0, 0, 0, 0);
                        hlg.childAlignment = TextAnchor.UpperLeft;
                        hlg.spacing = 4f;
                        hlg.childControlWidth = false;
                        hlg.childControlHeight = false;
                        hlg.childScaleWidth = false;
                        hlg.childScaleHeight = false;
                        hlg.childForceExpandWidth = false;
                        hlg.childForceExpandHeight = false;
                    }

                    if (statsTransform.TryGetComponent<ContentSizeFitter>(out var fitter))
                    {
                        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
                        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                    }

                    // Desactivado por defecto: CardRenderer.ApplyStats() lo activa solo cuando Data.stats tiene elementos.
                    statsTransform.gameObject.SetActive(false);
                }

                if (prefabRoot.TryGetComponent<CardRenderer>(out var cardRenderer))
                {
                    var so = new SerializedObject(cardRenderer);
                    SerializedProperty statPrefabProp = so.FindProperty("_statPrefab");
                    if (statPrefabProp != null) statPrefabProp.objectReferenceValue = badgePrefab;
                    if (statsTransform != null)
                    {
                        SerializedProperty statsContainerProp = so.FindProperty("_statsContainer");
                        if (statsContainerProp != null) statsContainerProp.objectReferenceValue = statsTransform;
                    }
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                PrefabUtility.SaveAsPrefabAsset(prefabRoot, CardTemplatePath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }

        private static int SyncCardDataAssets(Sprite badgeSprite, bool forceUpdateStats, out int playableSpecialCount, out int kingCount)
        {
            playableSpecialCount = 0;
            kingCount = 0;
            int modified = 0;

            string[] guids = AssetDatabase.FindAssets("t:CardData", new[] { CardsRootFolder });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (string.IsNullOrEmpty(path)) continue;

                CardData card = AssetDatabase.LoadAssetAtPath<CardData>(path);
                if (card == null) continue;

                if (!TryResolveSpecialModel(card, out CardModel model))
                {
                    continue;
                }

                bool isDirty = false;
                string canonicalDescription = model.Modifier?.Description;
                if (!string.IsNullOrWhiteSpace(canonicalDescription) &&
                    !string.Equals(card.description, canonicalDescription, StringComparison.Ordinal))
                {
                    card.description = canonicalDescription;
                    isDirty = true;
                }

                bool isKing = CardDataCatalog.IsKing(card);
                if (isKing)
                {
                    kingCount++;
                    if (RemoveNumberStat(card))
                    {
                        isDirty = true;
                    }
                }
                else
                {
                    playableSpecialCount++;
                    if (UpsertNumberStat(card, model.Number, badgeSprite, forceUpdateStats))
                    {
                        isDirty = true;
                    }
                }

                if (isDirty)
                {
                    EditorUtility.SetDirty(card);
                    modified++;
                }
            }

            return modified;
        }

        private static bool TryResolveSpecialModel(CardData card, out CardModel model)
        {
            model = null;
            if (card == null) return false;

            if (!string.IsNullOrWhiteSpace(card.id) && SpecialCardCatalog.TryGet(card.id, out model))
                return true;

            if (!string.IsNullOrWhiteSpace(card.name) && SpecialCardCatalog.TryGet(card.name, out model))
                return true;

            return false;
        }

        private static bool UpsertNumberStat(CardData card, int numberValue, Sprite badgeSprite, bool forceUpdate)
        {
            if (card.stats == null) card.stats = new List<CardStat>();

            int existingIndex = -1;
            for (int i = 0; i < card.stats.Count; i++)
            {
                if (string.Equals(card.stats[i].statName, NumberStatName, StringComparison.OrdinalIgnoreCase))
                {
                    existingIndex = i;
                    break;
                }
            }

            var target = new CardStat
            {
                statName = NumberStatName,
                value = numberValue,
                icon = badgeSprite
            };

            if (existingIndex < 0)
            {
                card.stats.Insert(0, target);
                return true;
            }

            if (!forceUpdate) return false;

            CardStat current = card.stats[existingIndex];
            if (current.statName == target.statName && current.value == target.value && current.icon == target.icon)
            {
                return false;
            }

            card.stats[existingIndex] = target;
            return true;
        }

        private static bool RemoveNumberStat(CardData card)
        {
            if (card.stats == null || card.stats.Count == 0) return false;

            int removed = card.stats.RemoveAll(s =>
                string.Equals(s.statName, NumberStatName, StringComparison.OrdinalIgnoreCase));
            return removed > 0;
        }

        private static TMP_FontAsset ResolveDefaultFont()
        {
            if (TMP_Settings.defaultFontAsset != null) return TMP_Settings.defaultFontAsset;
            string fontPath = AssetDatabase.GUIDToAssetPath(DefaultTmpFontGuid);
            return !string.IsNullOrEmpty(fontPath) ? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath) : null;
        }

        private static void OnPostprocessAllAssets(
            string[] importedAssets,
            string[] deletedAssets,
            string[] movedAssets,
            string[] movedFromAssetPaths)
        {
            if (_isSyncing || importedAssets == null || importedAssets.Length == 0) return;

            bool touchesSpecialCardAsset = false;
            for (int i = 0; i < importedAssets.Length; i++)
            {
                string path = importedAssets[i];
                if (path.StartsWith(CardsRootFolder, StringComparison.OrdinalIgnoreCase) &&
                    path.EndsWith(".asset", StringComparison.OrdinalIgnoreCase) &&
                    !path.StartsWith(CardsRootFolder + "/espanyola/", StringComparison.OrdinalIgnoreCase))
                {
                    touchesSpecialCardAsset = true;
                    break;
                }
            }

            if (!touchesSpecialCardAsset) return;

            EditorApplication.delayCall += () =>
            {
                if (_isSyncing || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode)
                    return;

                Sprite badgeSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BadgeSpritePath);
                if (badgeSprite == null) return;

                _isSyncing = true;
                try
                {
                    int modified = SyncCardDataAssets(badgeSprite, forceUpdateStats: false, out _, out _);
                    if (modified > 0)
                    {
                        AssetDatabase.SaveAssets();
                    }
                }
                finally
                {
                    _isSyncing = false;
                }
            };
        }
    }
}
