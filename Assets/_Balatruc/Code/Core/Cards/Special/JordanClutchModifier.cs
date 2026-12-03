using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// DEP_JORDAN_CLUTCH: Si juegas a Jordan en la tercera baza, gana +2 escalones de fuerza (+20 puntos de poder).
    /// </summary>
    public sealed class JordanClutchModifier : CardModifierBase
    {
        public const string CardId = "DEP_JORDAN_CLUTCH";
        public const int BonusPower = 20; // 2 escalones (de 80 pasa a 100, igualando al As de Espadas)

        public JordanClutchModifier() : base(
            CardId,
            "Michael Jordan · El último tiro",
            "Si juegas a Jordan en la tercera baza, gana +2 escalones de fuerza (+20 puntos de poder) para esa comparación.")
        {
        }

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, int currentPower)
        {
            if (context != null && context.CurrentTrickIndex >= 2)
            {
                return currentPower + BonusPower;
            }

            return currentPower;
        }

        public override void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
            if (context != null && context.CurrentTrickIndex >= 2)
            {
                result = new TrickResult(result.Winner, result.IsTie, "Jordan: ¡tiro ganador en la tercera baza!");
            }
        }
    }
}
