using System.IO;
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
    /// Postprocesado de la mazmorra: los perfiles PP_* y, en cada escena de mapa, sus Volumes globales y el
    /// PostProcessDirector. Los valores de aquí son los de partida: un efecto que ya está en su perfil no se toca, para no
    /// perder lo ajustado en el inspector. Para volver al valor de partida se quita el efecto del perfil y se repite.
    /// </summary>
    public static partial class RenderingSetup
    {
        private const string ProfilesFolder = "Assets/_Balatruc/Settings/Rendering";
        private const string VolumesName = "Post Process";
        private const string BaseProfile = "PP_Base", SchoolProfile = "PP_Sector_School",
                             DreamProfile = "PP_Sector_Dream", DuelProfile = "PP_State_Duel";

        private static readonly Color Pizarra = Hex(0x032027), Madera = Hex(0x67493D);

        private static void ConfigureProfiles()
        {
            Directory.CreateDirectory(ProfilesFolder);
            AssetDatabase.Refresh();

            EditProfile(BaseProfile, p =>
            {
                Ensure<Tonemapping>(p, t => t.mode.Override(TonemappingMode.Neutral));
                AddGrading(p, bloomThreshold: 1.1f, bloomIntensity: 0.25f, vignette: 0f, Color.black,
                           temperature: 0f, saturation: 0f, contrast: 5f, exposure: 0.25f);
            });
            EditProfile(DreamProfile, p =>
            {
                AddGrading(p, 0.9f, 0.6f, 0.3f, Noche, -6f, -5f, 5f);
                AddSplitToning(p, Tint(AzulNoche), Tint(Lavanda));
            });
            EditProfile(SchoolProfile, p =>
            {
                AddGrading(p, 1.1f, 0.2f, 0.12f, Pizarra, 4f, 5f, 8f);
                AddSplitToning(p, Tint(Madera), Tint(Arena));
            });
            EditProfile(DuelProfile, p =>
            {
                AddGrading(p, 1.2f, 0.15f, 0.25f, Pizarra, 0f, 0f, 5f);
                AddSplitToning(p, Color.gray, Color.gray); // gris = sin tinte: quita el del sector
            });
        }

        // Tinte al 40 %: entero, los verdes azulados del colegio salen oliva y el crema del puente, gris.
        private static Color Tint(Color color) => Color.Lerp(Color.gray, color, 0.4f);

        private static void AddGrading(VolumeProfile profile, float bloomThreshold, float bloomIntensity, float vignette,
                                       Color vignetteColor, float temperature, float saturation, float contrast,
                                       float? exposure = null)
        {
            Ensure<Bloom>(profile, b =>
            {
                b.threshold.Override(bloomThreshold);
                b.intensity.Override(bloomIntensity);
            });
            Ensure<Vignette>(profile, v =>
            {
                v.intensity.Override(vignette);
                v.color.Override(vignetteColor);
            });
            Ensure<WhiteBalance>(profile, w => w.temperature.Override(temperature));
            Ensure<ColorAdjustments>(profile, c =>
            {
                c.saturation.Override(saturation);
                c.contrast.Override(contrast);
                // Solo en el base: compensa lo que Neutral oscurece los claros.
                if (exposure.HasValue) c.postExposure.Override(exposure.Value);
            });
        }

        private static void AddSplitToning(VolumeProfile profile, Color shadows, Color highlights) =>
            Ensure<SplitToning>(profile, s =>
            {
                s.shadows.Override(shadows);
                s.highlights.Override(highlights);
            });

        private static void EditProfile(string name, System.Action<VolumeProfile> fill)
        {
            string path = ProfilePath(name);
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            int before = profile != null ? profile.components.Count : -1;
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            fill(profile);
            bool changed = profile.components.Count != before;
            if (changed)
            {
                EditorUtility.SetDirty(profile);
                AssetDatabase.SaveAssetIfDirty(profile);
            }
            Debug.Log($"[RenderingSetup] {path}: {(changed ? "actualizado" : "sin cambios")}.");
        }

        private static void Ensure<T>(VolumeProfile profile, System.Action<T> set) where T : VolumeComponent
        {
            if (profile.Has<T>()) return;
            var effect = profile.Add<T>();
            effect.name = typeof(T).Name;
            effect.hideFlags = HideFlags.HideInHierarchy;
            set(effect);
            AssetDatabase.AddObjectToAsset(effect, profile);
        }

        private static string ProfilePath(string name) => $"{ProfilesFolder}/{name}.asset";

        private static void ConfigurePostProcess(CorridorCamera camera, PostProcessSector sector)
        {
            var director = Object.FindObjectsByType<PostProcessDirector>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
            if (director == null)
            {
                var go = new GameObject(VolumesName);
                SceneManager.MoveGameObjectToScene(go, camera.gameObject.scene);
                director = go.AddComponent<PostProcessDirector>();
                EditorSceneManager.MarkSceneDirty(go.scene);
            }

            // En la escena se guardan los pesos de la sala: así la vista de escena ya enseña su sector.
            GlobalVolume(director.transform, BaseProfile, 0f, 1f);
            var school = GlobalVolume(director.transform, SchoolProfile, 10f, sector == PostProcessSector.School ? 1f : 0f);
            var dream = GlobalVolume(director.transform, DreamProfile, 10f, sector == PostProcessSector.Dream ? 1f : 0f);
            var duel = GlobalVolume(director.transform, DuelProfile, 20f, 0f);
            Write(director, so =>
            {
                so.FindProperty("sector").intValue = (int)sector;
                so.FindProperty("corridorCamera").objectReferenceValue = camera;
                so.FindProperty("school").objectReferenceValue = school;
                so.FindProperty("dream").objectReferenceValue = dream;
                so.FindProperty("duel").objectReferenceValue = duel;
            });
        }

        private static Volume GlobalVolume(Transform parent, string name, float priority, float weight)
        {
            var child = parent.Find(name);
            if (child == null)
            {
                child = new GameObject(name).transform;
                child.SetParent(parent, false);
                EditorSceneManager.MarkSceneDirty(parent.gameObject.scene);
            }
            var volume = GetOrAdd<Volume>(child.gameObject);
            Write(volume, so =>
            {
                so.FindProperty("m_IsGlobal").boolValue = true;
                so.FindProperty("priority").floatValue = priority;
                so.FindProperty("weight").floatValue = weight;
                so.FindProperty("sharedProfile").objectReferenceValue = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath(name));
            });
            return volume;
        }
    }
}
