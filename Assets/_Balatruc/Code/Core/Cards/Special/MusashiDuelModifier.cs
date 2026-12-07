using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// TGC_MUSASHI_DUEL: Musashi Miyamoto · Duelo puro.
    /// Durante la comparación de esta baza, ignora todos los modificadores temporales de fuerza de ambas cartas
    /// y compara únicamente sus fuerzas base.
    /// </summary>
    public sealed class MusashiDuelModifier : CardModifierBase
    {
        public const string CardId = "TGC_MUSASHI_DUEL";

        public MusashiDuelModifier() : base(
            CardId,
            "Musashi Miyamoto · Duelo puro",
            "Durante la comparación de esta baza, ignora todos los modificadores temporales de fuerza de ambas cartas: solo cuentan sus fuerzas base.")
        {
        }

        public override void BeforeTrucComparison(CardModel self, CardModel opponentCard, int selfSide, TrucContext context)
        {
            if (context != null)
            {
                context.IgnoreTemporaryPowerModifiers = true;
            }
        }

        public override void OnTrucResolved(CardModel self, CardModel opponentCard, int selfSide, TrucContext context, ref TrucResult result)
        {
            result = new TrucResult(result.Winner, result.IsTie, "Musashi Miyamoto: ¡duelo puro! Modificadores temporales anulados en esta baza.");
        }
    }
}
