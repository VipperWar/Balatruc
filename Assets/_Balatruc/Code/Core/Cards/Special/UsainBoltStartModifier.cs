using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// DEP_BOLT_START: Usain Bolt · Salida explosiva.
    /// Si Bolt abre la primera baza de una mano, gana +10 de fuerza (+1 escalón) para esa baza.
    /// </summary>
    public sealed class UsainBoltStartModifier : CardModifierBase
    {
        public const string CardId = "DEP_BOLT_START";
        public const int StartBonus = 10;

        public UsainBoltStartModifier() : base(
            CardId,
            "Usain Bolt · Salida explosiva",
            "Si Bolt abre la primera baza de una mano, gana +10 de fuerza para esa comparación.")
        {
        }

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, int currentPower)
        {
            if (context != null && context.CurrentTrickIndex == 0 && (context.TrickLeaderSide < 0 || context.TrickLeaderSide == selfSide))
            {
                return currentPower + StartBonus;
            }

            return currentPower;
        }

        public override void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
            if (context != null && context.CurrentTrickIndex == 0 && (context.TrickLeaderSide < 0 || context.TrickLeaderSide == selfSide))
            {
                result = new TrickResult(result.Winner, result.IsTie, "Usain Bolt: ¡salida explosiva en primera baza! (+10 fuerza).");
            }
        }
    }
}
