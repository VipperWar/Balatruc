using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// DEP_BILES_ROUTINE: Si tu mano contiene cartas de al menos 2 palos distintos, Biles alcanza la perfección (poder 101, superando al As de Espadas).
    /// </summary>
    public sealed class BilesRoutineModifier : CardModifierBase
    {
        public const string CardId = "DEP_BILES_ROUTINE";
        public const int PerfectPower = TrucPowerTable.AceEspadasPower + 1;

        public BilesRoutineModifier() : base(
            CardId,
            "Simone Biles · Rutina completa",
            "Al jugarla alcanza el nivel máximo y supera incluso al As de Espadas.")
        {
        }

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrucContext context, int currentPower)
        {
            // Poder máximo de rutina
            return PerfectPower;
        }

        public override void OnTrucResolved(CardModel self, CardModel opponentCard, int selfSide, TrucContext context, ref TrucResult result)
        {
            result = new TrucResult(result.Winner, result.IsTie, "Simone Biles: ¡ejecución perfecta 10/10!");
        }
    }
}
