using System;
using Balatruc.Data;
using Balatruc.Presentation.Hud;
using Balatruc.Rewards;
using Balatruc.Run;
using UnityEngine.Localization;

namespace Balatruc.Map
{
    /// <summary>
    /// Dar un objeto, una carta o un sobre al jugador desde el juego (tienda, cofre, evento, teclas de prueba).
    /// Un sobre (BoosterPackDefinition) se abre en la escena Recompensa y sus cartas van a la colección.
    /// Si es un activable y ya lleva otro, antes pregunta (ConfirmDialog): al cambiarlo, el anterior se pierde
    /// en esta expedición y ya no vuelve a salir en las pools (RunInventory). Si no acepta, no se lo queda.
    /// </summary>
    public static class ItemPickup
    {
        private static readonly LocalizedString SwapMessage = new LocalizedString("UI", "hud.item.swap");
        private static readonly LocalizedString SwapYes = new LocalizedString("UI", "hud.item.swap.yes");
        private static readonly LocalizedString Cancel = new LocalizedString("UI", "ui.cancel");

        /// <param name="player">Si se pasa, sus controles se bloquean mientras se pregunta.</param>
        /// <param name="onDone">true si se lo ha quedado.</param>
        public static void Offer(LootDefinition loot, PlayerInteractor player = null, Action<bool> onDone = null)
        {
            var run = RunManager.Instance;
            if (run == null || run.State == null || loot == null)
            {
                onDone?.Invoke(false);
                return;
            }

            if (loot is BoosterPackDefinition pack)
            {
                if (player != null) player.LockControls(true);
                BoosterPackOpener.Open(pack, seed: null, opened =>
                {
                    if (player != null) player.LockControls(false);
                    onDone?.Invoke(opened);
                });
                return;
            }

            var inventory = run.Items;
            var replaced = inventory.WouldReplace(loot);
            if (replaced == null)
            {
                // Fuera del ?.Invoke: con onDone null, «onDone?.Invoke(Give(...))» no llegaba a llamar a Give.
                bool given = inventory.Give(loot);
                onDone?.Invoke(given);
                return;
            }

            if (player != null) player.LockControls(true);
            bool accepted = false;
            ConfirmDialog.Ask(
                SwapMessage.GetLocalizedString(replaced.DisplayName, loot.DisplayName),
                SwapYes.GetLocalizedString(),
                Cancel.GetLocalizedString(),
                onYes: () => accepted = inventory.Give(loot),
                onClosed: () =>
                {
                    if (player != null) player.LockControls(false);
                    onDone?.Invoke(accepted);
                });
        }
    }
}
