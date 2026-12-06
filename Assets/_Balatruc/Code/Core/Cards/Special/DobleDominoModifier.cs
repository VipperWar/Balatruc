using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// JM_DOBLE_DOMINO: Doble de dominó · Encajar.
    /// Si su fuerza base coincide con la fuerza base de tu última carta jugada en esta mano,
    /// el Doble gana +10 de fuerza (+1 escalón) durante su baza.
    /// </summary>
    public sealed class DobleDominoModifier : CardModifierBase
    {
        public const string CardId = "JM_DOBLE_DOMINO";
        public const int MatchBonus = 10;

        public DobleDominoModifier() : base(
            CardId,
            "Doble de dominó · Encajar",
            "Si su fuerza base coincide con la de tu última carta jugada en esta mano, gana +10 de fuerza durante su baza.")
        {
        }

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, int currentPower)
        {
            if (context == null || self == null) return currentPower;

            var played = context.GetPlayedCards(selfSide);
            // La carta actual ya fue registrada en RecordCardPlayed; buscamos la inmediatamente anterior
            if (played != null && played.Count >= 2)
            {
                var previous = played[played.Count - 2];
                if (previous != null && previous.BasePower > 0 && previous.BasePower == self.BasePower)
                {
                    return currentPower + MatchBonus;
                }
            }

            return currentPower;
        }

        public override void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
            if (context == null || self == null) return;
            var played = context.GetPlayedCards(selfSide);
            if (played != null && played.Count >= 2 && played[played.Count - 2]?.BasePower == self.BasePower)
            {
                result = new TrickResult(result.Winner, result.IsTie, "Doble de dominó: ¡ficha encajada! (+10 fuerza).");
            }
        }
    }
}
