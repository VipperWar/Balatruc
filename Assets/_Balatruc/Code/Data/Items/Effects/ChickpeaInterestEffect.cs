using System;
using Balatruc.Core.Economy;
using UnityEngine;

namespace Balatruc.Data
{
    /// <summary>
    /// Interés de la hucha (Hucha de cerdito): al salir de cada piso (RunEventKind.FloorLeft), +1 garbanzo por cada
    /// <see cref="perChickpeas"/> de la bolsa, hasta <see cref="maxPerFloor"/> (ChickpeaRules.Interest).
    /// Pensado para un pasivo: al conseguirlo no hace nada; actúa mientras se lleva.
    /// </summary>
    [Serializable, TypeLabel("Interés de la hucha al cambiar de piso")]
    public sealed class ChickpeaInterestEffect : IItemEffect, IItemTriggeredEffect
    {
        [Tooltip("Garbanzos de la bolsa por cada garbanzo de interés.")]
        [Min(1)] public int perChickpeas = 5;

        [Tooltip("Máximo de garbanzos de interés por piso.")]
        [Min(0)] public int maxPerFloor = 10;

        /// <summary>Al conseguirlo no pasa nada: el interés se cobra al salir de cada piso.</summary>
        public void Apply(IItemContext context) { }

        public void OnRunEvent(IItemContext context, RunEvent runEvent)
        {
            if (runEvent.Kind != RunEventKind.FloorLeft) return;
            int interest = ChickpeaRules.Interest(context.Chickpeas, perChickpeas, maxPerFloor);
            ItemLog.Effect("Hucha de cerdito", this, interest > 0
                ? $"+{interest} de interés por {context.Chickpeas} en la bolsa (1 cada {perChickpeas}, máx. {maxPerFloor})."
                : $"sin interés: {context.Chickpeas} en la bolsa (hace falta {perChickpeas}).");
            if (interest > 0) context.AddChickpeas(interest);
        }
    }
}
