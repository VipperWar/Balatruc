using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Balatruc.EditorTools
{
    /// <summary>
    /// Antialiasing y oclusión ambiental (SSAO). El MSAA va en el URP Asset. El SSAO va en un renderer propio que solo
    /// usa la cámara de mapa: en el del resto de cámaras cambiaría el menú y lo pagarían la partida y el mazo.
    /// </summary>
    public static partial class RenderingSetup
    {
        private const string DefaultRendererPath = "Assets/Settings/UniversalRenderer.asset";
        private const string DungeonRendererPath = "Assets/Settings/UniversalRenderer_Mazmorra.asset";
        private const string SsaoName = "SSAO";

        // Índices de los enums internos de ScreenSpaceAmbientOcclusionSettings.
        private const int AoInterleavedGradient = 1, AoDepthNormals = 1, AoSamplesMedium = 1, AoBlurHigh = 0;

        // Crea un renderer con SSAO como copia de otro. Con downsample, el SSAO se calcula a media resolución.
        private static void ConfigureSsaoRenderer(string path, string copyFrom, bool downsample)
        {
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
            if (renderer == null)
            {
                AssetDatabase.CopyAsset(copyFrom, path);
                renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
            }

            var so = new SerializedObject(renderer);
            so.FindProperty("m_RenderingMode").intValue = (int)RenderingMode.Forward;
            bool changed = so.ApplyModifiedPropertiesWithoutUndo();

            if (!renderer.TryGetRendererFeature<ScreenSpaceAmbientOcclusion>(out var ssao))
            {
                ssao = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
                ssao.name = SsaoName;
                AssetDatabase.AddObjectToAsset(ssao, renderer);
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(ssao, out _, out long localId);

                so.Update();
                var features = so.FindProperty("m_RendererFeatures");
                var map = so.FindProperty("m_RendererFeatureMap");
                features.arraySize++;
                features.GetArrayElementAtIndex(features.arraySize - 1).objectReferenceValue = ssao;
                map.arraySize = features.arraySize;
                map.GetArrayElementAtIndex(map.arraySize - 1).longValue = localId;
                so.ApplyModifiedPropertiesWithoutUndo();
                changed = true;
            }

            var ao = new SerializedObject(ssao);
            // Patrón de ruido fijo: el azul cambia en cada fotograma y, sin TAA, la sombra parpadea.
            ao.FindProperty("m_Settings.AOMethod").intValue = AoInterleavedGradient;
            ao.FindProperty("m_Settings.Source").intValue = AoDepthNormals;
            ao.FindProperty("m_Settings.Intensity").floatValue = 0.8f;
            ao.FindProperty("m_Settings.Radius").floatValue = 0.25f;
            ao.FindProperty("m_Settings.DirectLightingStrength").floatValue = 0.25f;
            ao.FindProperty("m_Settings.Samples").intValue = AoSamplesMedium;
            ao.FindProperty("m_Settings.BlurQuality").intValue = AoBlurHigh;
            ao.FindProperty("m_Settings.Downsample").boolValue = downsample;
            ao.FindProperty("m_Settings.AfterOpaque").boolValue = false;
            changed |= ao.ApplyModifiedPropertiesWithoutUndo();

            if (changed)
            {
                EditorUtility.SetDirty(renderer);
                EditorUtility.SetDirty(ssao);
                AssetDatabase.SaveAssetIfDirty(renderer);
            }
            Debug.Log($"[RenderingSetup] {path}: {(changed ? "actualizado" : "sin cambios")}.");
        }

        // Añade el renderer de la mazmorra al final de la lista de High, si no está.
        private static void AddDungeonRenderer()
        {
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
            if (DungeonRendererIndex(asset) >= 0) return;
            var pipeline = new SerializedObject(asset);
            var list = pipeline.FindProperty("m_RendererDataList");
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<UniversalRendererData>(DungeonRendererPath);
            pipeline.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssetIfDirty(asset);
        }

        // Posición del renderer de la mazmorra en la lista del URP Asset, o -1 si no está.
        private static int DungeonRendererIndex(UniversalRenderPipelineAsset asset)
        {
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(DungeonRendererPath);
            if (renderer == null) return -1;
            var list = new SerializedObject(asset).FindProperty("m_RendererDataList");
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == renderer) return i;
            return -1;
        }

        private static void ConfigureCameraQuality(Camera camera)
        {
            int index = DungeonRendererIndex(AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath));
            if (index < 0)
            {
                Debug.LogError($"[RenderingSetup] Falta {DungeonRendererPath}. Ejecuta Balatruc > Rendering > Configurar escenas de mapa.");
                return;
            }
            Write(GetOrAdd<UniversalAdditionalCameraData>(camera.gameObject), so =>
            {
                so.FindProperty("m_RendererIndex").intValue = index;
                so.FindProperty("m_Antialiasing").intValue = (int)AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                so.FindProperty("m_AntialiasingQuality").intValue = (int)AntialiasingQuality.High;
                so.FindProperty("m_RenderPostProcessing").boolValue = true; // sin esto, URP no aplica el SMAA
            });
        }
    }
}
