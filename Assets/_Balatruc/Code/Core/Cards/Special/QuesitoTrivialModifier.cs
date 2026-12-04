using System.Collections.Generic;
using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// KING_QUESITO_TRIVIAL: Maestro del Conocimiento (Rey Pasivo).
    /// Otorga +2 puntos al Envit por cada familia diferente jugada en la mano.
    /// </summary>
    public sealed class QuesitoTrivialModifier : CardModifierBase
    {
        public const string CardId = "KING_QUESITO_TRIVIAL";
        public const int BonusPerFamily = 2;

        public QuesitoTrivialModifier() : base(
            CardId,
            "Quesito Trivial · Sabiduría Enciclopédica",
            "Rey Pasivo: Otorga +2 puntos de Envit por cada familia distinta de cartas jugada en la mano.")
        {
        }

        public override int ModifyEnvitPoints(CardModel self, int selfSide, TrickContext context, int currentPoints)
        {
            if (context == null) return currentPoints;

            var played = context.GetPlayedCards(selfSide);
            if (played == null || played.Count == 0)
            {
                return currentPoints + BonusPerFamily;
            }

            var uniqueFamilies = new HashSet<CardFamily>();
            for (int i = 0; i < played.Count; i++)
            {
                uniqueFamilies.Add(played[i].Family);
            }

            int bonus = uniqueFamilies.Count * BonusPerFamily;
            return currentPoints + bonus;
        }
    }
}
