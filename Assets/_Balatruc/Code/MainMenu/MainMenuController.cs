using System.Collections;
using Balatruc.Deck;
using Balatruc.Presentation.Hud;
using Balatruc.Run;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Localization;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Balatruc.MainMenu
{
    /// <summary>
    /// Flujo del menú principal: «Haz clic en la pantalla» → menú activo (etiqueta al pasar el ratón) → Iniciar partida
    /// (portátil), Opciones (temporizador), Créditos (persiana) o Salir (cama; pide confirmación y cierra el juego).
    /// Los textos salen de la tabla de localización UI y se actualizan solos si cambia el idioma.
    /// Con Boot cargado, la partida la empieza el Bootstrapper (genera el mapa y carga Map en aditivo).
    /// Si hay una expedición guardada, el portátil pregunta antes: continuar, nueva expedición o cancelar.
    /// Una expedición nueva y el tutorial empiezan con la cinemática de la puerta (NewRunCinematic); continuar, no.
    /// </summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        private enum State { Intro, Menu, Options, Credits, Deck, Quitting, Starting }

        [Header("Referencias")]
        [Tooltip("La Main Camera (la que tiene RoomRaycaster).")]
        [SerializeField] private RoomRaycaster raycaster;
        [SerializeField] private Text hintText;
        [SerializeField] private Text hoverLabel;

        [Header("Botones (Placeholder)")]
        [SerializeField] private Button quitButton;
        [SerializeField] private Button creditsButton;

        [Header("Textos (tabla UI)")]
        [SerializeField] private LocalizedString introText = new LocalizedString("UI", "menu.intro");
        [SerializeField] private LocalizedString menuText = new LocalizedString("UI", "menu.hint");
        [SerializeField] private Vector2 labelOffset = new Vector2(24f, -24f);

        [Header("Partida guardada (tabla UI)")]
        [SerializeField] private LocalizedString continuePrompt = new LocalizedString("UI", "menu.continue.prompt");
        [SerializeField] private LocalizedString continueLabel = new LocalizedString("UI", "menu.continue");
        [SerializeField] private LocalizedString newRunLabel = new LocalizedString("UI", "menu.newrun");
        [SerializeField] private LocalizedString cancelLabel = new LocalizedString("UI", "ui.cancel");
        [SerializeField] private LocalizedString continueError = new LocalizedString("UI", "menu.continue.error");

        [Header("Salir (tabla UI)")]
        [SerializeField] private LocalizedString quitPrompt = new LocalizedString("UI", "menu.exit.prompt");
        [SerializeField] private LocalizedString quitLabel = new LocalizedString("UI", "menu.exit.confirm");

        [Header("Opciones")]
        [Tooltip("Prefab UI_OptionsPanel. Vacío = se crea un panel por código. Lo asigna Balatruc > Menú > Crear prefab de opciones.")]
        [SerializeField] private OptionsPanel optionsPanelPrefab;

        [Header("Nueva expedición")]
        [Tooltip("Cinemática de la puerta. Vacío = la expedición empieza sin cinemática. La asigna Balatruc > Menú > Montar habitación nueva y cinemática en MainMenu.")]
        [SerializeField] private NewRunCinematic cinematic;

        [Header("Solo para pruebas sin Boot")]
        [Tooltip("Escena que se carga al iniciar partida si se abre MainMenu sin Boot. Con Boot se ignora.")]
        [FormerlySerializedAs("gameScene")]
        [SerializeField] private string fallbackScene;

        private State state = State.Intro;
        private LocalizedString shownHint;
        private OptionsPanel optionsPanel;

        private void Awake()
        {
            if (hintText == null || hoverLabel == null || quitButton == null || creditsButton == null) CreateUI();
        }

        private void Start()
        {
            EnsureEventSystem();
            if (quitButton != null) quitButton.onClick.AddListener(QuitGame);
            if (creditsButton != null) creditsButton.onClick.AddListener(ShowCredits);

            if (raycaster == null)
            {
                Debug.LogError("[MainMenuController] Falta asignar el RoomRaycaster.", this);
                enabled = false;
                return;
            }

            raycaster.enabled = false;
            raycaster.HoverChanged += OnHoverChanged;
            hoverLabel.gameObject.SetActive(false);
            ShowHint(introText);
        }

        private void OnDestroy()
        {
            if (raycaster != null) raycaster.HoverChanged -= OnHoverChanged;
            if (optionsPanel != null) optionsPanel.Closed -= OnOptionsClosed;
            ShowHint(null);
        }

        private void Update()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;

            switch (state)
            {
                case State.Intro:
                    SetAlpha(hintText, 0.55f + 0.45f * Mathf.Sin(Time.time * 3f));
                    if (mouse.leftButton.wasPressedThisFrame) StartCoroutine(EnterMenu());
                    break;

                case State.Menu:
                    if (hoverLabel.gameObject.activeSelf)
                        hoverLabel.rectTransform.position = mouse.position.ReadValue() + labelOffset;
                    break;
            }
        }

        /// <summary>
        /// Asignado al On Click del portátil (prefab MainMenu_Room). No cambiar el nombre: lo referencia el prefab.
        /// </summary>
        public void StartGame()
        {
            if (state == State.Starting) return; // doble clic
            state = State.Starting;
            raycaster.enabled = false;
            hoverLabel.gameObject.SetActive(false);

            var boot = Bootstrapper.Instance;
            if (boot != null)
            {
                if (RunManager.HasSavedRun) AskContinue(boot);
                else if (!GameplaySettings.TutorialCompleted) StartTutorial(boot); // obligatorio la primera vez (se puede saltar)
                else StartNewRun(boot);
                return;
            }

            // Sin Boot (MainMenu abierto solo en el editor): no hay RunManager. La cinemática sí se reproduce,
            // para poder probarla desde esta escena; después se carga la escena de prueba o se vuelve al menú.
            if (cinematic != null) cinematic.Play(FinishWithoutBoot);
            else FinishWithoutBoot();
        }

        /// <summary>
        /// Expedición nueva: primero la cinemática de la puerta y, cuando acaba, la run. Si no hay cinemática
        /// asignada, o está activado «Reducir animaciones», la run empieza al momento.
        /// </summary>
        private void StartNewRun(Bootstrapper boot)
        {
            if (cinematic == null) { boot.StartRun(); return; }
            cinematic.Play(() =>
            {
                if (boot != null) boot.StartRun();
            });
        }

        /// <summary>La primera vez: el niño sale de la habitación (la misma cinemática) y empieza el tutorial.</summary>
        private void StartTutorial(Bootstrapper boot)
        {
            if (cinematic == null) { boot.StartTutorial(); return; }
            cinematic.Play(() =>
            {
                if (boot != null) boot.StartTutorial();
            });
        }

        private void FinishWithoutBoot()
        {
            if (!string.IsNullOrEmpty(fallbackScene))
            {
                SceneManager.LoadScene(fallbackScene);
                return;
            }

            Debug.LogWarning("[MainMenuController] Sin Boot no se puede empezar una run. Dale a Play desde Boot " +
                             "(o rellena Fallback Scene para cargar una escena de prueba).", this);
            if (cinematic != null) cinematic.ResetToMenu();
            StartCoroutine(EnterMenu());
        }

        /// <summary>
        /// Asignado al On Click del objeto «Opciones» de la habitación (lo enlaza Balatruc > Menú > Crear prefab de opciones).
        /// No cambiar el nombre: lo referencia la escena.
        /// </summary>
        public void OpenOptions()
        {
            if (state != State.Menu) return;
            state = State.Options;
            raycaster.enabled = false;
            hoverLabel.gameObject.SetActive(false);

            if (optionsPanel == null)
            {
                optionsPanel = optionsPanelPrefab != null ? Instantiate(optionsPanelPrefab) : OptionsPanel.CreateDefault();
                optionsPanel.Closed += OnOptionsClosed;
            }
            optionsPanel.Open();
        }

        private void OnOptionsClosed()
        {
            if (state == State.Options) StartCoroutine(EnterMenu());
        }

        /// <summary>
        /// Asignado al On Click del objeto «Crear mazo» de la habitación (MainMenu_Room).
        /// No cambiar el nombre: lo referencia la escena.
        /// </summary>
        public void OpenDeck()
        {
            if (state != State.Menu) return;
            state = State.Deck;
            raycaster.enabled = false;
            hoverLabel.gameObject.SetActive(false);

            DeckManagementLauncher.Launch(() =>
            {
                if (this != null && state == State.Deck) StartCoroutine(EnterMenu());
            });
        }

        /// <summary>
        /// Asignado al On Click de la persiana (shutter_lowpoly). Lo enlaza Balatruc > Menú > Montar créditos y salir.
        /// No cambiar el nombre: lo referencia la escena.
        /// </summary>
        public void OpenCredits()
        {
            if (state != State.Menu) return;
            state = State.Credits;
            raycaster.enabled = false;
            hoverLabel.gameObject.SetActive(false);
            CreditsPanel.Open(() =>
            {
                if (this != null && state == State.Credits) StartCoroutine(EnterMenu());
            });
        }

        /// <summary>
        /// Asignado al On Click de la cama (grupo Bed). Pregunta y cierra el juego (en el editor, sale de Play).
        /// Lo enlaza Balatruc > Menú > Montar créditos y salir. No cambiar el nombre: lo referencia la escena.
        /// </summary>
        public void QuitGame()
        {
            if (state != State.Menu) return;
            state = State.Quitting;
            raycaster.enabled = false;
            hoverLabel.gameObject.SetActive(false);

            bool quit = false;
            ConfirmDialog.Ask(quitPrompt.GetLocalizedString(), quitLabel.GetLocalizedString(), cancelLabel.GetLocalizedString(),
                onYes: () =>
                {
                    quit = true;
                    Bootstrapper.Quit();
                },
                onClosed: () =>
                {
                    if (!quit && this != null) StartCoroutine(EnterMenu());
                });
        }

        /// <summary>
        /// Muestra la caja de texto con los créditos y los nombres de los desarrolladores (rúbrica apartado b).
        /// </summary>
        public void ShowCredits()
        {
            ConfirmDialog.Show(
                "<b>Créditos</b>\n\n" +
                "Enrique Castrillo Casado\n" +
                "Steven José Silva Gómez\n" +
                "Daniel Carracedo Rodríguez\n" +
                "Ivan Crespo Gadea",
                "Cerrar"
            );
        }

        /// <summary>Hay partida guardada: continuar (0), nueva expedición (1) o cancelar (2, también Esc).</summary>
        private void AskContinue(Bootstrapper boot)
        {
            ConfirmDialog.Choose(continuePrompt.GetLocalizedString(),
                new[] { continueLabel.GetLocalizedString(), newRunLabel.GetLocalizedString(), cancelLabel.GetLocalizedString() },
                choice =>
                {
                    if (choice == 0 && boot.ContinueRun()) return;
                    if (choice == 0) { AskAfterBrokenSave(boot); return; }
                    if (choice == 1) { StartNewRun(boot); return; }
                    StartCoroutine(EnterMenu());
                },
                cancelIndex: 2);
        }

        // La partida no se puede cargar: se ofrece empezar otra (que la sustituye) sin borrarla antes.
        private void AskAfterBrokenSave(Bootstrapper boot)
        {
            ConfirmDialog.Choose(continueError.GetLocalizedString(),
                new[] { newRunLabel.GetLocalizedString(), cancelLabel.GetLocalizedString() },
                choice =>
                {
                    if (choice == 0) StartNewRun(boot);
                    else StartCoroutine(EnterMenu());
                },
                cancelIndex: 1);
        }

        // Espera un fotograma para que el mismo clic no seleccione ya un objeto.
        private IEnumerator EnterMenu()
        {
            state = State.Menu;
            ShowHint(menuText);
            SetAlpha(hintText, 1f);
            yield return null;
            raycaster.enabled = true;
        }

        private void OnHoverChanged(InteractableObject target)
        {
            if (state != State.Menu) return;
            hoverLabel.gameObject.SetActive(target != null);
            if (target != null) hoverLabel.text = target.DisplayName;
        }

        // Cambia el texto de la pista. StringChanged se dispara al suscribirse (si la tabla ya está cargada),
        // al terminar de cargar y al cambiar de idioma.
        private void ShowHint(LocalizedString text)
        {
            if (ReferenceEquals(text, shownHint)) return;
            if (shownHint != null) shownHint.StringChanged -= OnHintChanged;
            shownHint = text;
            if (shownHint != null && !shownHint.IsEmpty) shownHint.StringChanged += OnHintChanged;
        }

        private void OnHintChanged(string value)
        {
            if (hintText != null) hintText.text = value;
        }

        private static void SetAlpha(Text text, float alpha)
        {
            var color = text.color;
            color.a = alpha;
            text.color = color;
        }

        // ------------------------------------------------------------------ UI por defecto

        /// <summary>
        /// Crea o actualiza el Canvas del menú con los textos y los botones de Salir y Créditos.
        /// </summary>
        [ContextMenu("Crear UI del menú")]
        public void CreateUI()
        {
            var canvas = FindFirstObjectByType<Canvas>();
            var canvasGo = canvas != null ? canvas.gameObject : null;

            if (canvasGo == null)
            {
                canvasGo = new GameObject("MenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

                var scaler = canvasGo.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
            }
            else
            {
                if (!canvasGo.TryGetComponent<GraphicRaycaster>(out _))
                    canvasGo.AddComponent<GraphicRaycaster>();
            }

            if (hintText == null)
            {
                var tr = canvasGo.transform.Find("Hint");
                hintText = tr != null ? tr.GetComponent<Text>() :
                    CreateText(canvasGo.transform, "Hint", 48, new Vector2(0.5f, 0f), new Vector2(0f, 90f), TextAnchor.MiddleCenter);
            }

            if (hoverLabel == null)
            {
                var tr = canvasGo.transform.Find("HoverLabel");
                hoverLabel = tr != null ? tr.GetComponent<Text>() :
                    CreateText(canvasGo.transform, "HoverLabel", 34, new Vector2(0f, 1f), Vector2.zero, TextAnchor.UpperLeft);
            }

            // Botón Salir en la esquina inferior izquierda
            if (quitButton == null)
            {
                var tr = canvasGo.transform.Find("QuitButton");
                quitButton = tr != null ? tr.GetComponent<Button>() :
                    CreateButton(canvasGo.transform, "QuitButton", "Salir", new Vector2(0f, 0f), new Vector2(140f, 55f), new Vector2(180f, 60f));
            }

            // Botón Créditos en la esquina inferior derecha
            if (creditsButton == null)
            {
                var tr = canvasGo.transform.Find("CreditsButton");
                creditsButton = tr != null ? tr.GetComponent<Button>() :
                    CreateButton(canvasGo.transform, "CreditsButton", "Créditos", new Vector2(1f, 0f), new Vector2(-140f, 55f), new Vector2(180f, 60f));
            }

#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                UnityEditor.EditorUtility.SetDirty(this);
            }
#endif
        }

        private static Button CreateButton(Transform parent, string name, string label, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
            go.transform.SetParent(parent, false);

            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            var img = go.GetComponent<Image>();
            img.color = new Color32(0xFB, 0xEB, 0xC9, 0xFF); // Crema

            var outline = go.GetComponent<Outline>();
            outline.effectColor = new Color32(0x03, 0x20, 0x27, 0xFF); // Tinta
            outline.effectDistance = new Vector2(2f, -2f);

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.highlightedColor = new Color(1f, 0.98f, 0.92f, 1f);
            colors.pressedColor = new Color(0.85f, 0.78f, 0.65f, 1f);
            colors.selectedColor = Color.white;
            btn.colors = colors;

            var text = CreateText(go.transform, "Label", 28, new Vector2(0.5f, 0.5f), Vector2.zero, TextAnchor.MiddleCenter, size);
            text.text = label;
            text.fontStyle = FontStyle.Bold;
            text.color = new Color32(0x03, 0x20, 0x27, 0xFF);
            return btn;
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            new GameObject("EventSystem (temporal)", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        private static Text CreateText(Transform parent, string name, int size, Vector2 anchor, Vector2 position, TextAnchor alignment, Vector2? sizeDelta = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Outline));
            go.transform.SetParent(parent, false);

            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = sizeDelta ?? new Vector2(1200f, 80f);

            var text = go.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.alignment = alignment;
            text.color = Color.white;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;

            var outline = go.GetComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.7f);
            outline.effectDistance = new Vector2(2f, -2f);
            return text;
        }
    }
}
