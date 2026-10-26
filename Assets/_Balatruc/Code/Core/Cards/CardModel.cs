namespace Balatruc.Core.Cards
{
    /// <summary>
    /// Carta en runtime para la lógica: palo, número y modificadores aplicados.
    /// </summary>
    public sealed class CardModel
    {
        public CardModel(Suit suit, int number)
        {
            if (number < 1 || number > 7) throw new System.ArgumentOutOfRangeException(nameof(number));
            Suit = suit;
            Number = number;
        }

        public Suit Suit { get; }
        public int Number { get; }
        public int EnvitValue => Number;
    }
}
