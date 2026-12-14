using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// KING_ROJO_MONSTRUOS: Rojo · Entrenador Maestro (Rey pasivo).
    /// Sube 3 niveles (+30) a tus cartas de Criaturas cuando se enfrentan a otra carta de Criaturas.
    /// </summary>
    public sealed class RojoMonstruosModifier : CardModifierBase
    {
        public const string CardId = "KING_ROJO_MONSTRUOS";
        public const int VsCriaturasBonus = 3 * TrucPowerTable.PowerPerLevel;

        public RojoMonstruosModifier() : base(
            CardId,
            "Rojo · Entrenador Maestro",
            "Rey pasivo: tus cartas de Criaturas suben 3 niveles cuando se enfrentan a otra carta de Criaturas.")
        {
        }

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrucContext context, int currentPower)
        {
            if (self != null && self.Family == CardFamily.Criaturas &&
                opponentCard != null && opponentCard.Family == CardFamily.Criaturas)
            {
                return currentPower + VsCriaturasBonus;
            }

            return currentPower;
        }
    }
}
