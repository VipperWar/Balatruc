using System.Linq;
using Balatruc.Run;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Balatruc.EditorTools
{
    /// <summary>
    /// Niveles de calidad: Low, Medium y High (<see cref="DisplayOptions.QualityLevels"/>), cada uno con su URP Asset.
    /// High es UniversalRP; los otros dos son copias con menos MSAA, sombras y SSAO. La lista de renderers tiene el mismo
    /// orden en los tres, porque las cámaras guardan el número del suyo. El antialiasing de cámara lo pone
    /// GraphicsQualityApplier al jugar.
    /// </summary>
    public static partial class RenderingSetup
    {
        private const string MediumRendererPath = "Assets/Settings/UniversalRenderer_Mazmorra_Medium.asset";

        private readonly struct Level
        {
            public readonly string Name, AssetPath, DungeonRendererPath;
            public readonly int Msaa, ShadowResolution;
            public readonly bool SoftShadows;

            public Level(string name, string assetPath, string dungeonRendererPath, int msaa, int shadowResolution, bool softShadows)
            {
                Name = name;
                AssetPath = assetPath;
                DungeonRendererPath = dungeonRendererPath;
                Msaa = msaa;
                ShadowResolution = shadowResolution;
                SoftShadows = softShadows;
            }
        }

        private static readonly Level High = new Level("High", UrpAssetPath, DungeonRendererPath, 4, 4096, true);

        // De menor a mayor, en el orden de Project Settings > Quality. En Low, la mazmorra usa el renderer normal: sin SSAO.
        private static readonly Level[] Levels =
        {
            new Level("Low", "Assets/Settings/UniversalRP_Low.asset", DefaultRendererPath, 1, 1024, false),
            new Level("Medium", "Assets/Settings/UniversalRP_Medium.asset", MediumRendererPath, 2, 2048, true),
            High,
        };

        private static void ConfigureLevels()
        {
            ConfigureAsset(High);
            ConfigureSsaoRenderer(DungeonRendererPath, DefaultRendererPath, downsample: false);
            AddDungeonRenderer();
            ConfigureSsaoRenderer(MediumRendererPath, DungeonRendererPath, downsample: true);

            foreach (var level in Levels.Where(l => l.AssetPath != UrpAssetPath))
            {
                if (AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(level.AssetPath) == null)
                    AssetDatabase.CopyAsset(UrpAssetPath, level.AssetPath);
                ConfigureAsset(level);
                CopyRendererList(level);
            }
            ConfigureQualitySettings();
        }

        // La misma lista que High, con el renderer de la mazmorra cambiado por el de este nivel.
        private static void CopyRendererList(Level level)
        {
            var high = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(level.AssetPath);
            int dungeon = DungeonRendererIndex(high);
            var from = new SerializedObject(high).FindProperty("m_RendererDataList");
            var so = new SerializedObject(asset);
            var to = so.FindProperty("m_RendererDataList");
            to.arraySize = from.arraySize;
            for (int i = 0; i < from.arraySize; i++)
                to.GetArrayElementAtIndex(i).objectReferenceValue = i == dungeon
                    ? AssetDatabase.LoadAssetAtPath<UniversalRendererData>(level.DungeonRendererPath)
                    : from.GetArrayElementAtIndex(i).objectReferenceValue;
            if (so.ApplyModifiedPropertiesWithoutUndo()) AssetDatabase.SaveAssetIfDirty(asset);
        }

        // Deja tres niveles. Los tres parten del más alto que hubiera: lo que cambia entre ellos es el URP Asset.
        private static void ConfigureQualitySettings()
        {
            var settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0];
            var so = new SerializedObject(settings);
            var levels = so.FindProperty("m_QualitySettings");
            bool rebuilt = !QualitySettings.names.SequenceEqual(Levels.Select(l => l.Name));
            if (rebuilt)
            {
                int before = levels.arraySize;
                for (int i = levels.arraySize - 2; i >= 0; i--) levels.DeleteArrayElementAtIndex(i);
                while (levels.arraySize < Levels.Length) levels.InsertArrayElementAtIndex(0);

                // Nivel por defecto de cada plataforma, con la misma equivalencia que las partidas guardadas.
                var defaults = so.FindProperty("m_PerPlatformDefaultQuality");
                for (int i = 0; i < defaults.arraySize; i++)
                {
                    var level = defaults.GetArrayElementAtIndex(i).FindPropertyRelative("second");
                    level.intValue = before == DisplayOptions.OldQualityLevels ? DisplayOptions.FromOldQuality(level.intValue) : Levels.Length - 1;
                }
                so.FindProperty("m_CurrentQuality").intValue = Levels.Length - 1;
            }
            for (int i = 0; i < Levels.Length; i++)
            {
                var level = levels.GetArrayElementAtIndex(i);
                level.FindPropertyRelative("name").stringValue = Levels[i].Name;
                level.FindPropertyRelative("customRenderPipeline").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Levels[i].AssetPath);
                // URP lo copia de su asset al activar el nivel: con el mismo valor, el archivo no cambia solo.
                level.FindPropertyRelative("antiAliasing").intValue = Levels[i].Msaa;
            }
            bool changed = so.ApplyModifiedPropertiesWithoutUndo();
            if (changed) AssetDatabase.SaveAssets();
            Debug.Log($"[RenderingSetup] Niveles de calidad: {(changed ? "actualizados" : "sin cambios")}.");
        }
    }
}
