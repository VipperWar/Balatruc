using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// KING_ARCEUS_MULTITYPE: Rey pasivo. En el Envit, todas tus cartas se consideran del mismo palo (puntuando siempre como trío: 20 + dos mayores).
    /// </summary>
    public sealed class ArceusMultitypeModifier : CardModifierBase
    {
        public const string CardId = "KING_ARCEUS_MULTITYPE";

        public ArceusMultitypeModifier() : base(
            CardId,
            "Arceus · Multitipo",
            "Rey pasivo: en el Envit, todas tus cartas se consideran del mismo palo divino.")
        {
        }
    }
}
