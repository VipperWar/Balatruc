using System;
using Balatruc.Core.Map;
using UnityEngine;

namespace Balatruc.Data
{
    /// <summary>
    /// Asusta al rival del duelo que hay junto al jugador (Ristra de petardos, IItemContext.CurrentEncounter):
    ///   · Rival normal (fuera del tutorial): huye y se pasa sin jugar. Sin recompensa ni carga del activo.
    ///   · Guardián o jefe: no huye, pero el duelo empieza con <see cref="guardianHeadStart"/> tantos a favor.
    /// Sin un duelo al lado, o con un rival que no se puede pasar (tutorial), no se puede usar y no gasta la carga.
    /// </summary>
    [Serializable, TypeLabel("Asustar al rival del pasillo")]
    public sealed class ScareCorridorRivalEffect : IItemEffect, IItemUseCondition
    {
        [Tooltip("Tantos con los que empieza el jugador si el rival es el guardián o el jefe, que no huyen.")]
        [Min(0)] public int guardianHeadStart = 3;

        public bool CanApply(IItemContext context)
        {
            var encounter = context.CurrentEncounter;
            if (encounter == null) return false;
            return encounter.CanBeSkipped || (encounter.Kind.IsGuardianOrBoss() && guardianHeadStart > 0);
        }

        public void Apply(IItemContext context)
        {
            var encounter = context.CurrentEncounter;
            if (encounter == null) return;

            if (encounter.CanBeSkipped)
            {
                ItemLog.Effect("Petardos", this, $"el rival ({encounter.Kind}) huye y el duelo se pasa sin jugar, sin premio.");
                encounter.Skip();
            }
            else if (encounter.Kind.IsGuardianOrBoss() && guardianHeadStart > 0)
            {
                ItemLog.Effect("Petardos", this, $"el {encounter.Kind} no huye: su duelo empieza {guardianHeadStart}–0 a tu favor.");
                encounter.AddStartScore(guardianHeadStart, 0);
            }
        }
    }
}
