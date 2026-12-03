using System.Linq;
using Balatruc.Core.Map;
using Balatruc.Presentation.Hud;
using Balatruc.Run;
using UnityEngine;
using UnityEngine.Localization;

namespace Balatruc.Map
{
    /// <summary>
    /// Salida del piso (va en el contenido de las salas Exit y Boss).
    /// Exit: baja al siguiente piso, sin vuelta atrás; si quedan salas sin visitar, pide confirmación (GDD 7.1).
    /// Boss: de momento solo avisa; el duelo contra el jefe llegará con la mesa de Truc.
    /// Todos los textos salen de la tabla de localización UI.
    /// </summary>
    public sealed class FloorExit : Interactable
    {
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

        private bool IsBoss => Room != null && Room.Node != null && Room.Node.type == RoomType.Boss;

        public override LocalizedString Prompt => IsBoss ? bossPrompt : exitPrompt;

        public override void Interact(PlayerInteractor player)
        {
            if (IsBoss)
            {
                player.LockControls(true);
                ConfirmDialog.Show(bossPending.GetLocalizedString(), okLabel.GetLocalizedString(),
                                   onClosed: () => player.LockControls(false));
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

        // Las salas secretas sin descubrir no cuentan: avisar de ellas las delataría.
        private int PendingRooms()
        {
            var map = Builder != null ? Builder.Map : null;
            return map == null ? 0 : map.rooms.Count(r => !r.visited && !r.secret);
        }

        private static void Descend()
        {
            var run = RunManager.Instance;
            if (run == null) { Debug.LogWarning("[FloorExit] No hay run en marcha (RunManager)."); return; }
            if (!run.GoToNextFloor()) Debug.LogWarning("[FloorExit] Ya es el último piso.");
        }
    }
}
