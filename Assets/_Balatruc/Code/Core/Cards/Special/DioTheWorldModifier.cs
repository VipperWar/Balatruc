using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// TGC_DIO_THE_WORLD: Dio Brando · El mundo detenido.
    /// Una vez por duelo, tras jugar a Dio, aplaza/interrumpe el siguiente efecto rival de «al jugar» durante la mano.
    /// </summary>
    public sealed class DioTheWorldModifier : CardModifierBase
    {
        public const string CardId = "TGC_DIO_THE_WORLD";

        public DioTheWorldModifier() : base(
            CardId,
            "Dio Brando · El mundo detenido",
            "Una vez por duelo, tras jugar a Dio, el siguiente efecto rival de resolución queda detenido y aplazado.")
        {
            IsAvailableThisDuel = true;
        }

        public bool IsAvailableThisDuel { get; private set; }

        public void ResetForNewDuel() => IsAvailableThisDuel = true;

        public override void OnTrucResolved(CardModel self, CardModel opponentCard, int selfSide, TrucContext context, ref TrucResult result)
        {
            if (context != null && IsAvailableThisDuel)
            {
                IsAvailableThisDuel = false;
                int opponentSide = 1 - selfSide;
                context.DelayNextEffect(opponentSide);
                result = new TrucResult(result.Winner, result.IsTie, "Dio Brando: ¡ZA WARUDO! El siguiente efecto rival queda detenido.");
            }
        }
    }
}
