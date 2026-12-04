namespace Balatruc.Core.Cards
{
    /// <summary>
    /// Jerarquía base del Truc valencià: As de espadas > As de bastos > 7 de espadas > 7 de oros > treses > 7 de copas y bastos > seises > cincos > cuatros.
    /// También gestiona la fuerza base de cartas especiales y arquetipos.
    /// </summary>
    public static class TrickPowerTable
    {
        /// <summary>
        /// Devuelve la fuerza base de una carta. Una fuerza mayor gana la baza.
        /// Las cartas que comparten grupo tienen la misma fuerza y producen parda.
        /// Para cartas especiales devuelve su fuerza configurada.
        /// </summary>
        public static int GetPower(CardModel card)
        {
            if (card == null) throw new System.ArgumentNullException(nameof(card));

            if (card.IsSpecial) return card.BasePower;

            return GetBasePower(card.Suit, card.Number);
        }

        /// <summary>
        /// Obtiene la fuerza según el palo y número de la baraja española tradicional del Truc.
        /// </summary>
        public static int GetBasePower(Suit suit, int number)
        {
            if (number == 1 && suit == Suit.Espadas) return 100;
            if (number == 1 && suit == Suit.Bastos) return 99;
            if (number == 7 && suit == Suit.Espadas) return 98;
            if (number == 7 && suit == Suit.Oros) return 97;
            if (number == 3) return 90;
            if (number == 7) return 80;

            return number switch
            {
                6 => 70,
                5 => 60,
                4 => 50,
                _ => throw new System.ArgumentOutOfRangeException(nameof(number), "Número no válido para la baraja de Truc.")
            };
        }

        /// <summary>Compara dos cartas según su fuerza base: -1, 0 o 1.</summary>
        public static int Compare(CardModel left, CardModel right)
        {
            int leftPower = GetPower(left);
            int rightPower = GetPower(right);
            return leftPower.CompareTo(rightPower);
        }
    }
}
