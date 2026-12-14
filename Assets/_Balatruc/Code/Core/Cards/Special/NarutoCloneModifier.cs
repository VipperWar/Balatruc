using System;
using System.Collections.Generic;
using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// KING_NARUTO_CLONE: Naruto · Clones de Sombra (Rey pasivo).
    /// La carta de menor nivel base de tu mano copia el nivel base de la carta de mayor nivel base,
    /// siempre que ambas sean de Anime (si no hay al menos 2 cartas de Anime en la mano no hace nada).
    /// </summary>
    public sealed class NarutoCloneModifier : CardModifierBase
    {
        public const string CardId = "KING_NARUTO_CLONE";

        public NarutoCloneModifier() : base(
            CardId,
            "Naruto · Clones de Sombra",
            "Rey pasivo: la carta de menor nivel base de tu mano copia el nivel base de la de mayor nivel base si ambas son de Anime.")
        {
        }

        public static bool TryGetCopiedBasePower(IReadOnlyList<CardModel> hand, CardModel targetCard, out int copiedBasePower)
        {
            copiedBasePower = 0;
            if (hand == null || hand.Count < 2 || targetCard == null) return false;

            if (!TryResolveClonePair(hand, out CardModel minCard, out CardModel maxCard, out int minPower, out int maxPower))
                return false;

            bool isSameCard = ReferenceEquals(targetCard, minCard) ||
                (string.Equals(targetCard.Id, minCard.Id, StringComparison.OrdinalIgnoreCase) &&
                 TrucPowerTable.GetPower(targetCard) == minPower);

            if (!isSameCard) return false;

            copiedBasePower = maxPower;
            return true;
        }

        public static bool TryResolveClonePair(
            IReadOnlyList<CardModel> hand,
            out CardModel minCard,
            out CardModel maxCard,
            out int minPower,
            out int maxPower)
        {
            minCard = null;
            maxCard = null;
            minPower = int.MaxValue;
            maxPower = int.MinValue;

            if (hand == null || hand.Count < 2) return false;

            int animeCount = 0;
            for (int i = 0; i < hand.Count; i++)
            {
                CardModel c = hand[i];
                if (c == null) continue;
                if (c.Family == CardFamily.Anime) animeCount++;

                int p = TrucPowerTable.GetPower(c);
                if (p < minPower || (p == minPower && (minCard == null || (minCard.Family != CardFamily.Anime && c.Family == CardFamily.Anime))))
                {
                    minPower = p;
                    minCard = c;
                }

                if (p > maxPower || (p == maxPower && (maxCard == null || (maxCard.Family != CardFamily.Anime && c.Family == CardFamily.Anime))))
                {
                    maxPower = p;
                    maxCard = c;
                }
            }

            if (animeCount < 2 || minCard == null || maxCard == null || ReferenceEquals(minCard, maxCard))
                return false;

            if (minCard.Family != CardFamily.Anime || maxCard.Family != CardFamily.Anime)
                return false;

            if (maxPower <= minPower)
                return false;

            return true;
        }

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrucContext context, int currentPower)
        {
            if (self == null || context == null) return currentPower;

            IReadOnlyList<CardModel> hand = context.GetInitialHand(selfSide);
            if (TryGetCopiedBasePower(hand, self, out int copiedBasePower))
            {
                int basePower = TrucPowerTable.GetPower(self);
                int delta = copiedBasePower - basePower;
                if (delta > 0)
                {
                    return currentPower + delta;
                }
            }

            return currentPower;
        }
    }
}
