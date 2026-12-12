namespace Balatruc.Core.Cards
{
    /// <summary>
    /// Carta en runtime para la lógica: palo, número, familia, rareza y modificadores aplicados.
    /// Soporta tanto cartas de la baraja española tradicional como cartas arquetipo y especiales (GDD §9.3).
    /// </summary>
    public sealed class CardModel
    {
        public CardModel(Suit suit, int number)
        {
            if (number < 1 || number > 7) throw new System.ArgumentOutOfRangeException(nameof(number));
            Suit = suit;
            Number = number;
            HasSuit = true;
            CountsForEnvit = true;
            EnvitValue = number;
            Family = CardFamily.Clasica;
            IsSpecial = false;
            BasePower = TrickPowerTable.GetBasePower(suit, number);
            Rarity = ((number == 1 && (suit == Suit.Espadas || suit == Suit.Bastos)) ||
                      (number == 7 && (suit == Suit.Espadas || suit == Suit.Oros)) ||
                      number == 3 ||
                      (number == 7 && (suit == Suit.Copas || suit == Suit.Bastos)))
                     ? CardRarity.Rara
                     : CardRarity.Comun;
            Name = $"{number} de {suit}";
            Id = $"{number}_{suit}";
            Modifier = null;
        }

        public CardModel(
            string id,
            string name,
            CardFamily family,
            CardRarity rarity,
            Suit? suit = null,
            int number = 0,
            int basePower = 0,
            bool countsForEnvit = false,
            int envitValue = 0,
            ICardModifier modifier = null)
        {
            Id = id ?? string.Empty;
            Name = name ?? string.Empty;
            Family = family;
            Rarity = rarity;
            HasSuit = suit.HasValue;
            Suit = suit ?? Suit.Oros;
            Number = number;
            BasePower = basePower;
            CountsForEnvit = countsForEnvit;
            EnvitValue = countsForEnvit ? (envitValue > 0 ? envitValue : number) : 0;
            IsSpecial = true;
            Modifier = modifier;
        }

        // Copia con otro palo para el envit (WithEnvitSuit).
        private CardModel(CardModel source, Suit envitSuit)
        {
            Id = source.Id;
            Name = source.Name;
            Family = source.Family;
            Rarity = source.Rarity;
            HasSuit = source.HasSuit;
            Suit = source.Suit;
            Number = source.Number;
            BasePower = source.BasePower;
            CountsForEnvit = source.CountsForEnvit;
            EnvitValue = source.EnvitValue;
            IsSpecial = source.IsSpecial;
            Modifier = source.Modifier;
            paintedSuit = envitSuit;
        }

        /// <summary>
        /// La misma carta con otro palo solo para el envit (Rotulador permanente): su palo real, su fuerza en las bazas
        /// y su nombre no cambian. Una carta sin palo se devuelve tal cual.
        /// </summary>
        public CardModel WithEnvitSuit(Suit envitSuit) => HasSuit ? new CardModel(this, envitSuit) : this;

        public string Id { get; }
        public string Name { get; }
        public CardFamily Family { get; }
        public CardRarity Rarity { get; }
        public bool HasSuit { get; }
        public Suit Suit { get; }
        public int Number { get; }
        public int BasePower { get; }
        public bool CountsForEnvit { get; }
        public int EnvitValue { get; }
        public bool IsSpecial { get; }
        public ICardModifier Modifier { get; }

        private readonly Suit? paintedSuit;

        /// <summary>Palo con el que cuenta para el envit: el real, salvo si se ha pintado de otro (WithEnvitSuit).</summary>
        public Suit EnvitSuit => paintedSuit ?? Suit;

        /// <summary>Tiene el palo del envit cambiado (Rotulador permanente).</summary>
        public bool IsPainted => paintedSuit.HasValue && paintedSuit.Value != Suit;

        public override string ToString() => IsSpecial ? $"[{Family}:{Rarity}] {Name} ({Id})" : $"{Number} de {Suit}";
    }
}
