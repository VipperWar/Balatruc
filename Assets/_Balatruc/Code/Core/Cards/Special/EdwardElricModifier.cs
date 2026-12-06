using System;
using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    public enum EquivalentExchangeMode
    {
        None = 0,
        BoostEnvitReducePower = 1,
        BoostPowerReduceEnvit = 2
    }

    /// <summary>
    /// TGC_EDWARD_ELRIC: Edward Elric · Intercambio equivalente.
    /// Antes del envit puedes elegir: +2 al Envit y -10 de fuerza; o -2 al Envit y +10 de fuerza durante esta mano.
    /// </summary>
    public sealed class EdwardElricModifier : CardModifierBase
    {
        public const string CardId = "TGC_EDWARD_ELRIC";
        public const int EnvitDelta = 2;
        public const int PowerDelta = 10;

        public EdwardElricModifier() : base(
            CardId,
            "Edward Elric · Intercambio equivalente",
            "Antes del envit elige: +2 de Envit a cambio de -10 de fuerza, o +10 de fuerza a cambio de -2 de Envit esta mano.")
        {
            Mode = EquivalentExchangeMode.BoostPowerReduceEnvit;
        }

        public EquivalentExchangeMode Mode { get; set; }

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, int currentPower)
        {
            if (Mode == EquivalentExchangeMode.BoostPowerReduceEnvit)
            {
                return currentPower + PowerDelta;
            }
            if (Mode == EquivalentExchangeMode.BoostEnvitReducePower)
            {
                return Math.Max(0, currentPower - PowerDelta);
            }
            return currentPower;
        }

        public override int ModifyEnvitPoints(CardModel self, int selfSide, TrickContext context, int currentPoints)
        {
            if (Mode == EquivalentExchangeMode.BoostEnvitReducePower)
            {
                return currentPoints + EnvitDelta;
            }
            if (Mode == EquivalentExchangeMode.BoostPowerReduceEnvit)
            {
                return Math.Max(0, currentPoints - EnvitDelta);
            }
            return currentPoints;
        }
    }
}
