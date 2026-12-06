using System;
using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// JM_DADO_D20: Dado de veinte caras · Tirada decisiva.
    /// Al jugar elige +10 seguro o lanza un d20 (1-20):
    /// 1-5: -10 de fuerza | 6-15: +10 de fuerza | 16-20: +30 de fuerza (crítico).
    /// </summary>
    public sealed class DadoD20Modifier : CardModifierBase
    {
        public const string CardId = "JM_DADO_D20";

        public DadoD20Modifier() : base(
            CardId,
            "Dado de veinte caras · Tirada decisiva",
            "Al jugar elige +10 seguro o lanza un d20: 1-5 (-10 fuerza), 6-15 (+10 fuerza) o 16-20 (+30 fuerza crítica).")
        {
            UseSafeBonus = false;
        }

        public bool UseSafeBonus { get; set; }
        public int LastRoll { get; private set; }

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, int currentPower)
        {
            if (UseSafeBonus)
            {
                LastRoll = 0;
                return currentPower + 10;
            }

            var rng = context?.Rng ?? new Random();
            int roll = rng.Next(20) + 1; // 1..20
            LastRoll = roll;

            if (roll <= 5) return Math.Max(0, currentPower - 10);
            if (roll <= 15) return currentPower + 10;
            return currentPower + 30;
        }

        public override void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
            if (UseSafeBonus)
            {
                result = new TrickResult(result.Winner, result.IsTie, "Dado D20: opción segura elegida (+10 fuerza).");
            }
            else if (LastRoll > 0)
            {
                string outcome = LastRoll <= 5 ? "pifia (-10)" : (LastRoll <= 15 ? "éxito (+10)" : "¡CRÍTICO (+30)!");
                result = new TrickResult(result.Winner, result.IsTie, $"Dado D20 sacó un {LastRoll}: {outcome}");
            }
        }
    }
}
