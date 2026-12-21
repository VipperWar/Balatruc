using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// MON_CAMALEON_MIMIC: Camaleón · El color adecuado.
    /// Antes del envit puede revelar otra carta de tu mano y copiar su palo durante la mano para completar envit.
    /// </summary>
    public sealed class CamaleonSuitModifier : CardModifierBase
    {
        public const string CardId = "MON_CAMALEON_MIMIC";
        public const int SuitMatchEnvitBonus = 2;

        public CamaleonSuitModifier() : base(
            CardId,
            "Camaleón · El color adecuado",
            "Antes del envit copia el palo de otra carta de tu mano y suma +2 puntos al Envit.")
        {
        }

        public Suit? CopiedSuit { get; private set; }

        public void CopySuitFrom(CardModel allyCard)
        {
            if (allyCard != null && allyCard.HasSuit)
            {
                CopiedSuit = allyCard.EnvitSuit;
            }
        }

        public void ClearCopiedSuit() => CopiedSuit = null;

        public override int ModifyEnvitPoints(CardModel self, int selfSide, TrucContext context, int currentPoints)
        {
            if (CopiedSuit.HasValue)
            {
                return currentPoints + SuitMatchEnvitBonus;
            }

            return currentPoints;
        }
    }
}
