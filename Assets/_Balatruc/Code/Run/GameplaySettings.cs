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
    /// </summary>
    public static class GameplaySettings
    {
        private const string MapLayoutKey = "Balatruc.MapLayout";
        private const string LanguageKey = "Balatruc.Language";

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
