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

        public override void BeforeTrickComparison(CardModel self, CardModel opponentCard, int selfSide, TrickContext context)
        {
            if (context != null)
            {
                context.IgnoreTemporaryPowerModifiers = true;
            }
        }

        public override void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
            result = new TrickResult(result.Winner, result.IsTie, "Musashi Miyamoto: ¡duelo puro! Modificadores temporales anulados en esta baza.");
        }
    }
}
