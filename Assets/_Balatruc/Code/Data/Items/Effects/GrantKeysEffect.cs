using System;
using UnityEngine;

namespace Balatruc.Data
{
    /// <summary>
    /// Suma (o quita) llaves de la expedición (Llave), como las llaves de The Binding of Isaac: cada una abrirá una
    /// cerradura (puerta o cofre) y se gastará. Todavía no hay cerraduras: de momento solo se cuentan.
    /// </summary>
    [Serializable, TypeLabel("Dar llaves")]
    public sealed class GrantKeysEffect : IItemEffect
    {
        [Tooltip("Llaves que se suman. Negativo = se quitan (nunca bajan de 0).")]
        public int amount = 1;

        public void Apply(IItemContext context) => context.AddKeys(amount);
    }
}
