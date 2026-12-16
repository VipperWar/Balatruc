namespace Balatruc.Core.Cards
{
    /// <summary>
    /// Jerarquía base del Truc valencià con espaciado uniforme de 10 puntos por nivel (1 nivel = 10 puntos):
    /// 4 (50) &lt; 5 (60) &lt; 6 (70) &lt; 7 Copas/Bastos (80) &lt; 3 (90) &lt; 7 Oros (100) &lt; 7 Espadas (110) &lt; As Bastos (120) &lt; As Espadas (130).
    /// Así, cualquier modificador de +1 nivel (+10) sube exactamente un peldaño real en toda la escalera.
    /// </summary>
    public static class TrucPowerTable
    {
        public const int PowerPerLevel = 10;
        public const int FourPower = 50;
        public const int FivePower = 60;
        public const int SixPower = 70;
        public const int SevenWeakPower = 80;
        public const int ThreePower = 90;
        public const int SevenOrosPower = 100;
        public const int SevenEspadasPower = 110;
        public const int AceBastosPower = 120;
        public const int AceEspadasPower = 130;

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
        /// Obtiene la fuerza según el palo y número de la baraja española tradicional del Truc
        /// con saltos exactos de 10 puntos por escalón.
        /// </summary>
        public static int GetBasePower(Suit suit, int number)
        {
            if (number == 1 && suit == Suit.Espadas) return AceEspadasPower;
            if (number == 1 && suit == Suit.Bastos) return AceBastosPower;
            if (number == 7 && suit == Suit.Espadas) return SevenEspadasPower;
            if (number == 7 && suit == Suit.Oros) return SevenOrosPower;
            if (number == 3) return ThreePower;
            if (number == 7) return SevenWeakPower;

            return number switch
            {
                6 => SixPower,
                5 => FivePower,
                4 => FourPower,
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
