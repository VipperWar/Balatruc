using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.InputSystem;

namespace Balatruc.Run
{
    /// <summary>
    /// Todas las teclas y botones del juego y para qué sirve cada uno: es lo que enseña Opciones › Controles y el
    /// punto de partida para poder reasignarlas. Hay dos clases:
    ///   · Con acción (Action = «Player/…»): la tecla se lee de Settings/InputSystem_Actions (InputSystem.actions),
    ///     contando los cambios (effectivePath), así que si un día se reasigna, el texto se actualiza solo.
    ///   · Fijas (Keyboard / Gamepad = rutas de control): están escritas en el código que las lee
    ///     (Keyboard.current…; el fichero va en el comentario de cada una). Para poder reasignarlas, antes hay que
    ///     pasarlas a una acción del asset.
    /// Las acciones de la plantilla que el juego no usa (Attack, Look, Jump, Crouch, Previous, Next) no salen.
    /// Al añadir una tecla al juego, añádela aquí y su texto a la tabla UI (claves controls.*).
    /// </summary>
    public static class GameControls
    {
        public const string KeyboardGroup = "Keyboard&Mouse";
        public const string GamepadGroup = "Gamepad";

        /// <summary>Sin tecla o sin botón de mando.</summary>
        public const string None = "—";

        public enum Section
        {
            Exploration,
            Windows,
            MainMenu,

            /// <summary>Solo en el editor y en development build.</summary>
            Debug
        }

        public sealed class Control
        {
            public Section Section;

            /// <summary>Nombre corto (y de la fila en Opciones).</summary>
            public string Id;

            /// <summary>Para qué sirve, en la tabla UI.</summary>
            public string LabelKey;

            /// <summary>Acción del asset («Mapa/Acción»), o null si es fija.</summary>
            public string Action;

            /// <summary>Solo las fijas: rutas de control del teclado y el ratón.</summary>
            public string[] Keyboard;

            /// <summary>Solo las fijas: rutas de control del mando; vacío si no tiene.</summary>
            public string[] Gamepad;

            public bool IsFixed => Action == null;
        }

        public static readonly IReadOnlyList<Control> All = new[]
        {
            // Exploración
            Bound(Section.Exploration, "Move", "controls.move", "Player/Move"),          // ChibiController
            Bound(Section.Exploration, "Sprint", "controls.sprint", "Player/Sprint"),    // ChibiController
            Bound(Section.Exploration, "Interact", "controls.interact", "Player/Interact"), // PlayerInteractor
            Bound(Section.Exploration, "UseItem", "controls.useitem", "Player/UseItem"), // ExplorationHud
            Fixed(Section.Exploration, "Map", "controls.map", new[] { "<Keyboard>/m" }),     // ExplorationHud
            Fixed(Section.Exploration, "Deck", "controls.deck", new[] { "<Keyboard>/tab" }), // ExplorationHud
            Fixed(Section.Exploration, "Pause", "controls.pause", new[] { "<Keyboard>/escape" }), // PauseMenu
            Fixed(Section.Exploration, "Zoom", "controls.zoom.exploration", new[] { "<Mouse>/scroll" }), // CameraZoom

            // Diálogos y ventanas
            Fixed(Section.Windows, "Accept", "controls.accept", new[] { "<Keyboard>/e", "<Keyboard>/enter" }), // ConfirmDialog, TutorialWakeView
            Fixed(Section.Windows, "Cancel", "controls.cancel", new[] { "<Keyboard>/escape" }), // ConfirmDialog, OptionsPanel, PauseMenu

            // Menú principal
            Fixed(Section.MainMenu, "Select", "controls.menu.select", new[] { "<Mouse>/leftButton" }), // RoomRaycaster, MainMenuController
            Fixed(Section.MainMenu, "Orbit", "controls.menu.orbit", new[] { "<Mouse>/rightButton" }),  // CameraOrbit
            Fixed(Section.MainMenu, "MenuZoom", "controls.zoom", new[] { "<Mouse>/scroll" }),          // CameraOrbit

            // Pruebas (solo en el editor y en development build)
            Fixed(Section.Debug, "GiveItem", "controls.debug.give", new[] { "<Keyboard>/i" }),      // ExplorationHud
            Fixed(Section.Debug, "ClearItems", "controls.debug.clear", new[] { "<Keyboard>/o" }),   // ExplorationHud
            Fixed(Section.Debug, "Victory", "controls.debug.victory", new[] { "<Keyboard>/v" }),    // ExplorationHud
            Fixed(Section.Debug, "VictoryBoss", "controls.debug.victory.boss", new[] { "<Keyboard>/b" }), // ExplorationHud
            Fixed(Section.Debug, "TutorialRestart", "controls.debug.tutorial", new[] { "<Keyboard>/p" }), // TutorialDirector
            Fixed(Section.Debug, "SandboxDoors", "controls.debug.sandbox.doors",
                  new[] { "<Keyboard>/upArrow", "<Keyboard>/downArrow", "<Keyboard>/leftArrow", "<Keyboard>/rightArrow" }), // MapDebugTool
            Fixed(Section.Debug, "SandboxFloor", "controls.debug.sandbox.floor", new[] { "<Keyboard>/n" }), // MapDebugTool
            Fixed(Section.Debug, "SandboxRun", "controls.debug.sandbox.run", new[] { "<Keyboard>/r" }),     // MapDebugTool
            Fixed(Section.Debug, "SandboxMode", "controls.debug.sandbox.mode", new[] { "<Keyboard>/p" }),   // MapDebugTool
        };

