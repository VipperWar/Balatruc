using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// TGC_LEEROY_JENKINS: Si juegas a Leeroy en la primera baza, gana +15 de fuerza instantánea (ataque temerario de inicio).
    /// </summary>
    public sealed class LeeroyJenkinsModifier : CardModifierBase
    {
        public const string CardId = "TGC_LEEROY_JENKINS";
        public const int BonusPower = 15; // De 80 pasa a 95 (superando a los 3)

        public LeeroyJenkinsModifier() : base(
            CardId,
            "Leeroy Jenkins · Entrada sin plan",
            "Si juegas a Leeroy en la primera baza, gana +15 de fuerza instantánea.")
        {
        }

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, int currentPower)
        {
            if (context != null && context.CurrentTrickIndex == 0)
            {
                return currentPower + BonusPower;
            }

            return currentPower;
        }

        public override void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
            if (context != null && context.CurrentTrickIndex == 0)
            {
                result = new TrickResult(result.Winner, result.IsTie, "¡LEEEEROY JENKINS! Entrada devastadora en primera baza.");
            }
        }
    }
}
