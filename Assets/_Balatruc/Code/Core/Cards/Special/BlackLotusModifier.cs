using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// SPC_BLACK_LOTUS: Sacrificio. Pierde automáticamente esta baza (fuerza 0), pero otorga a tus cartas restantes en la mano +15 de fuerza (+1 escalón).
    /// </summary>
    public sealed class BlackLotusModifier : CardModifierBase
    {
        public const string CardId = "SPC_BLACK_LOTUS";
        public const int BonusPower = 15;

        public BlackLotusModifier() : base(
            CardId,
            "Loto Negro · Poder prestado",
            "Sacrificio: pierdes esta baza, pero todas tus cartas posteriores en esta mano ganan +15 de fuerza.")
        {
        }

        public override void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
            if (context != null)
            {
                context.SetPendingPowerBonus(selfSide, BonusPower);
                result = new TrickResult(result.Winner, result.IsTie, "Loto Negro: ¡sacrificio completado! Tus cartas restantes ganan +15 fuerza.");
            }
        }
    }
}
