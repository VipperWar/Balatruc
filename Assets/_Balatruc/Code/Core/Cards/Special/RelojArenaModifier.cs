using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// JM_RELOJ_ARENA: Reloj de arena · A su tiempo.
    /// Al jugarlo inicia una cuenta atrás de 2 bazas posteriores.
    /// Tras resolverse esas 2 bazas, prepara +20 de fuerza (+2 escalones) para la siguiente carta que juegues.
    /// </summary>
    public sealed class RelojArenaModifier : CardModifierBase
    {
        public const string CardId = "JM_RELOJ_ARENA";
        public const int CountdownTricks = 2;

        public RelojArenaModifier() : base(
            CardId,
            "Reloj de arena · A su tiempo",
            "Inicia una cuenta atrás de 2 bazas posteriores; al completarse, tu siguiente carta recibe +20 de fuerza.")
        {
        }

        public override void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
            if (context != null && context.GetHourglassRemaining(selfSide) <= 0)
            {
                context.StartHourglass(selfSide, CountdownTricks);
                result = new TrickResult(result.Winner, result.IsTie, "Reloj de arena: ¡cuenta atrás de 2 bazas iniciada! (+20 fuerza al terminar).");
            }
        }
    }
}
