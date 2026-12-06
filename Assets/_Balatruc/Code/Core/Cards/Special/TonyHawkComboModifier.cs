using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// KING_TONY_HAWK: Rey pasivo. Registra las familias de tus cartas jugadas.
    /// Si juegas 3 cartas seguidas de familias distintas entre sí, la tercera gana +10 de fuerza (+1 escalón) y la cadena se reinicia.
    /// </summary>
    public sealed class TonyHawkComboModifier : CardModifierBase
    {
        public const string CardId = "KING_TONY_HAWK";
        public const int ComboBonus = 10;

        public TonyHawkComboModifier() : base(
            CardId,
            "Tony Hawk · Cadena de trucos",
            "Rey pasivo: si juegas tres cartas seguidas de familias distintas entre sí, la tercera gana +10 de fuerza y reinicia la cadena.")
        {
        }

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, int currentPower)
        {
            if (context != null && self != null)
            {
                int count = context.RecordFamilyForStreak(selfSide, self.Family);
                if (count >= 3)
                {
                    context.ResetFamilyStreak(selfSide);
                    return currentPower + ComboBonus;
                }
            }

            return currentPower;
        }
    }
}
