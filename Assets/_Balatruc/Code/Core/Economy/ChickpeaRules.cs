using System;
using Balatruc.Core.Map;

namespace Balatruc.Core.Economy
{
    /// <summary>
    /// Garbanzos de la bolsa de expedición (GDD 9.5) que ganan los duelos, según el tipo de rival.
    /// Serializable para ajustarlo en el inspector de RunManager.
    /// </summary>
    [Serializable]
    public struct DuelRewardTable
    {
        /// <summary>GDD 9.5: «tras ganar se añaden 15 o más garbanzos a la bolsa de expedición».</summary>
        public static readonly DuelRewardTable Default = new DuelRewardTable { normal = 15, guardian = 20, boss = 25 };

        public int normal;
        public int guardian;
        public int boss;

        /// <summary>Garbanzos por ganar un duelo de ese tipo (nunca negativos).</summary>
        public int For(DuelKind kind)
        {
            int amount = kind switch
            {
                DuelKind.Guardian => guardian,
                DuelKind.Boss => boss,
                _ => normal
            };
            return Math.Max(0, amount);
        }
    }

    /// <summary>Cuentas de la bolsa que no dependen de Unity, para poder probarlas.</summary>
    public static class ChickpeaRules
    {
        /// <summary>
        /// Interés de la bolsa: 1 garbanzo por cada <paramref name="perChickpeas"/> que haya, hasta
        /// <paramref name="max"/>. 0 con la bolsa vacía o con parámetros que no tengan sentido.
        /// </summary>
        public static int Interest(int bag, int perChickpeas, int max)
        {
            if (bag <= 0 || perChickpeas <= 0 || max <= 0) return 0;
            return Math.Min(bag / perChickpeas, max);
        }
    }
}
