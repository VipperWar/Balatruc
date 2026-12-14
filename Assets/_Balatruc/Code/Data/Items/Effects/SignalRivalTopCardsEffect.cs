using System;
using System.Collections.Generic;
using Balatruc.Core.Cards;

namespace Balatruc.Data
{
    /// <summary>
    /// Seña de las cartas grandes (Pau, el de las señas): en el duelo, dice cuáles de las cartas grandes del Truc lleva
    /// el rival en esta mano (as de espadas, as de bastos, 7 de espadas y 7 de oros), o que no lleva ninguna. Como
    /// las señas entre compañeros. Solo se puede usar dentro de un duelo (IItemContext.CurrentDuel).
    /// </summary>
    [Serializable, TypeLabel("Seña de las cartas grandes del rival")]
    public sealed class SignalRivalTopCardsEffect : IItemEffect, IItemUseCondition
    {
        // De mayor a menor, como se nombran en la seña.
        private static readonly (Suit suit, int number, string name)[] TopCards =
        {
            (Suit.Espadas, 1, "el as de espadas"),
            (Suit.Bastos, 1, "el as de bastos"),
            (Suit.Espadas, 7, "el 7 de espadas"),
            (Suit.Oros, 7, "el 7 de oros"),
        };

        public bool CanApply(IItemContext context) => context.CurrentDuel != null;

        public void Apply(IItemContext context)
        {
            var duel = context.CurrentDuel;
            if (duel == null) return;
            duel.Announce(Signal(duel.RivalHand));
        }

        /// <summary>El mensaje de la seña para la mano del rival.</summary>
        public static string Signal(IReadOnlyList<CardModel> rivalHand)
        {
            var found = new List<string>();
            foreach (var (suit, number, name) in TopCards)
            {
                if (rivalHand == null) break;
                foreach (var card in rivalHand)
                {
                    if (card == null || card.IsSpecial || !card.HasSuit) continue;
                    if (card.Suit == suit && card.Number == number)
                    {
                        found.Add(name);
                        break;
                    }
                }
            }

            if (found.Count == 0) return "Pau niega con la cabeza: el rival no lleva ninguna carta grande.";
            string list = found.Count == 1
                ? found[0]
                : string.Join(", ", found.GetRange(0, found.Count - 1)) + " y " + found[found.Count - 1];
            return $"Pau te hace una seña: el rival lleva {list}.";
        }
    }
}
