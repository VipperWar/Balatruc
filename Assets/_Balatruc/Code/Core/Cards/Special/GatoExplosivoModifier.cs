using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// JM_GATO_EXPLOSIVO: Gato explosivo · Pásalo.
    /// Crea una bomba cuyo portador inicial eres tú. Cada vez que el portador gana una baza, la bomba pasa al rival.
    /// Al cerrar la mano explota sobre quien la tenga (-10 de fuerza a su primera carta de la próxima mano).
    /// </summary>
    public sealed class GatoExplosivoModifier : CardModifierBase
    {
        public const string CardId = "JM_GATO_EXPLOSIVO";
        public const int ExplosionPenalty = 10;

        public GatoExplosivoModifier() : base(
            CardId,
            "Gato explosivo · Pásalo",
            "Crea una bomba que pasa al rival cada vez que su portador gana una baza. Al acabar la mano explota y la siguiente carta del portador baja 1 nivel.")
        {
        }

        public override void BeforeTrucComparison(CardModel self, CardModel opponentCard, int selfSide, TrucContext context)
        {
            if (context != null && context.BombHolderSide < 0)
            {
                context.PlantBomb(selfSide);
            }
        }

        public override void OnTrucResolved(CardModel self, CardModel opponentCard, int selfSide, TrucContext context, ref TrucResult result)
        {
            if (context == null) return;

            if (context.CurrentTrucIndex >= 2)
            {
                int victim = context.DetonateBombAtHandEnd(ExplosionPenalty);
                result = new TrucResult(result.Winner, result.IsTie, $"¡Gato Explosivo detona sobre el lado {victim}! (-10 fuerza en la siguiente mano).");
            }
            else if (context.BombHolderSide == (1 - selfSide))
            {
                result = new TrucResult(result.Winner, result.IsTie, "Gato Explosivo: ¡bomba pasada al rival!");
            }
        }
    }
}
