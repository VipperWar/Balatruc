using System;
using System.Collections.Generic;
using Balatruc.Core.Cards;

namespace Balatruc.Data
{
    /// <summary>
    /// Enterrar una carta (Trufa): en tu turno, eliges una carta de tu mano y Trufa la entierra. En su lugar robas otra
    /// del mazo (para seguir con tres) y la enterrada vuelve en la mano siguiente, en lugar de una de las que te
    /// repartan. Si el duelo acaba antes, se pierde. Si cancelas la elección, no se gasta el uso.
    /// </summary>
    [Serializable, TypeLabel("Enterrar una carta para la mano siguiente")]
    public sealed class BuryCardForNextHandEffect : IItemEffect, IItemUseCondition
    {
        public bool CanApply(IItemContext context)
        {
            var duel = context.CurrentDuel;
            return duel != null && duel.CanSetAsideCard && duel.PlayerHand.Count > 0;
        }

        public void Apply(IItemContext context)
        {
            var duel = context.CurrentDuel;
            if (duel == null) return;

            var hand = new List<CardModel>(duel.PlayerHand); // los índices de la elección son los de este momento
            duel.ChooseCard("Trufa olisquea tu mano. ¿Qué carta entierra?", hand, index =>
            {
                if (index < 0 || index >= hand.Count || !duel.SetAsideCardForNextHand(index))
                {
                    context.RefundCompanionUse(); // no ha llegado a enterrar nada
                    if (index < 0) duel.Announce("Trufa se vuelve a tumbar.");
                    return;
                }

                duel.Announce($"Trufa entierra {CardNames.WithArticle(hand[index])} y te trae otra carta. " +
                              "La enterrada vuelve en la mano siguiente.");
            });
        }
    }
}
