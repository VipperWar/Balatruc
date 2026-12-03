using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// SPC_LUFFY_GEAR5: Juega esta carta y reutiliza la fuerza de una de tus cartas normales ya utilizadas en esta mano.
    /// </summary>
    public sealed class LuffyGearFifthModifier : CardModifierBase
    {
        public const string CardId = "SPC_LUFFY_GEAR5";

        public LuffyGearFifthModifier() : base(
            CardId,
            "Luffy · Gear Fifth",
            "Juega esta carta y reutiliza la fuerza de una de tus cartas normales ya utilizadas en esta mano.")
        {
        }

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, int currentPower)
        {
            if (context == null) return currentPower;

            var played = context.GetPlayedCards(selfSide);
            if (played == null || played.Count == 0) return currentPower;

            int highestPower = currentPower;
            for (int i = 0; i < played.Count; i++)
            {
                var card = played[i];
                if (card != null && !card.IsSpecial)
                {
                    int power = TrickPowerTable.GetPower(card);
                    if (power > highestPower)
                    {
                        highestPower = power;
                    }
                }
            }

            return highestPower;
        }

        public override void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
            if (context != null)
            {
                result = new TrickResult(result.Winner, result.IsTie, "Gear Fifth: ¡fuerza reutilizada con éxito!");
            }
        }
    }
}
