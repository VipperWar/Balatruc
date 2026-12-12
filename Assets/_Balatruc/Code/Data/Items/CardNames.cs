using Balatruc.Core.Cards;

namespace Balatruc.Data
{
    /// <summary>Cómo se nombra una carta en los textos de los objetos: «el 7 de oros», «el as de espadas».</summary>
    public static class CardNames
    {
        /// <summary>Con artículo y en minúscula: «el 7 de oros». Las especiales, por su nombre.</summary>
        public static string WithArticle(CardModel card)
        {
            if (card == null) return "una carta";
            if (card.IsSpecial || !card.HasSuit) return card.Name;
            string number = card.Number == 1 ? "as" : card.Number.ToString();
            return $"el {number} de {card.Suit.ToString().ToLowerInvariant()}";
        }

        /// <summary>Para listas y botones: «7 de Oros», «As de Espadas». Las especiales, por su nombre.</summary>
        public static string Short(CardModel card)
        {
            if (card == null) return "?";
            if (card.IsSpecial || !card.HasSuit) return card.Name;
            string number = card.Number == 1 ? "As" : card.Number.ToString();
            return $"{number} de {card.Suit}";
        }
    }
}
