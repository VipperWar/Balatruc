using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// DEP_ALCARAZ_RETURN: Si juegas a Alcaraz en segundo lugar en la baza (al resto), gana +1 escalón de fuerza (+10 puntos de poder).
    /// </summary>
    public sealed class AlcarazReturnModifier : CardModifierBase
    {
        public const string CardId = "DEP_ALCARAZ_RETURN";
        public const int ReturnBonus = 10; // 1 escalón (de 70 pasa a 80)

        public AlcarazReturnModifier() : base(
            CardId,
            "Carlos Alcaraz · El resto",
            "Si juegas a Alcaraz en segundo lugar en la baza, gana +1 escalón de fuerza (+10 puntos de poder).")
        {
        }

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, int currentPower)
        {
            // Si opponentCard no es null, significa que el rival ya comprometió su carta primero en la baza
            if (opponentCard != null)
            {
                return currentPower + ReturnBonus;
            }

            return currentPower;
        }

        public override void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
            if (opponentCard != null)
            {
                result = new TrickResult(result.Winner, result.IsTie, "Alcaraz: ¡resto ganador!");
            }
        }
    }
}
