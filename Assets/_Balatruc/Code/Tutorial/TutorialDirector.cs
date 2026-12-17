using System.Collections;
using Balatruc.Core.Map;
using Balatruc.Map;
using Balatruc.Presentation.Hud;
using Balatruc.Run;
using CraftCards;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Localization;

namespace Balatruc.Tutorial
{
    /// <summary>
    /// Guion del tutorial, «El sueño del Truc» (GDD 6.1 y 7.2). Vive en la escena Tutorial, junto a MapBuilder.
    ///
    /// El piso es fijo (TutorialLayout) y lo monta MapBuilder como cualquier otro, así que funciona en los dos modos
    /// de mapa: sala a sala y salas y pasillos (el de las opciones). Este componente solo pone el guion encima:
    ///   · Empieza la run del tutorial al cargar la escena (antes de que MapBuilder construya).
    ///   · Puertas hacia delante cerradas hasta resolver la sala (la luz de la puerta aparece al abrirse).
    ///     Sueño: leer la carta · Primer duelo: ganarlo (en la sala o en el pasillo) · Corona: elegir Rey ·
    ///     Práctica: que Trufa se una y ganar el duelo → despertar.
    ///   · Avisos cortos por sala y por pasillo (TutorialHintView).
    ///   · Saltar (primer aviso y menú de pausa) y terminar: marca el tutorial como hecho y empieza la expedición.
    /// Nada de lo conseguido aquí pasa a la run real (GDD 6.1).
    /// </summary>
    public sealed class TutorialDirector : MonoBehaviour
    {
        public static TutorialDirector Instance { get; private set; }

        [SerializeField] private MapBuilder builder;

        [Tooltip("Solo editor y builds de desarrollo: P cambia de modo de mapa y repite el tutorial.")]
        [SerializeField] private bool debugKeys = true;

        [Header("Textos (tabla UI)")]
        [SerializeField] private LocalizedString intro = new LocalizedString("UI", "tutorial.intro");
        [SerializeField] private LocalizedString startLabel = new LocalizedString("UI", "tutorial.intro.start");
        [SerializeField] private LocalizedString skipLabel = new LocalizedString("UI", "tutorial.skip");
        [SerializeField] private LocalizedString skipConfirm = new LocalizedString("UI", "tutorial.skip.confirm");
        [SerializeField] private LocalizedString cancelLabel = new LocalizedString("UI", "ui.cancel");
        [SerializeField] private LocalizedString hintMove = new LocalizedString("UI", "tutorial.hint.move");
        [SerializeField] private LocalizedString hintDoor = new LocalizedString("UI", "tutorial.hint.door");
        [SerializeField] private LocalizedString hintDuelRoom = new LocalizedString("UI", "tutorial.hint.duel.room");
        [SerializeField] private LocalizedString hintDuelCorridor = new LocalizedString("UI", "tutorial.hint.duel.corridor");
        [SerializeField] private LocalizedString hintCorridor = new LocalizedString("UI", "tutorial.hint.corridor");
        [SerializeField] private LocalizedString hintDuelWon = new LocalizedString("UI", "tutorial.duel.won");
        [SerializeField] private LocalizedString hintCrown = new LocalizedString("UI", "tutorial.hint.crown");
        [SerializeField] private LocalizedString hintPractice = new LocalizedString("UI", "tutorial.hint.practice");
        [SerializeField] private LocalizedString hintPracticeDuel = new LocalizedString("UI", "tutorial.hint.practice.duel");
        [SerializeField] private LocalizedString wakeTitle = new LocalizedString("UI", "tutorial.wake.title");
        [SerializeField] private LocalizedString wakeLetter = new LocalizedString("UI", "tutorial.wake.letter");
        [SerializeField] private LocalizedString wakeStart = new LocalizedString("UI", "tutorial.wake.start");

        /// <summary>Rey elegido en la corona, o null. Se juega con él el último duelo; solo vive en el tutorial.</summary>
        public CardData ChosenKing { get; private set; }

        /// <summary>Trufa se ha unido (CompanionPickup).</summary>
        public bool HasCompanion { get; private set; }

        public bool IsFinishing { get; private set; }

        private TutorialHintView hint;
        private bool introShown;
        private bool subscribed;

        private RoomNavigator Rooms => builder != null ? builder.RoomNavigator : null;
        private CorridorNavigator Corridors => builder != null ? builder.CorridorNavigator : null;
        private FloorMap Map => builder != null ? builder.Map : null;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            if (builder == null) builder = FindFirstObjectByType<MapBuilder>();

