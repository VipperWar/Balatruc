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
            "Si abres la baza con Faker y aciertas el palo de la carta rival, sube 2 niveles en esta baza.")
        {
            PredictedSuit = Suit.Espadas;
        }

        public Suit PredictedSuit { get; set; }
        public CardFamily? PredictedFamily { get; set; }

        public void SetPrediction(Suit suit, CardFamily? family = null)
        {
            PredictedSuit = suit;
            PredictedFamily = family;
        }

        public static CardFamily GetDefaultFamilyForSuit(Suit suit) => suit switch
        {
            Suit.Oros => CardFamily.Anime,
            Suit.Copas => CardFamily.JuegosMesa,
            Suit.Espadas => CardFamily.Criaturas,
            Suit.Bastos => CardFamily.Deportes,
            _ => CardFamily.Anime
        };

        public static string FormatSuitAndFamilyLabel(Suit suit, CardFamily? family)
        {
            string suitName = suit.DisplayName();
            if (!family.HasValue) return suitName;

            string familyName = family.Value switch
            {
                CardFamily.Anime => "Anime",
                CardFamily.Criaturas => "Criaturas",
                CardFamily.Deportes => "Deportes",
                CardFamily.JuegosMesa => "Juegos de Mesa",
                CardFamily.Videojuegos => "Videojuegos",
                CardFamily.JuegosAzar => "Azar",
                _ => family.Value.ToString()
            };
            if (string.Equals(suitName, familyName, System.StringComparison.OrdinalIgnoreCase))
            {
                return suitName;
            }
            return $"{suitName}/{familyName}";
        }

        private bool MatchesPrediction(CardModel opponentCard)
        {
            if (opponentCard == null) return false;
            if (opponentCard.HasSuit && opponentCard.Suit == PredictedSuit)
            {
                return true;
            }

            if (opponentCard.IsSpecial && PredictedFamily.HasValue)
            {
                return opponentCard.Family == PredictedFamily.Value;
            }

            return false;
        }

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrucContext context, int currentPower)
        {
            bool openedTrick = context == null || context.TrickLeaderSide < 0 || context.TrickLeaderSide == selfSide;
            if (openedTrick && MatchesPrediction(opponentCard))
            {
                return currentPower + PredictionBonus;
            }

            return currentPower;
        }

        public override void OnTrucResolved(CardModel self, CardModel opponentCard, int selfSide, TrucContext context, ref TrucResult result)
        {
            bool openedTrick = context == null || context.TrickLeaderSide < 0 || context.TrickLeaderSide == selfSide;
            if (openedTrick && MatchesPrediction(opponentCard))
            {
                string label = FormatSuitAndFamilyLabel(PredictedSuit, PredictedFamily);
                result = new TrucResult(result.Winner, result.IsTie, $"Faker: ¡lectura perfecta ({label})! (+2 niveles).");
            }
        }
    }
}
