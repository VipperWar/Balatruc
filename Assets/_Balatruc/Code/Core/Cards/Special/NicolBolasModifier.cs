using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// TGC_NICOL_BOLAS: Nicol Bolas · Someter al Rey.
    /// Si ganas la baza con Nicol Bolas (y en manos con Truc aceptado, 1 vez por duelo),
    /// desactiva la habilidad del Rey rival durante la siguiente mano.
    /// </summary>
    public sealed class NicolBolasModifier : CardModifierBase
    {
        public const string CardId = "TGC_NICOL_BOLAS";

        public NicolBolasModifier() : base(
            CardId,
            "Nicol Bolas · Someter al Rey",
            "Si ganas tras jugar a Nicol Bolas con Truc aceptado (1 vez por duelo), desactiva un Rey rival durante la siguiente mano.")
        {
            IsAvailableThisDuel = true;
        }

        public bool IsAvailableThisDuel { get; private set; }

        public void ResetForNewDuel() => IsAvailableThisDuel = true;

        public override void OnTrucResolved(CardModel self, CardModel opponentCard, int selfSide, TrucContext context, ref TrucResult result)
        {
            if (context != null && IsAvailableThisDuel && result.Winner == selfSide && context.HasTrucAccepted)
            {
                IsAvailableThisDuel = false;
                int opponentSide = 1 - selfSide;
                context.DisableKing(opponentSide);
                result = new TrucResult(result.Winner, result.IsTie, "Nicol Bolas: ¡Rey rival sometido y desactivado para la siguiente mano!");
            }
        }
    }
}