            EnsureEventSystem();
            var run = EnsureRunManager();
            run.StartTutorial(TutorialLayout.Build()); // antes de MapBuilder.Start, que construye desde RunState
            // Suscrito ya en Awake: el orden de los Start no está garantizado y MapBuilder.Start entra en la primera sala.
            Subscribe(true);
        }

        private void Start()
        {
            hint = TutorialHintView.Create();
            PauseMenu.TutorialSkip = AskSkip; // «Saltar tutorial» del menú de pausa
            StartCoroutine(ShowIntro());
        }

        private void OnDestroy()
        {
            Subscribe(false);
            if (PauseMenu.TutorialSkip == (System.Action)AskSkip) PauseMenu.TutorialSkip = null;
            if (hint != null) Destroy(hint.gameObject);
            if (Instance == this) Instance = null;
        }

        private void Subscribe(bool on)
        {
            if (on == subscribed) return;
            subscribed = on;
            if (on)
            {
                if (Rooms != null) Rooms.RoomEntered += OnRoomEntered;
                if (Corridors != null) Corridors.CorridorEntered += OnCorridorEntered;
                DuelEvents.Won += OnDuelWon;
            }
            else
            {
                if (Rooms != null) Rooms.RoomEntered -= OnRoomEntered;
                if (Corridors != null) Corridors.CorridorEntered -= OnCorridorEntered;
                DuelEvents.Won -= OnDuelWon;
            }
        }

        private void Update()
        {
            if (!debugKeys || !(Application.isEditor || Debug.isDebugBuild)) return;
            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.pKey.wasPressedThisFrame || ConfirmDialog.IsOpen || UiLayers.OptionsOpen || IsFinishing || Balatruc.Deck.DeckManagementLauncher.IsActive || Balatruc.Rewards.RewardSceneLauncher.IsActive) return;

