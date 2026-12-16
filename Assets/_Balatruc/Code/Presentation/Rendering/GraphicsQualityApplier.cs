using Balatruc.Run;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Balatruc.Presentation.Rendering
{
    /// <summary>
    /// Pone en las cámaras el antialiasing del nivel de calidad elegido en Opciones. El MSAA, las sombras y el SSAO van en
    /// el URP Asset de cada nivel (los crea *Balatruc > Rendering > Configurar escenas de mapa*), pero el FXAA y el SMAA
    /// son de cada cámara. También con las escenas que se cargan encima. Las cámaras sin postprocesado no se tocan.
    /// </summary>
    public static class GraphicsQualityApplier
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Start()
        {
            // Enter Play Mode sin domain reload: se quitan antes por si quedan del Play anterior.
            DisplayOptions.Changed -= ApplyToAll;
            DisplayOptions.Changed += ApplyToAll;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            ApplyToAll();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => ApplyToAll();

        private static void ApplyToAll()
        {
            foreach (var camera in Object.FindObjectsByType<UniversalAdditionalCameraData>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (camera.renderPostProcessing) Apply(camera, DisplayOptions.QualityLevel);
        }

        /// <summary>Baja: FXAA. Media: SMAA medio. Alta: SMAA alto.</summary>
        public static void Apply(UniversalAdditionalCameraData camera, int level)
        {
            camera.antialiasing = level <= 0 ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            camera.antialiasingQuality = level == 1 ? AntialiasingQuality.Medium : AntialiasingQuality.High;
        }
    }
}
