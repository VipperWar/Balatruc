using System;
using Balatruc.Core.Map;
using Balatruc.Presentation.Hud;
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
    /// PROVISIONAL hasta tener la mesa de Truc: al entrar en su trigger, bloquea al jugador y abre un diálogo;
    /// al cerrarlo, el duelo cuenta como ganado y desaparecen el rival y la barrera que cortaba el paso.
    /// </summary>
    public sealed class CorridorDuel : MonoBehaviour
    {
        [Tooltip("Collider sólido que impide cruzar el pasillo mientras el duelo no está resuelto.")]
        [SerializeField] private GameObject barrier;

        [Tooltip("Rival (marcador visual). Se coloca del lado por el que llega el jugador y se oculta al ganar.")]
        [SerializeField] private GameObject rival;

        [Header("Textos (tabla UI)")]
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

        /// <summary>Sala que se disputa ahora mismo (según el sentido de entrada), o -1 si no hay duelo.</summary>
        public int DuelRoomId =>
            corridor != null && map != null && corridor.EnteredFromRoomId >= 0
                ? CorridorPlanner.DuelRoom(map, corridor.Node, corridor.EnteredFromRoomId)
                : -1;

        internal void Bind(CorridorController owner, FloorMap floor)
        {
            corridor = owner;
            map = floor;
            Refresh();
        }

        private void OnEnable()
        {
            busy = false;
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

        private void OnTriggerEnter(Collider other)
        {
            if (busy) return;
            int roomId = DuelRoomId;
            if (roomId < 0) return;
            var player = other.GetComponentInParent<PlayerInteractor>();
            if (player == null) return;

            busy = true;
            player.LockControls(true);
            try
            {
                if (loseLabel == null || loseLabel.IsEmpty)
                {
                    ConfirmDialog.Show(pendingMessage.GetLocalizedString(), winLabel.GetLocalizedString(), onClosed: () =>
                    {
                        Resolve(roomId);
                        player.LockControls(false);
                        busy = false;
                    });
                }
                else
                {
                    // Esc (cancelar) cuenta como perder: nunca se gana sin elegirlo.
                    ConfirmDialog.Choose(pendingMessage.GetLocalizedString(),
                        new[] { winLabel.GetLocalizedString(), loseLabel.GetLocalizedString() },
                        choice =>
                        {
                            if (choice == 0)
                            {
                                Resolve(roomId);
                                player.LockControls(false);
                                busy = false;
                            }
                            else Lose(roomId, player);
                        },
                        cancelIndex: 1);
                }
            }
            catch (Exception e)
            {
                // Que un fallo del diálogo no deje al jugador congelado.
                Debug.LogException(e, this);
                player.LockControls(false);
                busy = false;
            }
        }

        // Aquí se conectará el resultado del duelo de Truc (y la derrota, que termina la run).
        private void Resolve(int roomId)
        {
            map.Get(roomId).resolved = true;
            if (corridor != null && corridor.Node != null) corridor.Node.resolved = true; // informativo: aquí se jugó
            Refresh();
            if (Balatruc.Run.RunManager.Instance != null) Balatruc.Run.RunManager.Instance.Save(); // autoguardado tras el duelo
            DuelEvents.RaiseWon(roomId);
        }

        /// <summary>Derrota repetible: mensaje, el jugador vuelve a la entrada del pasillo y el duelo sigue pendiente.</summary>
        private void Lose(int roomId, PlayerInteractor player)
        {
            DuelEvents.RaiseLost(roomId);
            ConfirmDialog.Show(lostMessage.GetLocalizedString(), okLabel.GetLocalizedString(), onClosed: () =>
            {
                if (corridor != null && corridor.EnteredFromRoomId >= 0)
                    PlayerTeleport.Move(player.transform, corridor.SpawnAt(corridor.EndFor(corridor.EnteredFromRoomId)).position,
                                        player.transform.rotation);
                player.LockControls(false);
                busy = false;
            });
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
