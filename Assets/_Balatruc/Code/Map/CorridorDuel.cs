using System;
using System.Collections.Generic;
using Balatruc.Combat;
using Balatruc.Core.AI;
using Balatruc.Core.Map;
using Balatruc.Presentation.Hud;
using Balatruc.Run;
using CraftCards;
using UnityEngine;
using UnityEngine.Localization;

namespace Balatruc.Map
{
    /// <summary>
    /// Duelo de pasillo (contenido de CorridorCatalog). El duelo pertenece a la SALA de combate a la que lleva el pasillo:
    /// se activa si la sala hacia la que avanza el jugador es de combate y no está resuelta (CorridorPlanner.DuelRoom),
    /// así que en un pasillo entre dos salas de combate el duelo depende del sentido. Se juega en el primer pasillo
    /// que se cruce hacia esa sala; al ganarlo se resuelve la sala (RoomNode.resolved) y los demás pasillos quedan libres.
    ///
    /// No empieza solo: su trigger es el radio de interacción y el duelo arranca cuando el jugador, delante de la barrera,
    /// pulsa Interact (E) con el aviso «Retar al rival». Entonces bloquea al jugador y lanza la escena
    /// <c>PartidaCartas</c> pasándole los mazos (y reyes) del jugador y del rival (o usando la baraja española si no se
    /// especifican). Al acabar la partida se vuelve a la mazmorra y se aplica el resultado de Victoria o Derrota.
    /// </summary>
    public sealed class CorridorDuel : Interactable
    {
        [Tooltip("Collider sólido que impide cruzar el pasillo mientras el duelo no está resuelto.")]
        [SerializeField] private GameObject barrier;

        [Tooltip("Rival (marcador visual). Se coloca del lado por el que llega el jugador y se oculta al ganar.")]
        [SerializeField] private GameObject rival;

        [Header("Mazos y Reyes de la Partida (Opcional: vacío = Baraja Española)")]
        [Tooltip("Mazo y reyes del jugador para este duelo. Si se deja vacío, se usa la baraja española.")]
        [SerializeField] private ParticipantDeckConfig mazoJugador = new ParticipantDeckConfig();

        [Tooltip("Mazo y reyes del rival para este duelo. Si se deja vacío, se usa la baraja española.")]
        [SerializeField] private ParticipantDeckConfig mazoRival = new ParticipantDeckConfig();

        [Header("Dificultad de la IA")]
        [Tooltip("Si está activo, usa la dificultad fija indicada abajo en lugar de escalar por piso y combates resueltos.")]
        [SerializeField] private bool forzarDificultad;
        [SerializeField] private NpcDifficulty dificultadForzada = NpcDifficulty.Standard;

        [Header("Textos (tabla UI)")]
        [Tooltip("Aviso al acercarse al rival (sin la tecla).")]
        [SerializeField] private LocalizedString duelPrompt = new LocalizedString("UI", "map.corridor.duel.prompt");
        [SerializeField] private LocalizedString pendingMessage = new LocalizedString("UI", "map.corridor.duel.pending");
        [SerializeField] private LocalizedString winLabel = new LocalizedString("UI", "map.corridor.duel.win");

        [Header("Derrota (opcional; vacío = solo se puede ganar, como hasta ahora)")]
        [Tooltip("Botón de perder. Si tiene texto, el diálogo ofrece ganar o perder (tutorial: la derrota se repite sin penalización).")]
        [SerializeField] private LocalizedString loseLabel = new LocalizedString();
        [Tooltip("Mensaje tras perder. El jugador vuelve a la entrada del pasillo y puede intentarlo otra vez.")]
        [SerializeField] private LocalizedString lostMessage = new LocalizedString();
        [SerializeField] private LocalizedString okLabel = new LocalizedString("UI", "ui.dialog.ok");

        private CorridorController corridor;
        private FloorMap map;
        private bool busy;
        private float rivalOffset = float.NaN;

        public ParticipantDeckConfig MazoJugador => mazoJugador;
        public ParticipantDeckConfig MazoRival => mazoRival;

        /// <summary>Sala que se disputa ahora mismo (según el sentido de entrada), o -1 si no hay duelo.</summary>
        public int DuelRoomId =>
            corridor != null && map != null && corridor.EnteredFromRoomId >= 0
                ? CorridorPlanner.DuelRoom(map, corridor.Node, corridor.EnteredFromRoomId)
                : -1;

        public override LocalizedString Prompt => duelPrompt;

        /// <summary>Solo con un duelo pendiente en este sentido y sin otra partida en marcha.</summary>
        public override bool CanInteract => !busy && !PartidaCartasLauncher.IsActive && DuelRoomId >= 0;

        internal void Bind(CorridorController owner, FloorMap floor)
        {
            corridor = owner;
            map = floor;
            Refresh();
        }

