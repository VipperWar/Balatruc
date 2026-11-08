using System;
using Balatruc.Map;
using Balatruc.Presentation.Hud;
using UnityEngine;

namespace Balatruc.Tutorial
{
    /// <summary>
    /// Diálogos del tutorial sobre ConfirmDialog: bloquean al jugador mientras están abiertos y lo sueltan siempre,
    /// también si el diálogo falla (que un error no deje al jugador congelado).
    /// </summary>
    internal static class TutorialDialog
    {
        public static void Say(PlayerInteractor player, string message, string ok, Action after = null)
        {
            Lock(player, true);
            try
            {
                ConfirmDialog.Show(message, ok, onClosed: () =>
                {
                    Lock(player, false);
                    after?.Invoke();
                });
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Lock(player, false);
            }
        }

        public static void Choose(PlayerInteractor player, string message, string[] options, Action<int> chosen, int cancelIndex)
        {
            Lock(player, true);
            try
            {
                ConfirmDialog.Choose(message, options, index =>
                {
                    Lock(player, false);
                    chosen?.Invoke(index);
                }, cancelIndex);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Lock(player, false);
            }
        }

        private static void Lock(PlayerInteractor player, bool locked)
        {
            if (player != null) player.LockControls(locked);
        }
    }
}
