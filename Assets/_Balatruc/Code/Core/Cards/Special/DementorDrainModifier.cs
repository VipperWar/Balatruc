using System;
using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// MON_DEMENTOR_DRAIN: Dementor · Drenar la esperanza.
    /// Si se activa antes del envit, resta -2 al total de envit rival (mínimo 0) a cambio de reducir
    /// la fuerza del Dementor en -10 (-1 escalón) durante esta mano.
    /// </summary>
    public sealed class DementorDrainModifier : CardModifierBase
    {
        public const string CardId = "MON_DEMENTOR_DRAIN";
        public const int EnvitDrain = 2;
        public const int SelfPowerCost = 10;

        public DementorDrainModifier() : base(
            CardId,
            "Dementor · Drenar la esperanza",
            "Antes del envit, puedes revelar al Dementor: resta 2 al envit del rival (mínimo 0) a cambio de -10 de fuerza propia esta mano.")
        {
            IsDrainActivated = true;
        }

        public bool IsDrainActivated { get; set; }

        public void ActivateBeforeEnvit(int selfSide, TrickContext context)
        {
            IsDrainActivated = true;
            if (context != null)
            {
                int opponentSide = 1 - selfSide;
                context.AddPendingEnvitDelta(opponentSide, -EnvitDrain);
            }
        }

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, int currentPower)
        {
            if (IsDrainActivated)
            {
                return Math.Max(0, currentPower - SelfPowerCost);
            }

            return currentPower;
        }

        public override int ModifyEnvitPoints(CardModel self, int selfSide, TrickContext context, int currentPoints)
        {
            // Al evaluarse sobre el envit del rival, drena -2 (mínimo 0)
            if (IsDrainActivated)
            {
                return Math.Max(0, currentPoints - EnvitDrain);
            }

            return currentPoints;
        }
    }
}
