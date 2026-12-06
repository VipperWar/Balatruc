using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// KING_JORMUNGANDR: Rey pasivo. Recuerda el palo de tu última carta jugada en la mano anterior.
    /// Si tu primera carta de la mano siguiente comparte ese palo, recibe +10 de fuerza (+1 escalón) en esa baza.
    /// </summary>
    public sealed class JormungandrCycleModifier : CardModifierBase
    {
        public const string CardId = "KING_JORMUNGANDR";
        public const int CycleBonus = 10;

        public JormungandrCycleModifier() : base(
            CardId,
            "Jörmungandr · El ciclo",
            "Rey pasivo: recuerda el palo de tu última carta de la mano anterior; si abres la siguiente mano con ese mismo palo, gana +10 de fuerza.")
        {
        }

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, int currentPower)
        {
            if (context != null && context.CurrentTrickIndex == 0 && self != null && self.HasSuit)
            {
                var rememberedSuit = context.GetLastHandLastSuit(selfSide);
                if (rememberedSuit.HasValue && rememberedSuit.Value == self.Suit)
                {
                    return currentPower + CycleBonus;
                }
            }

            return currentPower;
        }

        public override void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
            if (context != null && self != null && self.HasSuit)
            {
                context.SetLastHandLastSuit(selfSide, self.Suit);
            }
        }
    }
}
