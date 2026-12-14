using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// KING_SELECCION_ESPANOLA: Selección Española · La Roja (Rey pasivo).
    /// Sube 1 nivel (+10) y suma +1 punto al valor de Envit de todas tus cartas de Deportes en la mano.
    /// </summary>
    public sealed class SeleccionEspanolaModifier : CardModifierBase
    {
        public const string CardId = "KING_SELECCION_ESPANOLA";
        public const int DeportesPowerBonus = TrucPowerTable.PowerPerLevel;
        public const int DeportesEnvitBonus = 1;

        public SeleccionEspanolaModifier() : base(
            CardId,
            "Selección Española · La Roja",
            "Rey pasivo: todas tus cartas de Deportes suben 1 nivel y suman +1 a su valor de Envit.")
        {
        }

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrucContext context, int currentPower)
        {
            if (self != null && self.Family == CardFamily.Deportes)
            {
                return currentPower + DeportesPowerBonus;
            }

            return currentPower;
        }
    }
}
