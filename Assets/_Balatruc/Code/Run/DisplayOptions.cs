using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Balatruc.Run
{
    /// <summary>Modo de pantalla de la pestaña Gráficos.</summary>
    public enum WindowMode { Fullscreen = 0, Borderless = 1, Windowed = 2 }

    /// <summary>
    /// Ajustes de la pestaña Gráficos de Opciones. Se guardan en PlayerPrefs y se aplican al arrancar el juego:
    ///   · Pantalla: modo (completa, ventana sin bordes, ventana) y resolución. Opciones pide confirmarlos y los
    ///     revierte a los 10 s si no se confirman. En el editor no cambian nada (la ventana de Game manda).
    ///   · VSync y límite de FPS (el límite solo cuenta sin VSync).
    ///   · Calidad: los niveles de Project Settings > Quality. Baja, Media y Alta, cada uno con su URP Asset.
    ///   · Niebla: activada y densidad (FogLayers las aplica en juego).
    /// </summary>
    public static class DisplayOptions
    {
        private const string WindowModeKey = "Balatruc.Display.WindowMode";
        private const string WidthKey = "Balatruc.Display.Width";
        private const string HeightKey = "Balatruc.Display.Height";
        private const string VSyncKey = "Balatruc.Display.VSync";
        private const string FpsCapKey = "Balatruc.Display.FpsCap";
        private const string QualityKey = "Balatruc.Display.QualityLevel";
        private const string OldQualityKey = "Balatruc.Display.Quality"; // hasta el 16/12/2026: los seis niveles de Unity
        private const string FogEnabledKey = "Balatruc.Display.Fog";
        private const string FogDensityKey = "Balatruc.Display.FogDensity";

        /// <summary>Límites de FPS que ofrece Opciones. 0 = sin límite.</summary>
        public static readonly int[] FpsCaps = { 0, 30, 60, 120, 144 };

        public const float FogDensityMin = 0.25f, FogDensityMax = 1.5f, FogDensityDefault = 1f;

        /// <summary>Se dispara al cambiar cualquier ajuste gráfico.</summary>
        public static event Action Changed;

        /// <summary>Modo de pantalla y resolución juntos, para poder revertirlos.</summary>
        public struct ScreenState
        {
            public WindowMode mode;
            public Vector2Int size;
        }

        public static WindowMode WindowMode =>
            (WindowMode)Mathf.Clamp(PlayerPrefs.GetInt(WindowModeKey, (int)WindowMode.Borderless), 0, 2);

        /// <summary>Resolución elegida; si no hay ninguna, la del monitor.</summary>
        public static Vector2Int Resolution
        {
            get
            {
                int w = PlayerPrefs.GetInt(WidthKey, 0), h = PlayerPrefs.GetInt(HeightKey, 0);
                return w > 0 && h > 0 ? new Vector2Int(w, h) : Native;
            }
        }

        public static ScreenState CurrentScreen => new ScreenState { mode = WindowMode, size = Resolution };

        /// <summary>Resoluciones del monitor, sin repetir por frecuencia, de mayor a menor. Incluye la actual.</summary>
        public static List<Vector2Int> AvailableResolutions()
        {
            var list = Screen.resolutions.Select(r => new Vector2Int(r.width, r.height)).ToList();
            list.Add(Resolution);
            return list.Distinct().OrderByDescending(r => r.x).ThenByDescending(r => r.y).ToList();
        }

        /// <summary>Cambia modo y resolución y los aplica.</summary>
        public static void SetScreen(ScreenState state)
        {
            PlayerPrefs.SetInt(WindowModeKey, (int)state.mode);
            PlayerPrefs.SetInt(WidthKey, state.size.x);
            PlayerPrefs.SetInt(HeightKey, state.size.y);
            PlayerPrefs.Save();
            ApplyScreen();
            Changed?.Invoke();
        }

        public static bool VSync
        {
            get => PlayerPrefs.GetInt(VSyncKey, 1) == 1;
            set
            {
                if (value == VSync) return;
                PlayerPrefs.SetInt(VSyncKey, value ? 1 : 0);
                Save(ApplyFrameRate);
            }
        }

        /// <summary>Límite de FPS (0 = sin límite). Solo cuenta con el VSync desactivado.</summary>
        public static int FpsCap
        {
            get
            {
                int value = PlayerPrefs.GetInt(FpsCapKey, 0);
                return Array.IndexOf(FpsCaps, value) >= 0 ? value : 0;
            }
            set
            {
                if (value == FpsCap || Array.IndexOf(FpsCaps, value) < 0) return;
                PlayerPrefs.SetInt(FpsCapKey, value);
                Save(ApplyFrameRate);
            }
        }

        /// <summary>Niveles de calidad: 0 = baja, 1 = media, 2 = alta.</summary>
        public const int QualityLevels = 3;

        public const int OldQualityLevels = 6;

        /// <summary>Pasa un nivel de los seis de antes (Very Low … Ultra) a los tres de ahora, de dos en dos.</summary>
        public static int FromOldQuality(int level) => Mathf.Clamp(level / 2, 0, QualityLevels - 1);

        /// <summary>Nivel de calidad (índice de Project Settings > Quality). Sin elegir, el del proyecto.</summary>
        public static int QualityLevel
        {
            get
            {
                int count = QualitySettings.names.Length;
                int value = PlayerPrefs.HasKey(QualityKey) ? PlayerPrefs.GetInt(QualityKey)
                    : PlayerPrefs.HasKey(OldQualityKey) ? FromOldQuality(PlayerPrefs.GetInt(OldQualityKey))
                    : -1;
                return value >= 0 && value < count ? value : QualitySettings.GetQualityLevel();
            }
            set
            {
                if (value < 0 || value >= QualitySettings.names.Length || value == QualityLevel) return;
                PlayerPrefs.SetInt(QualityKey, value);
                Save(() => { ApplyQuality(); ApplyFrameRate(); }); // cambiar de nivel reinicia el VSync del nivel
            }
        }

        public static bool FogEnabled
        {
            get => PlayerPrefs.GetInt(FogEnabledKey, 1) == 1;
            set
            {
                if (value == FogEnabled) return;
                PlayerPrefs.SetInt(FogEnabledKey, value ? 1 : 0);
                Save(null);
            }
        }

        /// <summary>Multiplica la densidad de toda la niebla (0,25–1,5).</summary>
        public static float FogDensity
        {
            get => Mathf.Clamp(PlayerPrefs.GetFloat(FogDensityKey, FogDensityDefault), FogDensityMin, FogDensityMax);
            set
            {
                value = Mathf.Clamp(value, FogDensityMin, FogDensityMax);
                if (Mathf.Approximately(value, FogDensity)) return;
                PlayerPrefs.SetFloat(FogDensityKey, value);
                Save(null);
            }
        }

        /// <summary>Aplica todo: calidad, VSync y FPS, y pantalla.</summary>
        public static void ApplyAll()
        {
            ApplyQuality();
            ApplyFrameRate();
            ApplyScreen();
        }

        private static Vector2Int Native => new Vector2Int(Screen.currentResolution.width, Screen.currentResolution.height);

        private static void Save(Action apply)
        {
            PlayerPrefs.Save();
            apply?.Invoke();
            Changed?.Invoke();
        }

        private static void ApplyQuality()
        {
            int level = QualityLevel;
            if (level != QualitySettings.GetQualityLevel()) QualitySettings.SetQualityLevel(level, true);
        }

        private static void ApplyFrameRate()
        {
            QualitySettings.vSyncCount = VSync ? 1 : 0;
            Application.targetFrameRate = VSync || FpsCap <= 0 ? -1 : FpsCap;
        }

        private static void ApplyScreen()
        {
            if (Application.isEditor) return; // en el editor manda la ventana de Game
            var size = Resolution;
            Screen.SetResolution(size.x, size.y, ToUnity(WindowMode));
        }

        private static FullScreenMode ToUnity(WindowMode mode) => mode switch
        {
            WindowMode.Fullscreen => FullScreenMode.ExclusiveFullScreen,
            WindowMode.Windowed => FullScreenMode.Windowed,
            _ => FullScreenMode.FullScreenWindow,
        };

        // Enter Play Mode sin domain reload: los estáticos sobreviven entre Play y Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Changed = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void ApplyOnStart() => ApplyAll();
    }
}