            GameplaySettings.MapLayout = GameplaySettings.MapLayout == MapLayoutMode.RoomToRoom
                ? MapLayoutMode.RoomCorridorRoom
                : MapLayoutMode.RoomToRoom;
            Debug.Log($"[TutorialDirector] Modo {GameplaySettings.MapLayout}: el tutorial empieza otra vez.", this);
            Restart();
        }

        /// <summary>Empieza el tutorial otra vez (mismo piso, modo de las opciones). MapBuilder lo reconstruye con fundido.</summary>
        public void Restart()
        {
            ChosenKing = null;
            HasCompanion = false;
            if (RunManager.Instance != null) RunManager.Instance.StartTutorial(TutorialLayout.Build());
        }

        // ------------------------------------------------------------------ Guion

        private IEnumerator ShowIntro()
        {
            // MapBuilder construye y coloca al jugador en su Start: se espera a que esté.
            while (builder != null && (builder.Map == null || Rooms == null || Rooms.Current == null)) yield return null;
            yield return null;
            ApplyGates(); // por si la primera sala se activó antes de suscribirse (escena sin navegador asignado)
            if (introShown) yield break;
            introShown = true;

            var player = Player();
            TutorialDialog.Choose(player, intro.GetLocalizedString(),
                new[] { startLabel.GetLocalizedString(), skipLabel.GetLocalizedString() },
                choice =>
                {
                    if (choice == 1) AskSkip();
                    else ShowRoomHint(Rooms.Current.Node);
                },
                cancelIndex: 0);
        }

        private void OnRoomEntered(RoomNode node)
        {
            ApplyGates();
            if (introShown && !ConfirmDialog.IsOpen) ShowRoomHint(node);
        }

        private void OnCorridorEntered(CorridorNode node)
        {
            Show(CorridorPlanner.HasPendingDuel(node) ? hintDuelCorridor : hintCorridor);
        }

        private void OnDuelWon(int roomId)
        {
            if (roomId == TutorialLayout.PracticeId)
            {
                WakeUp();
                return;
            }
            // Guion del tutorial: ganar el duelo resuelve la sala a la que lleva (el pasillo de duelo solo despeja el
            // pasillo), y así se abre su puerta hacia delante.
            if (Map != null && roomId >= 0 && roomId < Map.rooms.Count) Map.Get(roomId).resolved = true;
            ApplyGates();
            Show(hintDuelWon);
        }

        /// <summary>Una sala queda resuelta (carta leída, Rey elegido...): se abre su puerta hacia delante.</summary>
        public void ResolveRoom(int roomId)
        {
            if (Map == null || roomId < 0 || roomId >= Map.rooms.Count) return;
            Map.Get(roomId).resolved = true;
            ApplyGates();
            Show(hintDoor);
        }

        public void ChooseKing(CardData king) => ChosenKing = king;

        public void JoinCompanion()
        {
            HasCompanion = true;
            Show(hintPracticeDuel);
        }

        private void ShowRoomHint(RoomNode node)
        {
            if (node == null) return;
            switch (node.id)
            {
                case TutorialLayout.DreamId:
                    Show(node.resolved ? hintDoor : hintMove);
                    break;
                case TutorialLayout.FirstDuelId:
                    Show(node.resolved ? hintDoor : hintDuelRoom);
                    break;
                case TutorialLayout.CrownId:
                    Show(node.resolved ? hintDoor : hintCrown);
                    break;
                case TutorialLayout.PracticeId:
                    Show(HasCompanion ? hintPracticeDuel : hintPractice);
                    break;
            }
        }

        /// <summary>
        /// Puertas de la sala actual hacia salas posteriores (id mayor): abiertas solo si la sala está resuelta.
        /// Las de vuelta siempre abiertas. Una puerta cerrada no tiene luz y su collider frena como una pared.
        /// </summary>
        private void ApplyGates()
        {
            var room = Rooms != null ? Rooms.Current : null;
            if (room == null || room.Node == null || Map == null) return;

            foreach (var direction in DirectionExtensions.All)
            {
                if (!Map.TryGetNeighbor(room.Node.id, direction, out int neighbor)) continue;
                var door = room.Door(direction);
                if (door == null) continue;
                bool forward = neighbor > room.Node.id;
                door.Configure(!forward || room.Node.resolved ? DoorState.Open : DoorState.Wall);
            }
        }

        private void Show(LocalizedString text)
        {
            if (hint == null || text == null || text.IsEmpty) return;
            hint.Show(text.GetLocalizedString());
        }

        // ------------------------------------------------------------------ Saltar y terminar

        /// <summary>Saltar el tutorial con confirmación (primer aviso y menú de pausa).</summary>
        public void AskSkip()
        {
            if (IsFinishing) return;
            TutorialDialog.Choose(Player(), skipConfirm.GetLocalizedString(),
                new[] { skipLabel.GetLocalizedString(), cancelLabel.GetLocalizedString() },
                choice =>
                {
                    if (choice == 0) Finish();
                    else if (Rooms != null && Rooms.Current != null) ShowRoomHint(Rooms.Current.Node);
                },
                cancelIndex: 1);
        }

        private void WakeUp()
        {
            if (IsFinishing) return;
            if (hint != null) hint.Hide();
            var player = Player();
            if (player != null) player.LockControls(true);
            TutorialWakeView.Play(wakeTitle.GetLocalizedString(), wakeLetter.GetLocalizedString(), wakeStart.GetLocalizedString(), Finish);
        }

        /// <summary>Marca el tutorial como hecho y pasa a la expedición real (o lo repite si no hay Boot).</summary>
        private void Finish()
        {
            if (IsFinishing) return;
            IsFinishing = true;
            GameplaySettings.TutorialCompleted = true;

            var boot = Bootstrapper.Instance;
            if (boot != null)
            {
                boot.FinishTutorial();
                return;
            }

            // Escena Tutorial abierta sola en el editor: no hay menú ni mapa a los que ir; se repite.
            Debug.Log("[TutorialDirector] Tutorial terminado. Sin Boot no hay expedición: se repite el tutorial.", this);
            foreach (var wake in FindObjectsByType<TutorialWakeView>(FindObjectsSortMode.None)) Destroy(wake.gameObject);
            var player = Player();
            if (player != null && player.ControlsLocked) player.LockControls(false);
            IsFinishing = false;
            introShown = false;
            Restart();
            StartCoroutine(ShowIntro());
        }

        // ------------------------------------------------------------------ Arranque

        private PlayerInteractor Player()
        {
            var root = Rooms != null ? Rooms.Player : null;
            return root != null ? root.GetComponent<PlayerInteractor>() : FindFirstObjectByType<PlayerInteractor>();
        }

        /// <summary>RunManager de Boot o, con la escena abierta sola, uno propio sin guardado (como MapDebugTool).</summary>
        private RunManager EnsureRunManager()
        {
            if (RunManager.Instance != null) return RunManager.Instance;
            var run = new GameObject("RunManager (tutorial)").AddComponent<RunManager>();
            run.SavingEnabled = false;
            return run;
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null || FindFirstObjectByType<EventSystem>() != null) return;
            new GameObject("EventSystem (tutorial)", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        /// <summary>Lo usan las herramientas de editor.</summary>
        public void SetUp(MapBuilder mapBuilder) => builder = mapBuilder;
    }
}
