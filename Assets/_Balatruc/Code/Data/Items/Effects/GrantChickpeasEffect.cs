using System;
using UnityEngine;

namespace Balatruc.Data
{
    /// <summary>Suma (o quita) garbanzos de la bolsa de la run.</summary>
    [Serializable, TypeLabel("Dar garbanzos")]
    public sealed class GrantChickpeasEffect : IItemEffect
    {
        [Tooltip("Garbanzos que se suman a la bolsa. Negativo = se quitan.")]
        public int amount = 5;

        public void Apply(IItemContext context) => context.AddChickpeas(amount);
    }
}
