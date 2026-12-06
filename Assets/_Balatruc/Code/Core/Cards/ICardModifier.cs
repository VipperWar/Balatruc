using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards
{
    /// <summary>
    /// Contrato de las mejoras y efectos especiales de carta según el apartado 9.3 del GDD.
    /// </summary>
    public interface ICardModifier
    {
        string Id { get; }
        string Name { get; }
        string Description { get; }

        /// <summary>
        /// Permite modificar el poder efectivo de la carta en la baza antes de la comparación.
        /// </summary>
        int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, int currentPower);

        /// <summary>
        /// Permite modificar la puntuación de Envit aportada o ajustada por esta carta o Rey.
        /// </summary>
        int ModifyEnvitPoints(CardModel self, int selfSide, TrickContext context, int currentPoints);

        /// <summary>
        /// Hook invocado justo antes de comparar cartas (ej. inversión de comparación como UNO Reverse).
        /// </summary>
        void BeforeTrickComparison(CardModel self, CardModel opponentCard, int selfSide, TrickContext context);

        /// <summary>
        /// Hook invocado tras resolver la baza (ej. explosión de Creeper, resta de Caparazón azul, lanzamiento de moneda).
        /// </summary>
        void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result);
    }
}
