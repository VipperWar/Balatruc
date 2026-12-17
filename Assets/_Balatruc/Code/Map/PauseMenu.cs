using System;
using System.Collections.Generic;
using Balatruc.Deck;
using Balatruc.MainMenu;
using Balatruc.Presentation.Hud;
using Balatruc.Run;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Localization;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Balatruc.Map
{
    /// <summary>
    /// Menú de pausa de la exploración (Esc, GDD 10.1 y 10.4). Va en la escena Map; si no está, MapBuilder lo añade.
    ///   · Continuar: cierra la pausa (también Esc).
    ///   · Opciones: abre el panel de opciones.
    ///   · Crear otro mapa: pide confirmación y regenera el piso actual con otra semilla (como R en el sandbox).
    ///   · Guardar y salir: guarda la expedición y cierra el juego.
    ///   · Abandonar: pide confirmación, borra la partida guardada y vuelve al menú principal.
    /// Mientras está abierto el tiempo se detiene (timeScale 0) y el jugador no responde a las teclas.
    /// En una partida de cartas, Esc muestra Continuar, Opciones y Abandonar, también con el tiempo detenido:
    /// guardar o crear otro mapa a mitad de un duelo dejaría la partida a medias.
    /// La UI se crea por código, como el resto de paneles hasta que haya diseño.
    /// </summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        // Design System §3.1 (paleta núcleo).
        private static readonly Color Tinta = new Color32(0x03, 0x20, 0x27, 0xFF);
        private static readonly Color Crema = new Color32(0xFB, 0xEB, 0xC9, 0xFF);
        private static readonly Color Marfil = new Color32(0xFF, 0xF8, 0xEC, 0xFF);
        private static readonly Color Rojo = new Color32(0xE0, 0x4A, 0x1F, 0xFF);
        private static readonly Color Oro = new Color32(0xF9, 0xAC, 0x13, 0xFF);

        [SerializeField] private MapBuilder builder;

        [Tooltip("Prefab UI_OptionsPanel. Vacío = panel creado por código.")]
        [SerializeField] private OptionsPanel optionsPanelPrefab;

        [Header("Textos (tabla UI)")]
        [SerializeField] private LocalizedString title = new LocalizedString("UI", "pause.title");
        [SerializeField] private LocalizedString resumeLabel = new LocalizedString("UI", "pause.resume");
        [SerializeField] private LocalizedString optionsLabel = new LocalizedString("UI", "menu.item.options");
        [SerializeField] private LocalizedString newMapLabel = new LocalizedString("UI", "pause.newmap");
        [SerializeField] private LocalizedString saveQuitLabel = new LocalizedString("UI", "pause.savequit");
        [SerializeField] private LocalizedString abandonLabel = new LocalizedString("UI", "pause.abandon");
        [SerializeField] private LocalizedString abandonConfirm = new LocalizedString("UI", "pause.abandon.confirm");
        [SerializeField] private LocalizedString newMapConfirm = new LocalizedString("UI", "pause.newmap.confirm");
        [SerializeField] private LocalizedString cancelLabel = new LocalizedString("UI", "ui.cancel");
        [SerializeField] private LocalizedString saveError = new LocalizedString("UI", "ui.save.error");
        [SerializeField] private LocalizedString okLabel = new LocalizedString("UI", "ui.dialog.ok");
        [Tooltip("Solo en el tutorial: sustituye a Crear otro mapa, Guardar y salir y Abandonar.")]
        [SerializeField] private LocalizedString skipTutorialLabel = new LocalizedString("UI", "tutorial.skip");

        public bool IsOpen { get; private set; }

        private GameObject root;
        private OptionsPanel optionsPanel;
        private PlayerInteractor lockedPlayer;
        private int optionsClosedFrame = -1;
        private MinimapView map;
        private readonly List<(LocalizedString text, LocalizedString.ChangeHandler handler)> bindings =
            new List<(LocalizedString, LocalizedString.ChangeHandler)>();

        /// <summary>Lo usa MapBuilder si la escena no tiene menú de pausa.</summary>
        public static PauseMenu Ensure(MapBuilder mapBuilder)
        {
            var existing = FindFirstObjectByType<PauseMenu>(FindObjectsInactive.Include);
            if (existing != null) return existing;
            var menu = mapBuilder.gameObject.AddComponent<PauseMenu>();
            menu.builder = mapBuilder;
            return menu;
        }

        private void OnDisable()
        {
            if (IsOpen) Close();
        }

        private void OnDestroy()
        {
            Unbind();
            if (root != null) Destroy(root);
            if (optionsPanel != null) Destroy(optionsPanel.gameObject);
            Time.timeScale = 1f;
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;

            // Esc ya lo usan el diálogo, el mapa (M), la gestión de mazo y el panel de opciones: no se encadena con la pausa.
            if (DeckManagementLauncher.IsActive || DeckManagementLauncher.ClosedThisFrame || Balatruc.Rewards.RewardSceneLauncher.IsActive || Balatruc.Rewards.RewardSceneLauncher.ClosedThisFrame) return;
            if (ConfirmDialog.IsOpen || ConfirmDialog.ClosedThisFrame) return;
            if (ShopView.IsOpen || ShopView.ClosedThisFrame) return;
            if (Balatruc.Dialogue.DialogueView.IsOpen || Balatruc.Dialogue.DialogueView.ClosedThisFrame) return;
            if (Balatruc.Dialogue.DialogueShowcaseOverlay.IsOpen || Balatruc.Dialogue.DialogueShowcaseOverlay.ClosedThisFrame) return;
            if (map == null) map = FindFirstObjectByType<MinimapView>();
            if (map != null && map.CloseWithEsc()) return;
            if (MinimapView.EscClosedFrame == Time.frameCount) return;
            if (optionsPanel != null && optionsPanel.gameObject.activeSelf) return;
            if (optionsClosedFrame == Time.frameCount) return;

            if (IsOpen) Close();
            else Open();
        }

        public void Open()
        {
            if (IsOpen || !CanPause()) return;
            IsOpen = true;

            if (root == null) Build();
            bool match = Balatruc.Combat.PartidaCartasLauncher.IsActive;
            root.GetComponent<Canvas>().sortingOrder = match ? UiLayers.Options - 1 : 300;
            foreach (var button in explorationButtons) button.gameObject.SetActive(!match);
            var abandon = (RectTransform)root.transform.Find("Dimmer/Window/Abandon");
            abandon.anchoredPosition = new Vector2(0f, match ? -60f : -60f - 100f * explorationButtons.Count);
            root.SetActive(true);
            EnsureEventSystem();

            Time.timeScale = 0f;
            if (match) return; // El duelo conserva el bloqueo del jugador.
            var player = builder != null && builder.Navigator != null ? builder.Navigator.Player : null;
            lockedPlayer = player != null ? player.GetComponent<PlayerInteractor>() : null;
            if (lockedPlayer != null) lockedPlayer.LockControls(true);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            if (root != null) root.SetActive(false);
            Time.timeScale = 1f;
            if (lockedPlayer != null) lockedPlayer.LockControls(false);
            lockedPlayer = null;
        }

        // Ni durante un fundido, ni con un diálogo abierto, ni mientras Bootstrapper cambia de escena, ni durante la carga de una partida de cartas o gestión de mazo.
        private bool CanPause()
        {
            if (Balatruc.Combat.PartidaCartasLauncher.IsTransitioning || DeckManagementLauncher.IsActive || Balatruc.Rewards.RewardSceneLauncher.IsActive) return false;
            if (ConfirmDialog.IsOpen || ShopView.IsOpen || Balatruc.Dialogue.DialogueView.IsOpen || Balatruc.Dialogue.DialogueShowcaseOverlay.IsOpen) return false;
            if (UiLayers.InSequence) return false; // despertar del tutorial, resolución de una baza…
            if (builder != null && builder.Navigator != null && builder.Navigator.IsTransitioning) return false;
            if (Bootstrapper.Instance != null && Bootstrapper.Instance.IsBusy) return false;
            return true;
        }

        // ------------------------------------------------------------------ Acciones

        private void OpenOptions()
        {
            if (optionsPanel == null)
            {
                optionsPanel = optionsPanelPrefab != null ? Instantiate(optionsPanelPrefab) : OptionsPanel.CreateDefault();
                // Durante una partida la escena activa es la suya: allí el panel desaparecería al acabar el duelo.
                SceneManager.MoveGameObjectToScene(optionsPanel.gameObject, gameObject.scene);
                optionsPanel.Closed += () =>
                {
                    optionsClosedFrame = Time.frameCount;
                    if (IsOpen && root != null) root.SetActive(true);
                };
            }
            // La pausa se queda debajo: el panel de opciones va por encima de todo (OptionsPanel.SortingOrder)
            // y su fondo oscuro recoge los clics.
            optionsPanel.Open();
        }

        private readonly List<Button> explorationButtons = new List<Button>();

        private void SaveAndQuit()
        {
            var boot = Bootstrapper.Instance;
            bool saved = boot != null ? boot.SaveAndQuit() : SaveWithoutBoot();
            if (!saved) ConfirmDialog.Show(saveError.GetLocalizedString(), okLabel.GetLocalizedString());
        }

        // Sandbox sin Boot: la run de pruebas no se guarda, solo se sale de Play.
        private static bool SaveWithoutBoot()
        {
            var run = RunManager.Instance;
            if (run != null && !run.Save()) return false;
            Bootstrapper.Quit();
            return true;
        }

        private void AskNewMap()
        {
            ConfirmDialog.Ask(newMapConfirm.GetLocalizedString(), newMapLabel.GetLocalizedString(), cancelLabel.GetLocalizedString(),
                              onYes: () =>
                              {
                                  Close();
                                  if (RunManager.Instance != null) RunManager.Instance.Reroll();
                              });
        }

        /// <summary>Tutorial: cierra la pausa y pide confirmación para saltarlo.</summary>
        private void SkipTutorial()
        {
            Close();
            if (TutorialSkip != null) TutorialSkip();
            else Debug.LogWarning("[PauseMenu] No hay guion de tutorial en la escena que atienda «Saltar tutorial».", this);
        }

        /// <summary>
        /// Lo asigna TutorialDirector (Map no conoce el guion del tutorial). Se limpia al salir del tutorial.
        /// </summary>
        public static Action TutorialSkip { get; set; }

        // Enter Play Mode sin domain reload: los estáticos sobreviven entre Play y Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => TutorialSkip = null;

        private void AskAbandon()
        {
            ConfirmDialog.Ask(abandonConfirm.GetLocalizedString(), abandonLabel.GetLocalizedString(), cancelLabel.GetLocalizedString(),
                              onYes: Abandon, sortingOrder: root.GetComponent<Canvas>().sortingOrder + 1);
        }

        private void Abandon()
        {
            if (Balatruc.Combat.PartidaCartasLauncher.IsActive)
            {
                Balatruc.Combat.PartidaCartasLauncher.ExitForAbandon(FinishAbandon);
                return;
            }
            FinishAbandon();
        }

        private void FinishAbandon()
        {
            Close();
            var boot = Bootstrapper.Instance;
            if (boot != null)
            {
                boot.AbandonRun();
                return;
            }

            // Sandbox sin Boot: no hay menú al que volver; se empieza otra run de pruebas.
            Debug.LogWarning("[PauseMenu] Sin Boot no hay menú principal: se reinicia la run de pruebas.", this);
            var debugTool = FindFirstObjectByType<MapDebugTool>();
            if (debugTool != null) debugTool.Restart();
        }

        // ------------------------------------------------------------------ UI

        private void Build()
        {
            root = new GameObject("PauseMenu", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            SceneManager.MoveGameObjectToScene(root, gameObject.scene);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 300; // por encima del juego y del HUD; por debajo de ConfirmDialog (400) y del fundido (500)
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var dimmer = CreateImage(root.transform, "Dimmer", new Color(Tinta.r, Tinta.g, Tinta.b, 0.75f));
            var dimRect = (RectTransform)dimmer.transform;
            dimRect.anchorMin = Vector2.zero;
            dimRect.anchorMax = Vector2.one;
            dimRect.offsetMin = dimRect.offsetMax = Vector2.zero;

            var window = CreateImage(dimmer.transform, "Window", Marfil);
            ((RectTransform)window.transform).sizeDelta = new Vector2(560f, 640f);
            AddOutline(window.gameObject, 4f);

            var titleText = CreateText(window.transform, "Title", 56, Tinta, new Vector2(0f, 250f), new Vector2(500f, 80f));
            Bind(title, v => titleText.text = v);

            float y = 140f;
            AddButton(window.transform, "Resume", resumeLabel, Crema, Tinta, ref y, Close);
            AddButton(window.transform, "Options", optionsLabel, Crema, Tinta, ref y, OpenOptions);
            if (RunManager.Instance != null && RunManager.Instance.IsTutorial)
            {
                // El tutorial no se guarda ni se regenera: se puede seguir, saltarlo o abandonar.
                explorationButtons.Add(AddButton(window.transform, "SkipTutorial", skipTutorialLabel, Oro, Tinta, ref y, SkipTutorial));
            }
            else
            {
                explorationButtons.Add(AddButton(window.transform, "NewMap", newMapLabel, Crema, Tinta, ref y, AskNewMap));
                explorationButtons.Add(AddButton(window.transform, "SaveQuit", saveQuitLabel, Crema, Tinta, ref y, SaveAndQuit));
            }
            AddButton(window.transform, "Abandon", abandonLabel, Rojo, Marfil, ref y, AskAbandon);

            root.SetActive(false);
        }

        private Button AddButton(Transform parent, string name, LocalizedString label, Color background, Color foreground,
                                 ref float y, Action onClick)
        {
            var image = CreateImage(parent, name, background);
            var rect = (RectTransform)image.transform;
            rect.anchoredPosition = new Vector2(0f, y);
            rect.sizeDelta = new Vector2(420f, 80f);
            AddOutline(image.gameObject, 3f);
            y -= 100f;

            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(0.92f, 0.92f, 0.92f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.6f);
            button.colors = colors;
            if (onClick != null) button.onClick.AddListener(() => onClick());

            var text = CreateText(image.transform, "Label", 32, foreground, Vector2.zero, rect.sizeDelta);
            Bind(label, v => text.text = v);
            return button;
        }

        private void Bind(LocalizedString text, Action<string> apply)
        {
            if (text == null || text.IsEmpty) return;
            LocalizedString.ChangeHandler handler = value => apply(value);
            bindings.Add((text, handler));
            text.StringChanged += handler;
        }

        private void Unbind()
        {
            foreach (var (text, handler) in bindings) text.StringChanged -= handler;
            bindings.Clear();
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static Text CreateText(Transform parent, string name, int size, Color color, Vector2 position, Vector2 box)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchoredPosition = position;
            rect.sizeDelta = box;
            var text = go.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            return text;
        }

        private static void AddOutline(GameObject go, float size)
        {
            var outline = go.AddComponent<Outline>();
            outline.effectColor = Tinta;
            outline.effectDistance = new Vector2(size, -size);
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            new GameObject("EventSystem (temporal)", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        /// <summary>Lo usan las herramientas de editor al preparar la escena.</summary>
        public void SetUp(MapBuilder mapBuilder, OptionsPanel options)
        {
            builder = mapBuilder;
            optionsPanelPrefab = options;
        }
    }
}
