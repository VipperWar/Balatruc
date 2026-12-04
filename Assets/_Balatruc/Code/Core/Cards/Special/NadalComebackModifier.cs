using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// DEP_NADAL_COMEBACK: Si has perdido una baza de esta mano, Nadal gana +10 de fuerza y anula penalizaciones pendientes.
    /// </summary>
    public sealed class NadalComebackModifier : CardModifierBase
    {
        public const string CardId = "DEP_NADAL_COMEBACK";
        public const int BonusPower = 10;

        public NadalComebackModifier() : base(
            CardId,
            "Rafa Nadal · Resistir y volver",
            "Si has perdido una baza de esta mano, gana +10 de fuerza y anula penalizaciones pendientes.")
        {
        }

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, int currentPower)
        {
            if (context != null && context.LastTrickWinner >= 0 && context.LastTrickWinner != selfSide)
            {
                // Limpia penalización de fuerza si la hubiera
                context.ConsumePowerPenalty(selfSide);
                return currentPower + BonusPower;
            }

            return currentPower;
        }

        public override void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
            if (context != null && context.LastTrickWinner >= 0 && context.LastTrickWinner != selfSide)
            {
                result = new TrickResult(result.Winner, result.IsTie, "Nadal: ¡remontada épica punto a punto!");
            }
        }
    }
}
