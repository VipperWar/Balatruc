using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// KING_BALATRO_COMBO: Balatro · Multiplicador de Combos (Rey pasivo).
    /// Si 2 o más efectos afectan a una carta (sin contar a Balatro), suma +1 nivel (+10)
    /// por cada efecto a partir del segundo: 2 efectos -> +1, 3 efectos -> +2, etc.
    /// </summary>
    public sealed class BalatroComboModifier : CardModifierBase
    {
        public const string CardId = "KING_BALATRO_COMBO";
        public const int BonusPerExtraEffect = TrucPowerTable.PowerPerLevel;
        public const int MinEffectsToTrigger = 2;

        public BalatroComboModifier() : base(
            CardId,
            "Balatro · Multiplicador de Combos",
            "Rey pasivo: si 2 o más efectos afectan a tu carta (sin contar a Balatro), sube 1 nivel por cada efecto a partir del segundo (2 efectos: +1, 3 efectos: +2, etc.).")
        {
        }

        public static int CalculateBonus(int activeEffectsCount)
        {
            return activeEffectsCount >= MinEffectsToTrigger
                ? (activeEffectsCount - 1) * BonusPerExtraEffect
                : 0;
        }
    }
}
