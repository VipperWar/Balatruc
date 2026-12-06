using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// MON_FENIX_REBIRTH: Fénix · Una oportunidad más.
    /// Si ganas una baza con Fénix (una vez por duelo), recupera un uso gastado de habilidad por duelo
    /// y prepara +10 de fuerza para la siguiente baza.
    /// </summary>
    public sealed class FenixRebirthModifier : CardModifierBase
    {
        public const string CardId = "MON_FENIX_REBIRTH";
        public const int RebirthBonus = 10;

        public FenixRebirthModifier() : base(
            CardId,
            "Fénix · Una oportunidad más",
            "Si ganas una baza con Fénix (1 vez por duelo), recuperas un uso gastado de habilidad por duelo y obtienes +10 de fuerza en tu siguiente baza.")
        {
            IsAvailableThisDuel = true;
        }

        public bool IsAvailableThisDuel { get; private set; }

        public void ResetForNewDuel() => IsAvailableThisDuel = true;

        public override void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
            if (context != null && IsAvailableThisDuel && result.Winner == selfSide)
            {
                IsAvailableThisDuel = false;
                context.MarkDuelAbilityRecovered(selfSide);
                context.SetPendingPowerBonus(selfSide, RebirthBonus);
                result = new TrickResult(result.Winner, result.IsTie, "Fénix: ¡renacer de las cenizas! Habilidad por duelo recuperada y +10 de fuerza.");
            }
        }
    }
}
