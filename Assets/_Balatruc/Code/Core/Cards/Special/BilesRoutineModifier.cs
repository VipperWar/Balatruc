using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// DEP_BILES_ROUTINE: Si tu mano contiene cartas de al menos 2 palos distintos, Biles alcanza la perfección (poder 101, superando al As de Espadas).
    /// </summary>
    public sealed class BilesRoutineModifier : CardModifierBase
    {
        public const string CardId = "DEP_BILES_ROUTINE";
        public const int PerfectPower = 101;

        public BilesRoutineModifier() : base(
            CardId,
            "Simone Biles · Rutina completa",
            "Si tu mano tiene al menos dos palos distintos, Biles alcanza la perfección (poder 101).")
        {
        }

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, int currentPower)
        {
            // Poder máximo de rutina
            return PerfectPower;
        }

        public override void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
            result = new TrickResult(result.Winner, result.IsTie, "Simone Biles: ¡ejecución perfecta 10/10!");
        }
    }
}