        private void OnEnable()
        {
            if (!PartidaCartasLauncher.IsActive)
            {
                busy = false;
            }
            Refresh();
        }

        private void Refresh()
        {
            bool active = DuelRoomId >= 0;
            if (barrier) barrier.SetActive(active);
            if (rival)
            {
                rival.SetActive(active);
                // El rival espera del lado del jugador, delante de la barrera.
                if (float.IsNaN(rivalOffset)) rivalOffset = Mathf.Abs(rival.transform.localPosition.x);
                var p = rival.transform.localPosition;
                p.x = corridor != null && corridor.EnteredFromStart ? -rivalOffset : rivalOffset;
                rival.transform.localPosition = p;
            }
        }

        public override void Interact(PlayerInteractor player)
        {
            if (busy || PartidaCartasLauncher.IsActive || player == null) return;
            int roomId = DuelRoomId;
            if (roomId < 0) return;

            busy = true;
            player.LockControls(true);
            try
            {
                PartidaCartasLauncher.Launch(
                    mazoJugador,
                    mazoRival,
                    victoria =>
                    {
                        if (victoria)
                        {
                            Resolve(roomId);
                            if (player != null) player.LockControls(false);
                            busy = false;
                        }
                        else
                        {
                            Lose(roomId, player);
                        }
                    },
                    ResolverPersonalidadRival());
            }
            catch (Exception e)
            {
                // Que un fallo al lanzar la partida no deje al jugador congelado.
                Debug.LogException(e, this);
                player.LockControls(false);
                busy = false;
            }
        }

        /// <summary>Permite configurar por código los mazos y reyes del jugador y del rival para este duelo.</summary>
        public void SetDecks(
            IEnumerable<CardData> cartasJugador,
            IEnumerable<CardData> reyesJugador,
            IEnumerable<CardData> cartasRival,
            IEnumerable<CardData> reyesRival)
        {
            mazoJugador = new ParticipantDeckConfig(cartasJugador, reyesJugador);
            mazoRival = new ParticipantDeckConfig(cartasRival, reyesRival);
        }

        private NpcPersonality ResolverPersonalidadRival()
        {
            if (forzarDificultad)
            {
                return NpcPersonality.ForDifficulty(dificultadForzada);
            }

            var runState = RunManager.Instance != null ? RunManager.Instance.State : null;
            if (runState != null && runState.tutorial)
            {
                return NpcPersonality.Novice;
            }

            int floorIndex = runState != null ? runState.floorIndex : 0;
            int resolvedCombats = 0;
            if (map != null && map.rooms != null)
            {
                for (int i = 0; i < map.rooms.Count; i++)
                {
                    var room = map.rooms[i];
                    if (room != null && room.type == RoomType.Combat && room.resolved)
                        resolvedCombats++;
                }
            }

            return NpcPersonality.ForProgression(floorIndex, isBoss: false, resolvedCombats);
        }

        private void Resolve(int roomId)
        {
            if (map != null) map.Get(roomId).resolved = true;
            if (corridor != null && corridor.Node != null) corridor.Node.resolved = true; // informativo: aquí se jugó
            Refresh();
            if (Balatruc.Run.RunManager.Instance != null) Balatruc.Run.RunManager.Instance.Save(); // autoguardado tras el duelo
            DuelEvents.RaiseWon(roomId);
        }

        /// <summary>Derrota repetible: el jugador vuelve a la entrada del pasillo y el duelo sigue pendiente.</summary>
        private void Lose(int roomId, PlayerInteractor player)
        {
            DuelEvents.RaiseLost(roomId);

            void ReturnToCorridorEntrance()
            {
                if (player != null)
                {
                    if (corridor != null && corridor.EnteredFromRoomId >= 0)
                        PlayerTeleport.Move(player.transform, corridor.SpawnAt(corridor.EndFor(corridor.EnteredFromRoomId)).position,
                                            player.transform.rotation);
                    player.LockControls(false);
                }
                busy = false;
            }

            if (lostMessage != null && !lostMessage.IsEmpty)
            {
                ConfirmDialog.Show(lostMessage.GetLocalizedString(), okLabel.GetLocalizedString(), onClosed: ReturnToCorridorEntrance);
            }
            else
            {
                ReturnToCorridorEntrance();
            }
        }

        /// <summary>Lo usan las herramientas de editor al montar el contenido.</summary>
        public void SetUp(GameObject blockingBarrier, GameObject rivalVisual)
        {
            barrier = blockingBarrier;
            rival = rivalVisual;
        }

        /// <summary>Lo usan las herramientas de editor: textos propios (tutorial) y derrota repetible.</summary>
        public void SetTexts(LocalizedString pending, LocalizedString win, LocalizedString lose, LocalizedString lost)
        {
            pendingMessage = pending;
            winLabel = win;
            loseLabel = lose ?? new LocalizedString();
            lostMessage = lost ?? new LocalizedString();
        }
    }
}
