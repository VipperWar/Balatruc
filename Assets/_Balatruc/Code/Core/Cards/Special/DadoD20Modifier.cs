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

        private int _preRolledValue;

        public bool UseSafeBonus { get; set; }
        public int LastRoll { get; private set; }

        /// <summary>
        /// Realiza la tirada de d20 (1..20) por adelantado para mostrar el resultado al jugador;
        /// la siguiente invocación a <see cref="ModifyPower"/> consumirá exactamente este valor.
        /// </summary>
        public int RollNow(Random rng = null)
        {
            var source = rng ?? new Random();
            int roll = source.Next(20) + 1;
            _preRolledValue = roll;
            LastRoll = roll;
            return roll;
        }

        public static string FormatRollSummary(int roll)
        {
            if (roll <= 5) return $"Ha salido un {roll} — Pifia (-1 nivel)";
            if (roll <= 15) return $"Ha salido un {roll} — Éxito (+1 nivel)";
            return $"Ha salido un {roll} — ¡CRÍTICO! (+3 niveles)";
        }

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrucContext context, int currentPower)
        {
            if (UseSafeBonus)
            {
                _preRolledValue = 0;
                LastRoll = 0;
                return currentPower + 10;
            }

            int roll;
            if (_preRolledValue > 0)
            {
                roll = _preRolledValue;
                _preRolledValue = 0;
            }
            else
            {
                var rng = context?.Rng ?? new Random();
                roll = rng.Next(20) + 1; // 1..20
            }
            LastRoll = roll;

            if (roll <= 5) return Math.Max(0, currentPower - 10);
            if (roll <= 15) return currentPower + 10;
            return currentPower + 30;
        }

        public override void OnTrucResolved(CardModel self, CardModel opponentCard, int selfSide, TrucContext context, ref TrucResult result)
        {
            if (UseSafeBonus)
            {
                result = new TrucResult(result.Winner, result.IsTie, "Dado D20: opción segura elegida (+1 nivel).");
            }
            else if (LastRoll > 0)
            {
                string outcome = LastRoll <= 5 ? "pifia (-1 nivel)" : (LastRoll <= 15 ? "éxito (+1 nivel)" : "¡CRÍTICO (+3 niveles)!");
                result = new TrucResult(result.Winner, result.IsTie, $"Dado D20 sacó un {LastRoll}: {outcome}");
            }
        }
    }
}
