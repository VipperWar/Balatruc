using System;
using System.Collections.Generic;
using System.Linq;
using Balatruc.Combat;
using Balatruc.Core.AI;
using Balatruc.Core.Map;
using Balatruc.Data;
using Balatruc.Presentation.Hud;
using Balatruc.Run;
using CraftCards;
using UnityEngine;
using UnityEngine.Localization;

namespace Balatruc.Map
{
    /// <summary>
    /// Salida del piso (va en el contenido de las salas Exit y Boss).
    /// Exit: baja al siguiente piso, sin vuelta atrás; si quedan salas sin visitar, pide confirmación (GDD 7.1).
    /// Boss: lanza la escena <c>PartidaCartas</c> con los mazos y reyes configurados (o la baraja española por defecto)
    /// y, al acabar la partida, vuelve a la mazmorra con el resultado de Victoria o Derrota.
    /// Todos los textos salen de la tabla de localización UI.
    /// En la sala del jefe es también el encuentro actual de los objetos (IDuelEncounter): el jefe no se puede pasar
    /// sin jugar, pero sí se le puede guardar una ventaja de salida. El duelo se lanza con RunDuel.
    /// </summary>
    public sealed class FloorExit : Interactable, IDuelEncounter
    {
        [Header("Mazos y Reyes del Jefe (Opcional: vacío = Baraja Española)")]
        [Tooltip("Mazo y reyes del jugador para el duelo contra el jefe. Si se deja vacío, se usa la baraja española.")]
        [SerializeField] private ParticipantDeckConfig mazoJugador = new ParticipantDeckConfig();

        [Tooltip("Mazo y reyes del jefe rival. Si se deja vacío, se usa la baraja española.")]
        [SerializeField] private ParticipantDeckConfig mazoRival = new ParticipantDeckConfig();

        [Header("Dificultad de la IA del Jefe")]
        [Tooltip("Si está activo, usa la dificultad fija indicada abajo en lugar de escalar según el piso.")]
        [SerializeField] private bool forzarDificultadJefe;
        [SerializeField] private NpcDifficulty dificultadJefeForzada = NpcDifficulty.Master;

        [Header("Textos (tabla UI)")]
        [SerializeField] private LocalizedString exitPrompt = new LocalizedString("UI", "map.exit.prompt");
        [SerializeField] private LocalizedString bossPrompt = new LocalizedString("UI", "map.boss.prompt");
        [SerializeField] private LocalizedString bossPending = new LocalizedString("UI", "map.boss.pending");
        [Tooltip("Una sala sin visitar.")]
        [SerializeField] private LocalizedString pendingOne = new LocalizedString("UI", "map.exit.pending.one");
        [Tooltip("Varias salas sin visitar. {0} = cuántas.")]
        [SerializeField] private LocalizedString pendingMany = new LocalizedString("UI", "map.exit.pending.many");
        [SerializeField] private LocalizedString confirmLabel = new LocalizedString("UI", "map.exit.confirm");
        [SerializeField] private LocalizedString stayLabel = new LocalizedString("UI", "map.exit.stay");
        [SerializeField] private LocalizedString okLabel = new LocalizedString("UI", "ui.dialog.ok");

        private bool busy;
        private bool IsBoss => Room != null && Room.Node != null && Room.Node.type == RoomType.Boss;
        private bool BossResolved => IsBoss && Room.Node.resolved;

        public ParticipantDeckConfig MazoJugador => mazoJugador;
        public ParticipantDeckConfig MazoRival => mazoRival;

        public override LocalizedString Prompt => (IsBoss && !BossResolved) ? bossPrompt : exitPrompt;
        public override bool CanInteract => !busy && !PartidaCartasLauncher.IsActive && (!IsBoss || !BossResolved);

        // Room lo pone MapBuilder después de crear el contenido, así que se apunta siempre y IsPending dice si cuenta.
        private void OnEnable()
        {
            if (!PartidaCartasLauncher.IsActive)
            {
                busy = false;
            }
            DuelEncounters.Enter(this);
        }

