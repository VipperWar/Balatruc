using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// JM_LADRON_CATAN: Bloquea las bonificaciones y aumentos de fuerza del rival en esta baza, forzándolo a su poder base no modificado.
    /// </summary>
    public sealed class LadronCatanModifier : CardModifierBase
    {
        public const string CardId = "JM_LADRON_CATAN";

        public LadronCatanModifier() : base(
            CardId,
            "Ladrón de Catán · Interferencia",
            "Bloquea cualquier bonificación o mejora de fuerza de la carta rival en esta baza.")
        {
        }

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, int currentPower)
        {
            // Bloquea los bonos del rival en el contexto
            if (context != null)
            {
                int opponentSide = 1 - selfSide;
                context.ConsumePowerBonus(opponentSide);
            }

            return currentPower;
        }

        public override void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
            result = new TrickResult(result.Winner, result.IsTie, "Ladrón de Catán: ¡recursos bloqueados!");
        }
    }
}
