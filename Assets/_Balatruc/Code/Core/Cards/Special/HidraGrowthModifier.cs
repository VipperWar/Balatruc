using System;
using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// MON_HIDRA_GROWTH: Hidra · Dos cabezas más.
    /// Cada vez que Hidra pierde una baza, gana permanentemente +10 de fuerza (+1 escalón) para el resto del duelo,
    /// hasta un máximo de +20 (+2 escalones).
    /// </summary>
    public sealed class HidraGrowthModifier : CardModifierBase
    {
        public const string CardId = "MON_HIDRA_GROWTH";
        public const int BonusPerDefeat = 10;
        public const int MaxStacks = 2;

        public HidraGrowthModifier() : base(
            CardId,
            "Hidra · Dos cabezas más",
            "Cada vez que Hidra pierde una baza, gana permanentemente +10 de fuerza para el resto del duelo (máximo +20).")
        {
        }

        public int DefeatStacks { get; private set; }

        public void ResetForNewDuel() => DefeatStacks = 0;

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, int currentPower)
        {
            return currentPower + (DefeatStacks * BonusPerDefeat);
        }

        public override void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
            if (!result.IsTie && result.Winner == (1 - selfSide) && DefeatStacks < MaxStacks)
            {
                DefeatStacks = Math.Min(MaxStacks, DefeatStacks + 1);
                result = new TrickResult(result.Winner, result.IsTie, $"Hidra: ¡crecen dos cabezas más! (+{DefeatStacks * BonusPerDefeat} fuerza permanente en este duelo).");
            }
        }
    }
}
