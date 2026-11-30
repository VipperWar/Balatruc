using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// MON_DULLAHAN_MARK: Marca de la Muerte. Si el oponente gana la baza contra Dullahan, su siguiente carta sufre -25 de fuerza.
    /// </summary>
    public sealed class DullahanMarkModifier : CardModifierBase
    {
        public const string CardId = "MON_DULLAHAN_MARK";
        public const int Penalty = 25;

        public DullahanMarkModifier() : base(
            CardId,
            "Dullahan · Jinete Sin Cabeza",
            "Marca de la Muerte: Si el oponente gana esta baza, su siguiente carta sufrirá una penalización de -25 de fuerza.")
        {
        }

        public override void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
            if (context != null && result.Winner == (1 - selfSide))
            {
                int opponentSide = 1 - selfSide;
                context.SetPendingPowerPenalty(opponentSide, Penalty);
                result = new TrickResult(result.Winner, result.IsTie, "Dullahan: ¡Marca de la Muerte! El rival sufrirá -25 de fuerza en su próxima carta.");
            }
        }
    }
}
