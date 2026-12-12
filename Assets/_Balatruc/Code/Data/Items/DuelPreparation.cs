using Balatruc.Core.Map;
using UnityEngine;

namespace Balatruc.Data
{
    /// <summary>
    /// Lo que se puede ajustar de un duelo de la expedición antes de que empiece: de momento, los tantos con los que
    /// empieza cada lado (Ristra de petardos contra el guardián o el jefe, pasivos tipo «empiezas 1–0»...).
    /// La rellena RunDuel con las ventajas guardadas del encuentro y los efectos que escuchan DuelStarting.
    /// </summary>
    public sealed class DuelPreparation
    {
        public DuelPreparation(DuelKind kind, int targetScore = 15)
        {
            Kind = kind;
            TargetScore = Mathf.Max(1, targetScore);
        }

        public DuelKind Kind { get; }

        /// <summary>Tantos para ganar el duelo.</summary>
        public int TargetScore { get; }

        /// <summary>Tantos del jugador al empezar (nunca llegan a TargetScore: el duelo se juega).</summary>
        public int PlayerStartScore { get; private set; }

        /// <summary>Tantos del rival al empezar (nunca llegan a TargetScore).</summary>
        public int RivalStartScore { get; private set; }

        /// <summary>Suma tantos de salida. Se queda como mucho a uno de ganar, para que el duelo se juegue.</summary>
        public void AddStartScore(int player, int rival)
        {
            PlayerStartScore = Mathf.Clamp(PlayerStartScore + player, 0, TargetScore - 1);
            RivalStartScore = Mathf.Clamp(RivalStartScore + rival, 0, TargetScore - 1);
        }
    }
}
