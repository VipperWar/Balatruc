using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// DEP_FAKER_READ: Faker · Lectura perfecta.
    /// Si abres la baza con Faker anunciando un palo y la respuesta rival tiene ese palo, Faker gana +20 de fuerza (+2 escalones).
    /// </summary>
    public sealed class FakerReadModifier : CardModifierBase
    {
        public const string CardId = "DEP_FAKER_READ";
        public const int PredictionBonus = 20;

        public FakerReadModifier() : base(
            CardId,
            "Faker · Lectura perfecta",
            "Si abres la baza con Faker, anuncia un palo: si la carta rival tiene ese palo, Faker gana +20 de fuerza en esta baza.")
        {
            PredictedSuit = Suit.Espadas;
        }

        public Suit PredictedSuit { get; set; }

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, int currentPower)
        {
            bool openedTrick = context == null || context.TrickLeaderSide < 0 || context.TrickLeaderSide == selfSide;
            if (openedTrick && opponentCard != null && opponentCard.HasSuit && opponentCard.Suit == PredictedSuit)
            {
                return currentPower + PredictionBonus;
            }

            return currentPower;
        }

        public override void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
            bool openedTrick = context == null || context.TrickLeaderSide < 0 || context.TrickLeaderSide == selfSide;
            if (openedTrick && opponentCard != null && opponentCard.HasSuit && opponentCard.Suit == PredictedSuit)
            {
                result = new TrickResult(result.Winner, result.IsTie, $"Faker: ¡lectura perfecta del palo {PredictedSuit}! (+20 fuerza).");
            }
        }
    }
}
