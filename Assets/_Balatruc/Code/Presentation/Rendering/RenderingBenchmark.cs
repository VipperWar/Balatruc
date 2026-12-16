#if DEVELOPMENT_BUILD && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Balatruc.Core.Map;
using Balatruc.Map;
using Balatruc.Run;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Balatruc.Presentation.Rendering
{
    /// <summary>
    /// Mide lo que cuesta el acabado visual. Solo en builds de desarrollo y solo si se arranca con
    /// «Balatruc.exe -rendering-benchmark». Entra en la primera sala, en una de evento y en un pasillo de cada una, en
    /// Map y en el tutorial, a 1920 × 1080 y sin VSync. En cada sitio mide los tres niveles de calidad y, en Alta, la imagen sin cada efecto. Deja el
    /// resultado en rendering-benchmark.txt y una captura de cada sitio, en la carpeta de datos del juego, y se cierra. No guarda partida ni ajustes.
    /// </summary>
    public sealed class RenderingBenchmark : MonoBehaviour
    {
        private const string Argument = "-rendering-benchmark";
        private const int Seed = 1234, WarmUpFrames = 60, MeasuredFrames = 400;
        private const int High = DisplayOptions.QualityLevels - 1;

        private readonly StringBuilder report = new StringBuilder();
        private int captures;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartIfAsked()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), Argument) < 0) return;
            var go = new GameObject(nameof(RenderingBenchmark));
            DontDestroyOnLoad(go);
            go.AddComponent<RenderingBenchmark>();
        }

        private IEnumerator Start()
        {
            Application.runInBackground = true;
            yield return null;
            while (Bootstrapper.Instance == null || Bootstrapper.Instance.IsBusy) yield return null;
            Object.FindFirstObjectByType<RunManager>().SavingEnabled = false; // comparte archivo con el editor
            Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            yield return new WaitForSecondsRealtime(2f);

            report.AppendLine($"{SystemInfo.graphicsDeviceName} · {SystemInfo.graphicsDeviceType} · {SystemInfo.processorType}");
            report.AppendLine($"{Screen.width} × {Screen.height} · mediana de {MeasuredFrames} fotogramas · milisegundos");

            Bootstrapper.Instance.StartRun(Seed);
            yield return MeasureMap("Colegio");
            Bootstrapper.Instance.ReturnToMenu();
            yield return null;
            while (Bootstrapper.Instance.IsBusy) yield return null;
            Bootstrapper.Instance.StartTutorial();
            yield return MeasureMap("Sueño");

            string path = Path.Combine(Application.persistentDataPath, "rendering-benchmark.txt");
            File.WriteAllText(path, report.ToString());
            Debug.Log($"[RenderingBenchmark] {path}\n{report}");
            Application.Quit();
        }

        private IEnumerator MeasureMap(string sector)
        {
            yield return null;
            while (Bootstrapper.Instance.IsBusy) yield return null;
            yield return new WaitForSecondsRealtime(4f); // entrada, fundidos y cargas
            yield return MeasureRoomAndCorridor(sector);

            // Los eventos pueden tener su propia forma de sala y de pasillo (el patio y el camino exterior).
            var builder = Object.FindFirstObjectByType<MapBuilder>();
            var patio = builder.Map.rooms.FirstOrDefault(r => r.type == RoomType.Event);
            if (patio == null) yield break;
            builder.Navigator.Begin(patio.id);
            yield return new WaitForSecondsRealtime(3f);
            yield return MeasureRoomAndCorridor(sector + ", evento");
        }

        private IEnumerator MeasureRoomAndCorridor(string place)
        {
            var builder = Object.FindFirstObjectByType<MapBuilder>();
            var room = builder.RoomNavigator.Current;
            yield return MeasureLevels($"{place}: {room.name}");

            var corridors = builder.CorridorNavigator;
            foreach (var direction in DirectionExtensions.All)
            {
                var door = room.Door(direction);
                if (door == null || !builder.Map.TryGetNeighbor(room.Node.id, direction, out _)) continue;
                door.Configure(DoorState.Open); // en el sueño están cerradas
                if (corridors.Move(direction)) break;
            }
            yield return new WaitForSecondsRealtime(3f);
            if (corridors.Current != null) yield return MeasureLevels($"{place}: {corridors.Current.name}");
            else report.AppendLine($"\n{place}: no se ha podido entrar en un pasillo.");
        }

        private IEnumerator MeasureLevels(string place)
        {
            report.AppendLine($"\n{place}\n{"",-22}{"GPU",8}{"CPU",8}");
            for (int level = 0; level < High; level++)
            {
                SetLevel(level);
                yield return Measure(QualitySettings.names[level]);
            }
            SetLevel(High);
            yield return Measure("High");

            var camera = Object.FindObjectsByType<RoomCamera>(FindObjectsSortMode.None).First().GetComponent<UniversalAdditionalCameraData>();
            var asset = UniversalRenderPipeline.asset;
            var lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var shadows = lights.Select(l => l.shadows).ToArray();

            void Shadows(bool on) { for (int i = 0; i < lights.Length; i++) lights[i].shadows = on ? shadows[i] : LightShadows.None; }
            void Ssao(bool on)
            {
                foreach (var renderer in asset.rendererDataList)
                    if (renderer != null)
                        foreach (var feature in renderer.rendererFeatures.OfType<ScreenSpaceAmbientOcclusion>()) feature.SetActive(on);
            }
            void Antialiasing(bool on)
            {
                asset.msaaSampleCount = on ? 4 : 1;
                GraphicsQualityApplier.Apply(camera, High);
                if (!on) camera.antialiasing = AntialiasingMode.None;
            }
            // Sin él, URP tampoco aplica el SMAA: se mide el postprocesado con los dos quitados.
            void PostProcess(bool on) => camera.renderPostProcessing = on;

            Shadows(false);
            yield return Measure("  sin sombras");
            Shadows(true);
            Ssao(false);
            yield return Measure("  sin SSAO");
            Ssao(true);
            Antialiasing(false);
            yield return Measure("  sin antialiasing");
            PostProcess(false);
            yield return Measure("  sin AA ni postpr.");
            Shadows(false);
            Ssao(false);
            yield return Measure("  sin nada");
            Shadows(true);
            Ssao(true);
            PostProcess(true);
            Antialiasing(true);
            yield return Measure("High, otra vez");
            report.AppendLine($"Memoria de la gráfica: {Profiler.GetAllocatedMemoryForGraphicsDriver() >> 20} MB · captura {++captures}");
            ScreenCapture.CaptureScreenshot(Path.Combine(Application.persistentDataPath, $"rendering-benchmark-{captures}.png"));
            yield return null;
        }

        private static void SetLevel(int level)
        {
            QualitySettings.SetQualityLevel(level, true);
            QualitySettings.vSyncCount = 0; // el nivel trae su propio VSync
            foreach (var camera in Object.FindObjectsByType<UniversalAdditionalCameraData>(FindObjectsSortMode.None))
                if (camera.renderPostProcessing) GraphicsQualityApplier.Apply(camera, level);
        }

        private IEnumerator Measure(string label)
        {
            for (int i = 0; i < WarmUpFrames; i++) yield return null;
            var gpu = new List<double>(MeasuredFrames);
            var cpu = new List<double>(MeasuredFrames);
            var timing = new FrameTiming[1];
            for (int i = 0; i < MeasuredFrames; i++)
            {
                FrameTimingManager.CaptureFrameTimings();
                yield return null;
                if (FrameTimingManager.GetLatestTimings(1, timing) == 0 || timing[0].gpuFrameTime <= 0) continue;
                gpu.Add(timing[0].gpuFrameTime);
                cpu.Add(timing[0].cpuFrameTime);
            }
            report.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0,-22}{1,8:0.00}{2,8:0.00}", label, Median(gpu), Median(cpu)));
        }

        private static double Median(List<double> values)
        {
            if (values.Count == 0) return double.NaN;
            values.Sort();
            return values[values.Count / 2];
        }
    }
}
#endif
