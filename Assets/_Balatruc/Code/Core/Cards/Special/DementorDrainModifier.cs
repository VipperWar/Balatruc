using System;
using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// MON_DEMENTOR_DRAIN: Dementor · Drenar la esperanza.
    /// Si se juega en la 1.ª baza, resta -2 al total de Envit rival (mínimo 0) a cambio de reducir
    /// la fuerza del Dementor en -10 (-1 escalón). Si se juega en bazas posteriores, no tiene efecto.
    /// </summary>
    public sealed class DementorDrainModifier : CardModifierBase
    {
        public const string CardId = "MON_DEMENTOR_DRAIN";
        public const int EnvitDrain = 2;
        public const int SelfPowerCost = 10;

        public DementorDrainModifier() : base(
            CardId,
            "Dementor · Drenar la esperanza",
            "Si se juega en la 1.ª baza, resta 2 puntos al Envit del rival (mínimo 0) y baja 1 nivel. En bazas siguientes no tiene efecto.")
        {
            IsDrainActivated = false;
        }

        public bool IsDrainActivated { get; set; }
        public bool HasAppliedPendingDelta { get; private set; }

        public void ActivateBeforeEnvit(int selfSide, TrucContext context)
        {
            IsDrainActivated = true;
            if (context != null && !HasAppliedPendingDelta)
            {
                HasAppliedPendingDelta = true;
                int opponentSide = 1 - selfSide;
                context.AddPendingEnvitDelta(opponentSide, -EnvitDrain);
            }
        }

        public override void BeforeTrucComparison(CardModel self, CardModel opponentCard, int selfSide, TrucContext context)
        {
            if (context != null && context.CurrentTrucIndex == 0 && !HasAppliedPendingDelta)
            {
                ActivateBeforeEnvit(selfSide, context);
            }
        }

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrucContext context, int currentPower)
        {
            bool appliesInTrick1 = context != null ? context.CurrentTrucIndex == 0 : IsDrainActivated;
            if (appliesInTrick1)
            {
                return Math.Max(0, currentPower - SelfPowerCost);
            }

            return currentPower;
        }

        public override int ModifyEnvitPoints(CardModel self, int selfSide, TrucContext context, int currentPoints)
        {
            // Al evaluarse sobre el envit del rival, drena -2 (mínimo 0) solo si el Dementor se activó
            if (IsDrainActivated)
            {
                return Math.Max(0, currentPoints - EnvitDrain);
            }

            return currentPoints;
        }
    }
}