        private void OnDisable() => DuelEncounters.Leave(this);

        // ------------------------------------------------------------------ IDuelEncounter

        public DuelKind Kind => DuelKind.Boss;
        public bool IsPending => IsBoss && !BossResolved;
        public bool CanBeSkipped => false; // el jefe no huye
        public void Skip() { }

        private string EncounterKey => RunDuel.RoomKey(Room != null && Room.Node != null ? Room.Node.id : -1);

        public void AddStartScore(int player, int rival)
        {
            if (!IsPending || RunManager.Instance == null) return;
            RunManager.Instance.AddDuelBoon(EncounterKey, player, rival);
        }

        public override void Interact(PlayerInteractor player)
        {
            if (busy || PartidaCartasLauncher.IsActive) return;

            if (IsBoss)
            {
                if (BossResolved) return;

                busy = true;
                if (player != null) player.LockControls(true);

                try
                {
                    RunDuel.Launch(
                        DuelKind.Boss,
                        EncounterKey,
                        mazoJugador,
                        mazoRival,
                        victoria =>
                        {
                            busy = false;
                            if (player != null) player.LockControls(false);

                            int roomId = Room != null && Room.Node != null ? Room.Node.id : -1;
                            if (victoria)
                            {
                                if (Room != null && Room.Node != null)
                                {
                                    Room.Node.resolved = true;
                                }
                                if (RunManager.Instance != null) RunManager.Instance.Save();
                                DuelEncounters.Leave(this);
                                if (roomId >= 0) DuelEvents.RaiseWon(roomId);
                            }
                            else
                            {
                                if (roomId >= 0) DuelEvents.RaiseLost(roomId);
                            }
                        },
                        ResolverPersonalidadJefe(),
                        recompensaVictoria: DuelCardRewards.For(DuelKind.Boss, EncounterKey));
                }
                catch (Exception e)
                {
                    Debug.LogException(e, this);
                    busy = false;
                    if (player != null) player.LockControls(false);
                }
                return;
            }

            int pending = PendingRooms();
            if (pending == 0)
            {
                Descend();
                return;
            }

            player.LockControls(true);
            string message = pending == 1 ? pendingOne.GetLocalizedString() : pendingMany.GetLocalizedString(pending);
            ConfirmDialog.Ask(message, confirmLabel.GetLocalizedString(), stayLabel.GetLocalizedString(),
                              onYes: Descend, onClosed: () => player.LockControls(false));
        }

        /// <summary>Permite configurar por código los mazos y reyes del jugador y del jefe rival.</summary>
        public void SetDecks(
            IEnumerable<CardData> cartasJugador,
            IEnumerable<CardData> reyesJugador,
            IEnumerable<CardData> cartasRival,
            IEnumerable<CardData> reyesRival)
        {
            mazoJugador = new ParticipantDeckConfig(cartasJugador, reyesJugador);
            mazoRival = new ParticipantDeckConfig(cartasRival, reyesRival);
        }

        private NpcPersonality ResolverPersonalidadJefe()
        {
            if (forzarDificultadJefe)
            {
                return NpcPersonality.ForDifficulty(dificultadJefeForzada);
            }

            int floorIndex = RunManager.Instance != null && RunManager.Instance.State != null
                ? RunManager.Instance.State.floorIndex
                : 0;
            return NpcPersonality.ForProgression(floorIndex, isBoss: true);
        }

        // Las salas secretas sin descubrir no cuentan: avisar de ellas las delataría.
        private int PendingRooms()
        {
            var map = Builder != null ? Builder.Map : null;
            return map == null ? 0 : map.rooms.Count(r => !r.visited && !r.Concealed);
        }

        private static void Descend()
        {
            var run = RunManager.Instance;
            if (run == null) { Debug.LogWarning("[FloorExit] No hay run en marcha (RunManager)."); return; }
            if (!run.GoToNextFloor()) Debug.LogWarning("[FloorExit] Ya es el último piso.");
        }
    }
}
