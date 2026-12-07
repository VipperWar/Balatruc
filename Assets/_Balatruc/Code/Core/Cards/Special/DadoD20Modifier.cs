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
            "Al jugarlo elige subir 1 nivel seguro o lanza un d20: 1-5 baja 1 nivel, 6-15 sube 1 nivel y 16-20 sube 3 niveles.")
        {
            UseSafeBonus = false;
        }

        public bool UseSafeBonus { get; set; }
        public int LastRoll { get; private set; }

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrucContext context, int currentPower)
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

        public override void OnTrucResolved(CardModel self, CardModel opponentCard, int selfSide, TrucContext context, ref TrucResult result)
        {
            if (UseSafeBonus)
            {
                result = new TrucResult(result.Winner, result.IsTie, "Dado D20: opción segura elegida (+10 fuerza).");
            }
            else if (LastRoll > 0)
            {
                string outcome = LastRoll <= 5 ? "pifia (-10)" : (LastRoll <= 15 ? "éxito (+10)" : "¡CRÍTICO (+30)!");
                result = new TrucResult(result.Winner, result.IsTie, $"Dado D20 sacó un {LastRoll}: {outcome}");
            }
        }
    }
}
