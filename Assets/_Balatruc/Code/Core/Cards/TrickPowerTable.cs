namespace Balatruc.Core.Cards
{
    /// <summary>
    /// Jerarquía base del Truc valencià: As de espadas &gt; As de bastos &gt; 7 de espadas &gt; 7 de oros &gt; treses &gt; 7 de copas y bastos &gt; seises &gt; cincos &gt; cuatros.
    /// </summary>
    public static class TrickPowerTable
    {
        /// <summary>
        /// Devuelve la fuerza base de una carta. Una fuerza mayor gana la baza.
        /// Las cartas que comparten grupo tienen la misma fuerza y producen parda.
        /// </summary>
        public static int GetPower(CardModel card)
        {
            if (card == null) throw new System.ArgumentNullException(nameof(card));

            if (card.Number == 1 && card.Suit == Suit.Espadas) return 100;
            if (card.Number == 1 && card.Suit == Suit.Bastos) return 99;
            if (card.Number == 7 && card.Suit == Suit.Espadas) return 98;
            if (card.Number == 7 && card.Suit == Suit.Oros) return 97;
            if (card.Number == 3) return 90;
            if (card.Number == 7) return 80;

            return card.Number switch
            {
                6 => 70,
                5 => 60,
                4 => 50,
                _ => throw new System.ArgumentOutOfRangeException(nameof(card), "Número no válido para la baraja de Truc.")
            };
        }

        /// <summary>Compara dos cartas: -1, 0 o 1.</summary>
        public static int Compare(CardModel left, CardModel right)
        {
            int leftPower = GetPower(left);
            int rightPower = GetPower(right);
            return leftPower.CompareTo(rightPower);
        }
    }
}
