using System;
using UnityEngine;

namespace Balatruc.Data
{
    /// <summary>
    /// Cambiar el palo de una carta (Rotulador permanente): el jugador elige una carta de su mazo y le cambia el palo
    /// durante la expedición. Ayuda a montar el envit.
    /// TODO: falta la funcionalidad; de momento solo avisa en la consola.
    /// </summary>
    [Serializable, TypeLabel("Cambiar el palo de una carta del mazo")]
    public sealed class RecolorDeckCardEffect : IItemEffect
    {
        public void Apply(IItemContext context) =>
            Debug.Log("[Objetos] Cambiar el palo de una carta del mazo: aún sin funcionalidad.");
    }
}
