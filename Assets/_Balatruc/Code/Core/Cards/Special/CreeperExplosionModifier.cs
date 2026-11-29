using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// SPC_CREEPER_EXPLOSION: Pierdes esta baza, pero la siguiente carta del rival recibe −3 de fuerza (15 puntos de jerarquía).
    /// </summary>
    public sealed class CreeperExplosionModifier : CardModifierBase
    {
        public const string CardId = "SPC_CREEPER_EXPLOSION";
        public const int PenaltyValue = 15; // 3 escalones de jerarquía (50 -> 60 -> 70 -> 80)

        public CreeperExplosionModifier() : base(
            CardId,
            "Creeper · Sssss... ¡BOOM!",
            "Pierdes esta baza, pero la siguiente carta del rival recibe −3 de fuerza.")
        {
        }

        public override void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
            if (context != null)
            {
                int opponentSide = 1 - selfSide;
                context.SetPendingPowerPenalty(opponentSide, PenaltyValue);
                result = new TrickResult(result.Winner, result.IsTie, "Creeper: ¡BOOM! Próxima carta rival: −3 fuerza.");
            }
        }
    }
}
