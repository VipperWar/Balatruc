using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// TGC_VIOLET_LETTER: Al jugarse, sella una carta: otorga +10 de bonificación persistente para la siguiente baza.
    /// </summary>
    public sealed class VioletLetterModifier : CardModifierBase
    {
        public const string CardId = "TGC_VIOLET_LETTER";
        public const int LetterBonus = 10;

        public VioletLetterModifier() : base(
            CardId,
            "Violet Evergarden · Carta para mañana",
            "Sella una carta: otorga +10 de bonificación para la siguiente baza de la mano.")
        {
        }

        public override void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
            if (context != null)
            {
                context.SetPendingPowerBonus(selfSide, LetterBonus);
                result = new TrickResult(result.Winner, result.IsTie, "Violet: ¡carta sellada entregada! (+10 fuerza en la próxima baza).");
            }
        }
    }
}
