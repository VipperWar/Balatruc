using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// MON_QUETZALCOATL_RENEWAL: En la última baza o si vas perdiendo puntos en la partida, gana +20 de fuerza y +3 de Envit.
    /// </summary>
    public sealed class QuetzalcoatlRenewalModifier : CardModifierBase
    {
        public const string CardId = "MON_QUETZALCOATL_RENEWAL";
        public const int BonusPower = 20;
        public const int BonusEnvit = 3;

        public QuetzalcoatlRenewalModifier() : base(
            CardId,
            "Quetzalcóatl · Serpiente Emplumada",
            "Renacimiento Divino: En la tercera baza o si vas perdiendo en el marcador, obtiene +20 de fuerza y +3 puntos al Envit.")
        {
        }

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, int currentPower)
        {
            if (context != null && (context.CurrentTrickIndex >= 2 || context.IsSideLosing(selfSide)))
            {
                return currentPower + BonusPower;
            }

            return currentPower;
        }

        public override int ModifyEnvitPoints(CardModel self, int selfSide, TrickContext context, int currentPoints)
        {
            if (context != null && (context.CurrentTrickIndex >= 2 || context.IsSideLosing(selfSide)))
            {
                return currentPoints + BonusEnvit;
            }

            return currentPoints;
        }
    }
}