        /// <summary>Clave de la tabla UI del título de cada sección.</summary>
        public static string SectionKey(Section section) => section switch
        {
            Section.Exploration => "controls.section.exploration",
            Section.Windows => "controls.section.windows",
            Section.MainMenu => "controls.section.menu",
            _ => "controls.section.debug"
        };

        // Nombres de tecla propios: «@clave» = de la tabla UI; si no, el texto tal cual. Lo que no está aquí sale con
        // el nombre del Input System (las letras, por ejemplo: «Q», «E»).
        private static readonly Dictionary<string, string> Names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "<Keyboard>/leftShift", "@controls.key.shift" },
            { "<Keyboard>/rightShift", "@controls.key.shift" },
            { "<Keyboard>/shift", "@controls.key.shift" },
            { "<Keyboard>/enter", "@controls.key.enter" },
            { "<Keyboard>/numpadEnter", "@controls.key.enter" },
            { "<Keyboard>/space", "@controls.key.space" },
            { "<Keyboard>/escape", "Esc" },
            { "<Keyboard>/tab", "Tab" },
            { "<Mouse>/leftButton", "@controls.key.lmb" },
            { "<Mouse>/rightButton", "@controls.key.rmb" },
            { "<Mouse>/scroll", "@controls.key.wheel" },
            { "<Mouse>/scroll/y", "@controls.key.wheel" },
            { "<Gamepad>/leftStick", "@controls.key.ls" },
            { "<Gamepad>/rightStick", "@controls.key.rs" },
            { "<Gamepad>/leftStickPress", "@controls.key.l3" },
            { "<Gamepad>/dpad", "@controls.key.dpad" },
            // Mando: nombres de Xbox, los habituales en PC.
            { "<Gamepad>/buttonNorth", "Y" },
            { "<Gamepad>/buttonSouth", "A" },
            { "<Gamepad>/buttonEast", "B" },
            { "<Gamepad>/buttonWest", "X" },
            { "<Gamepad>/rightTrigger", "RT" },
            { "<Gamepad>/leftTrigger", "LT" },
            { "<Gamepad>/rightShoulder", "RB" },
            { "<Gamepad>/leftShoulder", "LB" },
            { "<Gamepad>/start", "Start" },
            { "<Gamepad>/select", "Back" },
        };

        private static readonly string[] Wasd = { "<Keyboard>/w", "<Keyboard>/a", "<Keyboard>/s", "<Keyboard>/d" };
        private static readonly string[] Arrows = { "<Keyboard>/upArrow", "<Keyboard>/leftArrow", "<Keyboard>/downArrow", "<Keyboard>/rightArrow" };

        /// <summary>Todas las claves de la tabla UI que usa la lista (para pedirlas al abrir Opciones).</summary>
        public static IEnumerable<string> TextKeys =>
            new[] { "controls.note", "controls.header.action", "controls.header.keyboard", "controls.header.gamepad", "controls.key.arrows" }
                .Concat(Enum.GetValues(typeof(Section)).Cast<Section>().Select(SectionKey))
                .Concat(All.Select(c => c.LabelKey))
                .Concat(Names.Values.Where(v => v.StartsWith("@")).Select(v => v.Substring(1)))
                .Distinct();

        /// <summary>
        /// Las teclas de un control, para leer: «WASD / Flechas», «E / Intro», «RT». <see cref="None"/> si no tiene.
        /// <paramref name="localize"/> da el texto de una clave de la tabla UI.
        /// </summary>
        public static string Describe(Control control, bool gamepad, Func<string, string> localize)
        {
            var paths = Paths(control, gamepad);
            if (paths.Count == 0) return None;

            var names = new List<string>();
            if (RemoveAll(paths, Wasd)) names.Add("WASD");
            if (RemoveAll(paths, Arrows))
            {
                string arrows = localize("controls.key.arrows");
                if (!string.IsNullOrEmpty(arrows)) names.Add(arrows);
            }
            foreach (string path in paths)
            {
                string name = Name(path, localize);
                if (!string.IsNullOrEmpty(name) && !names.Contains(name)) names.Add(name);
            }
            return names.Count > 0 ? string.Join(" / ", names) : None;
        }

        /// <summary>Rutas de control de un control para el teclado y el ratón o para el mando.</summary>
        public static List<string> Paths(Control control, bool gamepad)
        {
            if (control.IsFixed)
                return new List<string>((gamepad ? control.Gamepad : control.Keyboard) ?? Array.Empty<string>());

            var paths = new List<string>();
            var action = InputSystem.actions != null ? InputSystem.actions.FindAction(control.Action) : null;
            if (action == null) return paths;

            var mask = InputBinding.MaskByGroup(gamepad ? GamepadGroup : KeyboardGroup);
            foreach (var binding in action.bindings)
            {
                if (binding.isComposite || !mask.Matches(binding)) continue;
                if (!string.IsNullOrEmpty(binding.effectivePath)) paths.Add(binding.effectivePath);
            }
            return paths;
        }

        private static string Name(string path, Func<string, string> localize)
        {
            if (Names.TryGetValue(path, out string name))
                return name.StartsWith("@") ? localize(name.Substring(1)) : name;
            return InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice);
        }

        // Quita las rutas de group si están todas (WASD, flechas) y dice si las ha quitado.
        private static bool RemoveAll(List<string> paths, string[] group)
        {
            if (!group.All(g => paths.Any(p => string.Equals(p, g, StringComparison.OrdinalIgnoreCase)))) return false;
            paths.RemoveAll(p => group.Any(g => string.Equals(p, g, StringComparison.OrdinalIgnoreCase)));
            return true;
        }

        private static Control Bound(Section section, string id, string labelKey, string action) =>
            new Control { Section = section, Id = id, LabelKey = labelKey, Action = action };

        private static Control Fixed(Section section, string id, string labelKey, string[] keyboard, string[] gamepad = null) =>
            new Control { Section = section, Id = id, LabelKey = labelKey, Keyboard = keyboard, Gamepad = gamepad ?? Array.Empty<string>() };
    }
}
