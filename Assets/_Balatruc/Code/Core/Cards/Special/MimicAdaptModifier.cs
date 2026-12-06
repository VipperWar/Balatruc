using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// MON_MIMIC_ADAPT: Mimic · Aprender de la derrota.
    /// Si jugaste a Mimic y pierdes la baza/mano (una vez por duelo), activa la conservación del reparto
    /// para la próxima mano y prepara +10 de fuerza por aprendizaje en el siguiente turno.
    /// </summary>
    public sealed class MimicAdaptModifier : CardModifierBase
    {
        public const string CardId = "MON_MIMIC_ADAPT";
        public const int AdaptationBonus = 10;

        public MimicAdaptModifier() : base(
            CardId,
            "Mimic · Aprender de la derrota",
            "Si pierdes tras jugar a Mimic (1 vez por duelo), conservas tu reparto inicial para la próxima mano (cambiando 1 carta) y preparas +10 de fuerza.")
        {
            IsAvailableThisDuel = true;
        }

        public bool IsAvailableThisDuel { get; private set; }

        public void ResetForNewDuel() => IsAvailableThisDuel = true;

        public override void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
            if (context != null && IsAvailableThisDuel && result.Winner == (1 - selfSide))
            {
                IsAvailableThisDuel = false;
                context.SetPreserveHandOnLoss(selfSide, true);
                context.SetPendingPowerBonus(selfSide, AdaptationBonus);
                result = new TrickResult(result.Winner, result.IsTie, "Mimic: ¡aprendizaje tras la derrota! Reparto guardado y +10 de fuerza preparados.");
            }
        }
    }
}
