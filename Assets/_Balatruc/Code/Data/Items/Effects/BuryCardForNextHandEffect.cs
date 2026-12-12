using System;
using UnityEngine;

namespace Balatruc.Data
{
    /// <summary>
    /// Enterrar una carta (Trufa): guarda una carta de la mano y la devuelve en la mano siguiente, en lugar de una
    /// de las tres repartidas. Es la única forma de guardarse una carta, porque el mazo se baraja tras cada mano.
    /// TODO: falta la funcionalidad; de momento solo avisa en la consola.
    /// </summary>
    [Serializable, TypeLabel("Enterrar una carta para la mano siguiente")]
    public sealed class BuryCardForNextHandEffect : IItemEffect
    {
        public void Apply(IItemContext context) =>
            Debug.Log("[Objetos] Enterrar una carta para la mano siguiente: aún sin funcionalidad.");
    }
}
