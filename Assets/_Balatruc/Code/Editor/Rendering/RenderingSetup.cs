using System.Linq;
using Balatruc.Map;
using Balatruc.Presentation.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Balatruc.EditorTools
{
    /// <summary>
    /// Acabado visual: luz, sombras y color de fondo. Configura el URP Asset y las escenas de mapa. Se puede repetir: si
    /// todo está como debe, no guarda nada. Los colores salen del Design System (sectores «El colegio» y «El sueño del Truc»).
    /// El antialiasing y el SSAO están en RenderingSetup.Quality.cs; los niveles de calidad, en RenderingSetup.Levels.cs; el postprocesado, en RenderingSetup.PostProcess.cs; los paisajes de las ventanas, en RenderingSetup.Windows.cs.
    /// </summary>
    public static partial class RenderingSetup
    {
        private const string UrpAssetPath = "Assets/Settings/UniversalRP.asset";
        private const string ScenesFolder = "Assets/_Balatruc/Scenes/";
        private const string RimLightName = "Corridor Rim Light";

        // Distancia del asset: la usan las cámaras sin ShadowDistanceController.
        private const float AssetShadowDistance = 45f;

        // Por debajo de la luz principal más floja (0,5 en Sandbox_Map), para que URP no la tome por la principal.
        private const float RimIntensity = 0.35f;

        /// <summary>Luz, ambiente y color del vacío (lo que se ve fuera de las salas) de un sector.</summary>
        public readonly struct Look
        {
            public readonly Vector3 LightAngles;
            public readonly Color Sky, Equator, Ground, Rim, Void;
            public readonly float RoomShadowDistance;
            public readonly PostProcessSector Sector;

            public Look(Vector3 lightAngles, Color sky, Color equator, Color ground, Color rim, Color voidColor, float roomShadowDistance,
                        PostProcessSector sector)
            {
                LightAngles = lightAngles;
                Sky = sky;
                Equator = equator;
                Ground = ground;
                Rim = rim;
                Void = voidColor;
                RoomShadowDistance = roomShadowDistance;
                Sector = sector;
            }
        }

        private static readonly Color Cielo = Hex(0x6DADC7), Arena = Hex(0xE7C284), Ladrillo = Hex(0xB0483D), Marfil = Hex(0xFFF8EC);
        private static readonly Color Noche = Hex(0x2E3560), AzulNoche = Hex(0x516796), Lavanda = Hex(0xCFB7DB);

        // La luz viene del sureste: ilumina la pared del fondo y las caras, que es lo que ve la cámara. El ambiente tira a
        // frío porque la luz ya es cálida: con más arena, los azules y verdes del colegio se ven amarillentos.
        public static readonly Look School = new Look(
            new Vector3(55f, -30f, 0f),
            Scale(Color.Lerp(Cielo, Marfil, 0.35f), 0.75f),
            Scale(Color.Lerp(Cielo, Marfil, 0.4f), 0.66f),
            Scale(Color.Lerp(Ladrillo, Arena, 0.5f), 0.4f),
            Color.Lerp(Cielo, Marfil, 0.5f),
            Color.black,
            42f,
            PostProcessSector.School);

        public static readonly Look Dream = new Look(
            new Vector3(55f, -35f, 0f),
            Color.Lerp(AzulNoche, Lavanda, 0.6f),
            Color.Lerp(AzulNoche, Lavanda, 0.35f),
            Noche,
            Lavanda,
            Noche,
            45f,
            PostProcessSector.Dream);

        [MenuItem("Balatruc/Rendering/Configurar escenas de mapa")]
        public static void ConfigureMapScenes()
        {
            if (!CanRun()) return;
            ConfigureLevels();
            ConfigureProfiles();
            ForEachMapScene(ConfigureOpenScene);
        }

        private static bool CanRun()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[RenderingSetup] Sal de Play para configurar el acabado visual.");
                return false;
            }
            return EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
        }

        // Abre cada escena de mapa, la configura, la guarda si ha cambiado y vuelve a la que estaba abierta.
        private static void ForEachMapScene(System.Action<Look> configure)
        {
            var open = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                ConfigureScene("Map.unity", School, configure);
                ConfigureScene("_Sandbox/Sandbox_Map.unity", School, configure);
                ConfigureScene("Tutorial_PruebaModelos.unity", Dream, configure);
            }
            finally
            {
                if (open.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(open);
            }
        }

        private static void ConfigureAsset(Level level)
        {
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(level.AssetPath);
            var so = new SerializedObject(asset);
            so.FindProperty("m_MSAA").intValue = level.Msaa;
            so.FindProperty("m_MainLightShadowmapResolution").intValue = level.ShadowResolution;
            so.FindProperty("m_ShadowCascadeCount").intValue = 1;
            so.FindProperty("m_ShadowDistance").floatValue = AssetShadowDistance;
            so.FindProperty("m_ShadowDepthBias").floatValue = 1f;
            so.FindProperty("m_ShadowNormalBias").floatValue = 1f;
            so.FindProperty("m_SoftShadowsSupported").boolValue = level.SoftShadows;
            so.FindProperty("m_SoftShadowQuality").intValue = (int)SoftShadowQuality.Medium;
            so.FindProperty("m_AdditionalLightShadowsSupported").boolValue = false;
            bool changed = so.ApplyModifiedPropertiesWithoutUndo();
            if (changed) AssetDatabase.SaveAssetIfDirty(asset);
            Debug.Log($"[RenderingSetup] {level.AssetPath}: {(changed ? "actualizado" : "sin cambios")}.");
        }

        private static void ConfigureScene(string file, Look look, System.Action<Look> configure)
        {
            var scene = EditorSceneManager.OpenScene(ScenesFolder + file, OpenSceneMode.Single);
            configure(look);
            bool changed = scene.isDirty;
            if (changed) EditorSceneManager.SaveScene(scene);
            Debug.Log($"[RenderingSetup] {scene.name}: {(changed ? "actualizada" : "sin cambios")}.");
        }

        /// <summary>
        /// Luz, ambiente, contraluz, distancia de sombras, color de fondo, calidad de la cámara y postprocesado de la escena
        /// abierta.
        /// No toca el color ni la intensidad de la luz principal. No guarda. También lo usa TutorialDreamBuilder.
        /// </summary>
        public static void ConfigureOpenScene(Look look)
        {
            var camera = Object.FindObjectsByType<CorridorCamera>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
            var sun = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .FirstOrDefault(l => l.type == LightType.Directional && !l.GetComponent<CorridorRimLight>());
            if (camera == null || sun == null)
            {
                Debug.LogError("[RenderingSetup] Falta la cámara de mapa o la luz direccional en la escena abierta.");
                return;
            }

            var rotation = Quaternion.Euler(look.LightAngles);
            if (Quaternion.Angle(sun.transform.rotation, rotation) > 0.01f)
            {
                sun.transform.rotation = rotation;
                EditorUtility.SetDirty(sun.transform);
                EditorSceneManager.MarkSceneDirty(sun.gameObject.scene);
            }
            Write(sun, so => so.FindProperty("m_Shadows.m_Type").intValue = (int)LightShadows.Soft);

            if (RenderSettings.ambientMode != AmbientMode.Trilight || RenderSettings.sun != sun ||
                !Same(RenderSettings.ambientSkyColor, look.Sky) || !Same(RenderSettings.ambientEquatorColor, look.Equator) ||
                !Same(RenderSettings.ambientGroundColor, look.Ground))
            {
                RenderSettings.sun = sun; // la principal siempre es esta, también con el contraluz encendido
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = look.Sky;
                RenderSettings.ambientEquatorColor = look.Equator;
                RenderSettings.ambientGroundColor = look.Ground;
                EditorSceneManager.MarkSceneDirty(sun.gameObject.scene);
            }

            // Fuera de las salas no hay nada: un color liso en vez del cielo gris por defecto de Unity.
            Write(camera.GetComponent<Camera>(), so =>
            {
                so.FindProperty("m_ClearFlags").intValue = (int)CameraClearFlags.SolidColor;
                so.FindProperty("m_BackGroundColor").colorValue = look.Void;
            });
            ConfigureCameraQuality(camera.GetComponent<Camera>());
            ConfigurePostProcess(camera, look.Sector);

            var distance = GetOrAdd<ShadowDistanceController>(camera.gameObject);
            Write(distance, so => so.FindProperty("roomDistance").floatValue = look.RoomShadowDistance);

            var rim = Object.FindObjectsByType<CorridorRimLight>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
            if (rim == null)
            {
                var go = new GameObject(RimLightName, typeof(Light));
                SceneManager.MoveGameObjectToScene(go, sun.gameObject.scene);
                // Desde detrás y arriba, hacia la cámara.
                go.transform.SetPositionAndRotation(new Vector3(0f, 5f, 5f), Quaternion.Euler(30f, 160f, 0f));
                rim = go.AddComponent<CorridorRimLight>();
                EditorSceneManager.MarkSceneDirty(go.scene);
            }
            Write(rim, so => so.FindProperty("corridorCamera").objectReferenceValue = camera);
            Write(rim.GetComponent<Light>(), so =>
            {
                so.FindProperty("m_Type").intValue = (int)LightType.Directional;
                so.FindProperty("m_Shadows.m_Type").intValue = (int)LightShadows.None;
                so.FindProperty("m_Intensity").floatValue = RimIntensity;
                so.FindProperty("m_Color").colorValue = look.Rim;
                so.FindProperty("m_Enabled").boolValue = false; // la enciende CorridorRimLight
            });
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component
        {
            if (go.TryGetComponent<T>(out var found)) return found;
            EditorSceneManager.MarkSceneDirty(go.scene);
            return go.AddComponent<T>();
        }

        private static void Write(Component target, System.Action<SerializedObject> change)
        {
            var so = new SerializedObject(target);
            change(so);
            if (so.ApplyModifiedPropertiesWithoutUndo()) EditorSceneManager.MarkSceneDirty(target.gameObject.scene);
        }

        private static bool Same(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.003f;

        private static Color Scale(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, 1f);

        private static Color Hex(int rgb) =>
            new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}
