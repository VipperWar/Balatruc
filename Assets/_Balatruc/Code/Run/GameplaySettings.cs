using System;
using Balatruc.Core.Map;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace Balatruc.Run
{
    /// <summary>
    /// Ajustes elegidos en el panel de opciones. Se guardan en PlayerPrefs.
    ///   · Modo de mapa: la run lo copia al empezar (RunState.mapLayout), así que cambiarlo a mitad de partida
    ///     solo afecta a la siguiente.
    ///   · Idioma: se aplica al momento y se recupera al arrancar el juego (antes de cargar la primera escena).
    ///   · Tutorial: si ya se ha hecho (o saltado).
    ///   · Mapa (M): opacidad y escala. HUD: escala, mostrar la semilla y la brújula (las dos ocultas por defecto). Al momento.
    ///   · Objetos: mostrar los pasivos bajo el activo (ocultos por defecto) y su opacidad (30–100 %, 70 %). Al momento.
    ///   · Cámara: zoom con la rueda del ratón (desactivado por defecto). Al momento.
    ///   · Accesibilidad: reducir animaciones (desactivado por defecto; hoy deja quieta la niebla) y resaltar los
    ///     objetos interactuables con un contorno (activado por defecto). Al momento.
    ///   · Sonido: volumen general, de la música y de los efectos (0–1). Al momento.
    /// Los ajustes de la pestaña Gráficos están en DisplayOptions.
    /// </summary>
    public static class GameplaySettings
    {
        private const string MapLayoutKey = "Balatruc.MapLayout";
        private const string LanguageKey = "Balatruc.Language";
        private const string MinimapOpacityKey = "Balatruc.Minimap.Opacity";
        private const string MinimapScaleKey = "Balatruc.Minimap.Scale";
        private const string MinimapShowSeedKey = "Balatruc.Minimap.ShowSeed";
        private const string CompassVisibleKey = "Balatruc.Hud.Compass";
        private const string MatchInfoMinimizedKey = "Balatruc.Match.InfoMinimized";
        private const string HudScaleKey = "Balatruc.Interface.Scale";
        private const string OldHudScaleKey = "Balatruc.Hud.Scale"; // hasta el 16/12/2026: 1× era el tamaño original
        private const string WheelZoomKey = "Balatruc.Camera.WheelZoom";
        private const string ReduceMotionKey = "Balatruc.Accessibility.ReduceMotion";
        private const string HighlightInteractablesKey = "Balatruc.Accessibility.HighlightInteractables";
        private const string TutorialCompletedKey = "Balatruc.Tutorial.Completed";
        private const string ShowPassiveItemsKey = "Balatruc.Hud.PassiveItems";
        private const string PassiveItemsOpacityKey = "Balatruc.Hud.PassiveItems.Opacity";
        private const string MasterVolumeKey = "Balatruc.Sound.Master";
        private const string MusicVolumeKey = "Balatruc.Sound.Music";
        private const string SfxVolumeKey = "Balatruc.Sound.Sfx";
        private const string DebugAutoWinDuelsKey = "Balatruc.Debug.AutoWinDuels";
        public const float MasterVolumeDefault = 1f, MusicVolumeDefault = 0.45f, SfxVolumeDefault = 0.8f;
        public const float HudScaleMin = 1f, HudScaleMax = 2f, HudScaleDefault = 1f;

        // Tamaño real de la interfaz a 1×, respecto al tamaño con el que está diseñada.
        private const float HudBaseSize = 0.75f;

        public const float PassiveItemsOpacityMin = 0.3f, PassiveItemsOpacityMax = 1f, PassiveItemsOpacityDefault = 0.7f;

        public const float MinimapOpacityMin = 0.2f, MinimapOpacityMax = 1f, MinimapOpacityDefault = 0.85f;
        public const float MinimapScaleMin = 0.5f, MinimapScaleMax = 1.5f, MinimapScaleDefault = 1f;

        /// <summary>Se dispara al cambiar cualquier ajuste.</summary>
        public static event Action Changed;

        /// <summary>Modo de recorrido del mapa para la próxima run. Por defecto, sala a sala.</summary>
        public static MapLayoutMode MapLayout
        {
            get
            {
                int value = PlayerPrefs.GetInt(MapLayoutKey, (int)MapLayoutMode.RoomToRoom);
                return Enum.IsDefined(typeof(MapLayoutMode), value) ? (MapLayoutMode)value : MapLayoutMode.RoomToRoom;
            }
            set
            {
                if (value == MapLayout) return;
                PlayerPrefs.SetInt(MapLayoutKey, (int)value);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        /// <summary>
        /// El tutorial ya se ha terminado o saltado. Mientras sea false, el portátil del menú lleva al tutorial
        /// (obligatorio la primera vez, con opción de saltarlo). «Repetir tutorial» en Opciones lo vuelve a false.
        /// </summary>
        public static bool TutorialCompleted
        {
            get => PlayerPrefs.GetInt(TutorialCompletedKey, 0) == 1;
            set
            {
                if (value == TutorialCompleted) return;
                PlayerPrefs.SetInt(TutorialCompletedKey, value ? 1 : 0);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        /// <summary>Opacidad del minimapa (0,2–1).</summary>
        public static float MinimapOpacity
        {
            get => Mathf.Clamp(PlayerPrefs.GetFloat(MinimapOpacityKey, MinimapOpacityDefault), MinimapOpacityMin, MinimapOpacityMax);
            set => SetFloat(MinimapOpacityKey, Mathf.Clamp(value, MinimapOpacityMin, MinimapOpacityMax));
        }

        /// <summary>Escala del minimapa (0,5–1,5).</summary>
        public static float MinimapScale
        {
            get => Mathf.Clamp(PlayerPrefs.GetFloat(MinimapScaleKey, MinimapScaleDefault), MinimapScaleMin, MinimapScaleMax);
            set => SetFloat(MinimapScaleKey, Mathf.Clamp(value, MinimapScaleMin, MinimapScaleMax));
        }

        /// <summary>Mostrar la semilla bajo el minimapa. Por defecto, oculta.</summary>
        public static bool MinimapShowSeed
        {
            get => PlayerPrefs.GetInt(MinimapShowSeedKey, 0) == 1;
            set
            {
                if (value == MinimapShowSeed) return;
                PlayerPrefs.SetInt(MinimapShowSeedKey, value ? 1 : 0);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        /// <summary>
        /// Escala de la interfaz que elige el jugador (1–2). Para escalar un elemento se usa <see cref="HudSize"/>.
        /// </summary>
        public static float HudScale
        {
            get
            {
                // Quien ya la hubiera cambiado con la numeración antigua conserva el mismo tamaño en pantalla.
                float saved = PlayerPrefs.HasKey(HudScaleKey) ? PlayerPrefs.GetFloat(HudScaleKey)
                    : PlayerPrefs.HasKey(OldHudScaleKey) ? PlayerPrefs.GetFloat(OldHudScaleKey) / HudBaseSize
                    : HudScaleDefault;
                return Mathf.Clamp(saved, HudScaleMin, HudScaleMax);
            }
            set => SetFloat(HudScaleKey, Mathf.Clamp(value, HudScaleMin, HudScaleMax));
        }

        /// <summary>Lo que se multiplica el tamaño de diseño de cada elemento (0,75–1,5). Crecen desde su esquina.</summary>
        public static float HudSize => HudScale * HudBaseSize;

        /// <summary>Mostrar los objetos pasivos bajo el activo, en el HUD. Por defecto, ocultos.</summary>
        public static bool ShowPassiveItems
        {
            get => PlayerPrefs.GetInt(ShowPassiveItemsKey, 0) == 1;
            set
            {
                if (value == ShowPassiveItems) return;
                PlayerPrefs.SetInt(ShowPassiveItemsKey, value ? 1 : 0);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        /// <summary>Opacidad de los objetos pasivos del HUD (0,3–1). Por defecto, 0,7.</summary>
        public static float PassiveItemsOpacity
        {
            get => Mathf.Clamp(PlayerPrefs.GetFloat(PassiveItemsOpacityKey, PassiveItemsOpacityDefault), PassiveItemsOpacityMin, PassiveItemsOpacityMax);
            set => SetFloat(PassiveItemsOpacityKey, Mathf.Clamp(value, PassiveItemsOpacityMin, PassiveItemsOpacityMax));
        }

        /// <summary>Mostrar la brújula de la exploración. Por defecto, oculta.</summary>
        public static bool CompassVisible
        {
            get => PlayerPrefs.GetInt(CompassVisibleKey, 0) == 1;
            set
            {
                if (value == CompassVisible) return;
                PlayerPrefs.SetInt(CompassVisibleKey, value ? 1 : 0);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        /// <summary>Panel de bazas de la partida minimizado. Se recuerda de una partida a otra.</summary>
        public static bool MatchInfoMinimized
        {
            get => PlayerPrefs.GetInt(MatchInfoMinimizedKey, 0) == 1;
            set
            {
                if (value == MatchInfoMinimized) return;
                PlayerPrefs.SetInt(MatchInfoMinimizedKey, value ? 1 : 0);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        /// <summary>Acercar y alejar la cámara de exploración con la rueda del ratón (CameraZoom). Por defecto, desactivado.</summary>
        public static bool WheelZoom
        {
            get => PlayerPrefs.GetInt(WheelZoomKey, 0) == 1;
            set
            {
                if (value == WheelZoom) return;
                PlayerPrefs.SetInt(WheelZoomKey, value ? 1 : 0);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        /// <summary>Reducir animaciones (Design System §9). Por ahora deja quieta la niebla. Por defecto, desactivado.</summary>
        public static bool ReduceMotion
        {
            get => PlayerPrefs.GetInt(ReduceMotionKey, 0) == 1;
            set
            {
                if (value == ReduceMotion) return;
                PlayerPrefs.SetInt(ReduceMotionKey, value ? 1 : 0);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        /// <summary>
        /// Contorno de color en los objetos con los que se puede interactuar (ObjectOutline). Por defecto, activado.
        /// </summary>
        public static bool HighlightInteractables
        {
            get => PlayerPrefs.GetInt(HighlightInteractablesKey, 1) == 1;
            set
            {
                if (value == HighlightInteractables) return;
                PlayerPrefs.SetInt(HighlightInteractablesKey, value ? 1 : 0);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        /// <summary>
        /// Herramientas de depuración disponibles: en el editor y en las builds de desarrollo (Debug.isDebugBuild).
        /// En una build normal no hay ninguna, aunque quede guardado algún ajuste de depuración.
        /// </summary>
        public static bool DebugToolsAvailable => Debug.isDebugBuild;

        /// <summary>
        /// Depuración: los duelos se ganan al instante, sin jugar la partida de cartas (PartidaCartasLauncher), para
        /// avanzar rápido por el mapa o el tutorial. Solo con DebugToolsAvailable. Por defecto, desactivado.
        /// </summary>
        public static bool DebugAutoWinDuels
        {
            get => DebugToolsAvailable && PlayerPrefs.GetInt(DebugAutoWinDuelsKey, 0) == 1;
            set
            {
                if (value == (PlayerPrefs.GetInt(DebugAutoWinDuelsKey, 0) == 1)) return;
                PlayerPrefs.SetInt(DebugAutoWinDuelsKey, value ? 1 : 0);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        /// <summary>Volumen general (0–1): multiplica la música y los efectos. Por defecto, 1.</summary>
        public static float MasterVolume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(MasterVolumeKey, MasterVolumeDefault));
            set => SetFloat(MasterVolumeKey, Mathf.Clamp01(value));
        }

        /// <summary>Volumen de la música (0–1). Por defecto, 0,45.</summary>
        public static float MusicVolume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumeKey, MusicVolumeDefault));
            set => SetFloat(MusicVolumeKey, Mathf.Clamp01(value));
        }

        /// <summary>Volumen de los efectos de sonido (0–1). Por defecto, 0,8.</summary>
        public static float SfxVolume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolumeKey, SfxVolumeDefault));
            set => SetFloat(SfxVolumeKey, Mathf.Clamp01(value));
        }

        private static void SetFloat(string key, float value)
        {
            if (Mathf.Approximately(PlayerPrefs.GetFloat(key, float.NaN), value)) return;
            PlayerPrefs.SetFloat(key, value);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        /// <summary>Código del idioma guardado (es, en, ca-ES-valencia), o vacío si nunca se ha elegido.</summary>
        public static string LanguageCode => PlayerPrefs.GetString(LanguageKey, "");

        /// <summary>Cambia el idioma al momento y lo guarda para los próximos arranques.</summary>
        public static void SetLanguage(Locale locale)
        {
            if (locale == null) return;
            LocalizationSettings.SelectedLocale = locale;
            PlayerPrefs.SetString(LanguageKey, locale.Identifier.Code);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        // Enter Play Mode sin domain reload: los estáticos sobreviven entre Play y Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Changed = null;

        // Sin un selector de PlayerPrefs en Localization Settings, el idioma guardado se aplica aquí.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplySavedLanguage()
        {
            string code = LanguageCode;
            if (string.IsNullOrEmpty(code)) return;

            LocalizationSettings.InitializationOperation.Completed += _ =>
            {
                var locale = LocalizationSettings.AvailableLocales.GetLocale(new LocaleIdentifier(code));
                if (locale != null) LocalizationSettings.SelectedLocale = locale;
            };
        }
    }
}
