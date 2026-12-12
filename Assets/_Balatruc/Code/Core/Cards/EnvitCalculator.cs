namespace Balatruc.Core.Cards
{
    /// <summary>
    /// Envit: dos cartas del mismo palo = 20 + suma; con tres del mismo palo, las dos más altas; si no, la carta más alta. El As vale 1.
    /// Ignora cartas que no cuenten para el envit según las especificaciones de cartas especiales. Cuenta el palo del envit
    /// de cada carta (CardModel.EnvitSuit), que solo difiere del real si se ha pintado con el Rotulador permanente.
    /// </summary>
    public static class EnvitCalculator
    {
        public static int Calculate(params CardModel[] hand) => Calculate((System.Collections.Generic.IReadOnlyList<CardModel>)hand);

        public static int Calculate(System.Collections.Generic.IReadOnlyList<CardModel> hand)
        {
            if (hand == null) throw new System.ArgumentNullException(nameof(hand));
            if (hand.Count == 0) throw new System.ArgumentException("El envit necesita al menos una carta.", nameof(hand));

            int best = 0;
            foreach (Suit suit in System.Enum.GetValues(typeof(Suit)))
            {
                int count = 0;
                int highest = 0;
                int second = 0;
                for (int i = 0; i < hand.Count; i++)
                {
                    if (hand[i] == null || !hand[i].CountsForEnvit || !hand[i].HasSuit || hand[i].EnvitSuit != suit) continue;
                    count++;
                    int value = hand[i].EnvitValue;
                    if (value >= highest) { second = highest; highest = value; }
                    else if (value > second) second = value;
                }

                if (count >= 2) best = System.Math.Max(best, 20 + highest + second);
            }

            if (best > 0) return best;
            int highCard = 0;
            for (int i = 0; i < hand.Count; i++)
            {
                if (hand[i] != null && hand[i].CountsForEnvit)
                {
                    highCard = System.Math.Max(highCard, hand[i].EnvitValue);
                }
            }
            return highCard;
        }

        public static int Winner(int playerEnvit, int opponentEnvit, int mano)
        {
            if (mano != 0 && mano != 1) throw new System.ArgumentOutOfRangeException(nameof(mano));
            if (playerEnvit == opponentEnvit) return mano;
            return playerEnvit > opponentEnvit ? 0 : 1;
        }
    }
}
