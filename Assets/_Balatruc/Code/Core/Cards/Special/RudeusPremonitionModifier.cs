using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// SPC_RUDEUS_PREMONITION: Rudeus Greyrat · Ojo de Premonición.
    /// Al cerrar la baza en la que se juega, activa el Ojo de Premonición durante los 3 próximos turnos rivales.
    /// </summary>
    public sealed class RudeusPremonitionModifier : CardModifierBase
    {
        public const string CardId = "SPC_RUDEUS_PREMONITION";
        public const int RevealedTurns = 3;

        public RudeusPremonitionModifier() : base(
            CardId,
            "Rudeus Greyrat · Ojo de Premonición",
            "Al cerrar la baza en la que se juega, revela las cartas que jugará el rival durante sus 3 próximos turnos.")
        {
        }

        public override void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
            if (context != null)
            {
                context.SetPremonitionTurns(selfSide, RevealedTurns);
                result = new TrickResult(result.Winner, result.IsTie, "Rudeus Greyrat: ¡Ojo de Premonición activo! Revelas las próximas 3 jugadas rivales.");
            }
        }
    }
}
