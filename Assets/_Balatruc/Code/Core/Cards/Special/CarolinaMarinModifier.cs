using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// DEP_MARIN_SHIELD: Carolina Marín · Mantener la iniciativa.
    /// Si ganaste la baza anterior de esta mano, activa un escudo que bloquea la primera reducción rival de fuerza esta baza.
    /// </summary>
    public sealed class CarolinaMarinModifier : CardModifierBase
    {
        public const string CardId = "DEP_MARIN_SHIELD";

        public CarolinaMarinModifier() : base(
            CardId,
            "Carolina Marín · Mantener la iniciativa",
            "Si ganaste la baza anterior de esta mano, Carolina bloquea el primer efecto rival que reduzca su fuerza esta baza.")
        {
        }

        public override void BeforeTrickComparison(CardModel self, CardModel opponentCard, int selfSide, TrickContext context)
        {
            if (context != null && context.LastTrickWinner == selfSide)
            {
                context.GrantPenaltyShield(selfSide);
            }
        }

        public override void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
            if (context != null && context.LastTrickWinner == selfSide && string.IsNullOrEmpty(result.SpecialMessage))
            {
                result = new TrickResult(result.Winner, result.IsTie, "Carolina Marín: ¡iniciativa protegida con escudo de fuerza!");
            }
        }
    }
}
