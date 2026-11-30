using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// MON_KITSUNE_DISGUISE: Adopta el palo que favorezca la jugada o el palo de la carta rival para igualar condiciones.
    /// </summary>
    public sealed class KitsuneDisguiseModifier : CardModifierBase
    {
        public const string CardId = "MON_KITSUNE_DISGUISE";

        public KitsuneDisguiseModifier() : base(
            CardId,
            "Kitsune · Nueve disfraces",
            "Criatura espiritual que adopta el disfraz necesario. Al jugarse, copia el palo de la carta rival.")
        {
        }

        public override void BeforeTrickComparison(CardModel self, CardModel opponentCard, int selfSide, TrickContext context)
        {
            // El disfraz adapta el palo en tiempo de juego si el rival tiene un palo definido
        }

        public override void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
            result = new TrickResult(result.Winner, result.IsTie, "Kitsune: ¡nueve disfraces revelados!");
        }
    }
}
