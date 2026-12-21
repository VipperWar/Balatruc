namespace Balatruc.Core.Cards
{
    /// <summary>
    /// Palos del juego: los 4 clásicos de la baraja española más los 4 palos especiales independientes
    /// (Anime, Deportes, Criaturas y Juegos de Mesa), todos válidos para el Envit y efectos basados en palo.
    /// </summary>
    public enum Suit
    {
        Oros = 0,
        Copas = 1,
        Espadas = 2,
        Bastos = 3,
        Anime = 4,
        Deportes = 5,
        Criaturas = 6,
        JuegosMesa = 7
    }

    public static class SuitExtensions
    {
        public static readonly Suit[] Classic =
        {
            Suit.Oros,
            Suit.Copas,
            Suit.Espadas,
            Suit.Bastos
        };

        public static readonly Suit[] Special =
        {
            Suit.Anime,
            Suit.Deportes,
            Suit.Criaturas,
            Suit.JuegosMesa
        };

        public static readonly Suit[] All =
        {
            Suit.Oros,
            Suit.Copas,
            Suit.Espadas,
            Suit.Bastos,
            Suit.Anime,
            Suit.Deportes,
            Suit.Criaturas,
            Suit.JuegosMesa
        };

        public static bool IsSpecial(this Suit suit) => suit >= Suit.Anime;

        public static string DisplayName(this Suit suit) => suit switch
        {
            Suit.Oros => "Oros",
            Suit.Copas => "Copas",
            Suit.Espadas => "Espadas",
            Suit.Bastos => "Bastos",
            Suit.Anime => "Anime",
            Suit.Deportes => "Deportes",
            Suit.Criaturas => "Criaturas",
            Suit.JuegosMesa => "Juegos de Mesa",
            _ => suit.ToString()
        };

        public static string ShortLabel(this Suit suit) => suit switch
        {
            Suit.Oros => "OROS",
            Suit.Copas => "COPAS",
            Suit.Espadas => "ESPADAS",
            Suit.Bastos => "BASTOS",
            Suit.Anime => "ANIME",
            Suit.Deportes => "DEPORTES",
            Suit.Criaturas => "CRIATURAS",
            Suit.JuegosMesa => "J. MESA",
            _ => suit.ToString().ToUpperInvariant()
        };
    }
}
