using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// DEP_ALONSO_PITSTOP: Si juegas a Alonso en la primera baza, sacrifica la baza pero otorga +10 de fuerza a tu siguiente carta.
    /// </summary>
    public sealed class AlonsoPitstopModifier : CardModifierBase
    {
        public const string CardId = "DEP_ALONSO_PITSTOP";
        public const int BonusPower = 10;

        public AlonsoPitstopModifier() : base(
            CardId,
            "Fernando Alonso · Parada en boxes",
            "Si juegas a Alonso en la primera baza, sacrifica la baza pero otorga +10 de fuerza a tu siguiente carta.")
        {
        }

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, int currentPower)
        {
            if (context != null && context.CurrentTrickIndex == 0)
            {
                return 0; // Sacrifica la primera baza
            }

            return currentPower;
        }

        public override void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
            if (context != null && context.CurrentTrickIndex == 0)
            {
                context.SetPendingPowerBonus(selfSide, BonusPower);
                result = new TrickResult(result.Winner, result.IsTie, "Alonso: ¡parada en boxes! Neumáticos nuevos: +10 fuerza en la próxima carta.");
            }
        }
    }
}
