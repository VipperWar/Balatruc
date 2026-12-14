using System;

namespace Balatruc.Data
{
    /// <summary>
    /// Cambiar el palo de una carta (Rotulador permanente): al conseguirlo se abre la gestión de mazo, el jugador elige
    /// una carta de su mazo y un palo, y la carta cuenta con ese palo para el envit hasta el final de la expedición. En las
    /// bazas sigue siendo la misma carta (su fuerza no cambia). Si sale sin elegir, se pierde.
    /// </summary>
    [Serializable, TypeLabel("Cambiar el palo de una carta del mazo")]
    public sealed class RecolorDeckCardEffect : IItemEffect
    {
        public void Apply(IItemContext context) => context.ChooseDeckCardToPaint();
    }
}
