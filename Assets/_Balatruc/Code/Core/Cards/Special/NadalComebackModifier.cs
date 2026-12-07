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
            "Si has perdido la baza anterior de esta mano, sube 1 nivel y anula las bajadas de nivel pendientes.")
        {
        }

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrucContext context, int currentPower)
        {
            if (context != null && context.LastTrucWinner >= 0 && context.LastTrucWinner != selfSide)
            {
                // Limpia penalización de fuerza si la hubiera
                context.ConsumePowerPenalty(selfSide);
                return currentPower + BonusPower;
            }

            return currentPower;
        }

        public override void OnTrucResolved(CardModel self, CardModel opponentCard, int selfSide, TrucContext context, ref TrucResult result)
        {
            if (context != null && context.LastTrucWinner >= 0 && context.LastTrucWinner != selfSide)
            {
                result = new TrucResult(result.Winner, result.IsTie, "Nadal: ¡remontada épica punto a punto!");
            }
        }
    }
}
