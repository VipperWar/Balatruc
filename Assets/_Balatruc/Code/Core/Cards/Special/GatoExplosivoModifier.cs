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
            "Crea una bomba en tu mano: cada vez que el portador gana una baza la pasa al rival. Al acabar la mano explota (-10 fuerza).")
        {
        }

        public override void BeforeTrickComparison(CardModel self, CardModel opponentCard, int selfSide, TrickContext context)
        {
            if (context != null && context.BombHolderSide < 0)
            {
                context.PlantBomb(selfSide);
            }
        }

        public override void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
            if (context == null) return;

            if (context.CurrentTrickIndex >= 2)
            {
                int victim = context.DetonateBombAtHandEnd(ExplosionPenalty);
                result = new TrickResult(result.Winner, result.IsTie, $"¡Gato Explosivo detona sobre el lado {victim}! (-10 fuerza en la siguiente mano).");
            }
            else if (context.BombHolderSide == (1 - selfSide))
            {
                result = new TrickResult(result.Winner, result.IsTie, "Gato Explosivo: ¡bomba pasada al rival!");
            }
        }
    }
}
