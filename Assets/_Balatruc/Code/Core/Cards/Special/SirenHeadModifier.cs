using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// KING_SIREN_HEAD: Frecuencia Terrorífica (Rey Pasivo). Incrementa la fuerza de todas las cartas de la familia Criaturas/Monstruos en +8.
    /// </summary>
    public sealed class SirenHeadModifier : CardModifierBase
    {
        public const string CardId = "KING_SIREN_HEAD";
        public const int BonusPower = 8;

        public SirenHeadModifier() : base(
            CardId,
            "Siren Head · Frecuencia Terrorífica",
            "Rey Pasivo: Otorga un bono de +8 de fuerza a las cartas de la familia Criaturas.")
        {
        }

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, int currentPower)
        {
            if (self != null && self.Family == CardFamily.Criaturas)
            {
                return currentPower + BonusPower;
            }

            return currentPower;
        }
    }
}
