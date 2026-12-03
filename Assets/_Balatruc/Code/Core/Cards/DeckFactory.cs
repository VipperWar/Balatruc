using System;
using System.Collections.Generic;
using Balatruc.Core.Common;

namespace Balatruc.Core.Cards
{
    /// <summary>
    /// Crea la baraja base de 22 cartas (3 a 7 de los cuatro palos + As de espadas + As de bastos).
    /// </summary>
    public static class DeckFactory
    {
        public const int BaseDeckSize = 22;

        /// <summary>
        /// Crea una baraja nueva con las 22 cartas reglamentarias del Truc valencià en orden determinista.
        /// </summary>
        public static List<CardModel> CreateBaseDeck()
        {
            var deck = new List<CardModel>(BaseDeckSize)
            {
                new CardModel(Suit.Espadas, 1),
                new CardModel(Suit.Bastos, 1)
            };

            Suit[] suits = { Suit.Oros, Suit.Copas, Suit.Espadas, Suit.Bastos };
            for (int number = 3; number <= 7; number++)
            {
                for (int s = 0; s < suits.Length; s++)
                {
                    deck.Add(new CardModel(suits[s], number));
                }
            }

            return deck;
        }

        /// <summary>
        /// Crea la baraja base de 22 cartas y la baraja con el generador de números aleatorios indicado.
        /// </summary>
        public static List<CardModel> CreateShuffledDeck(SeededRng rng)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            List<CardModel> deck = CreateBaseDeck();
            rng.Shuffle(deck);
            return deck;
        }
    }
}
