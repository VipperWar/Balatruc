using System.Collections.Generic;
using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// KING_TRAGAPERRAS: Rey pasivo. Tras fijar tus tres cartas de reparto, si dos comparten fuerza base
    /// prepara +10 de fuerza (+1 escalón) para tu primera carta; si las tres coinciden, prepara +20 (+2 escalones).
    /// </summary>
    public sealed class TragaperrasModifier : CardModifierBase
    {
        public const string CardId = "KING_TRAGAPERRAS";
        public const int PairBonus = 10;
        public const int JackpotBonus = 20;

        public TragaperrasModifier() : base(
            CardId,
            "Máquina tragaperras · Línea premiada",
            "Rey pasivo: si 2 cartas de tu reparto comparten nivel base, tu primera carta sube 1 nivel; si coinciden las 3, sube 2 niveles.")
        {
        }

        public int EvaluateHandAndGrantBonus(IReadOnlyList<CardModel> hand, int selfSide, TrucContext context)
        {
            if (hand == null || hand.Count < 2) return 0;

            var counts = new Dictionary<int, int>();
            int maxMatches = 0;

            for (int i = 0; i < hand.Count; i++)
            {
                var card = hand[i];
                if (card == null || card.BasePower <= 0) continue; // Excluye cartas sin fuerza comparable (ej. Exodia)

                counts.TryGetValue(card.BasePower, out int c);
                c++;
                counts[card.BasePower] = c;
                if (c > maxMatches) maxMatches = c;
            }

            int bonus = 0;
            if (maxMatches >= 3) bonus = JackpotBonus;
            else if (maxMatches == 2) bonus = PairBonus;

            if (bonus > 0 && context != null)
            {
                context.SetPendingPowerBonus(selfSide, bonus);
            }

            return bonus;
        }
    }
}
