using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// DEP_XAVI_INIESTA: Xavi e Iniesta · Tiki-Taka.
    /// Si tu siguiente carta jugada en esta mano es de Deportes, sube 2 niveles (+20).
    /// </summary>
    public sealed class XaviIniestaModifier : CardModifierBase
    {
        public const string CardId = "DEP_XAVI_INIESTA";
        public const int NextDeporteBonus = 2 * TrucPowerTable.PowerPerLevel;

        public XaviIniestaModifier() : base(
            CardId,
            "Xavi e Iniesta · Tiki-Taka",
            "Si tu siguiente carta en esta mano es de Deportes, sube 2 niveles.")
        {
        }

        public override void OnTrucResolved(CardModel self, CardModel opponentCard, int selfSide, TrucContext context, ref TrucResult result)
        {
            if (context != null)
            {
                context.SetPendingFamilyPowerBonus(selfSide, CardFamily.Deportes, NextDeporteBonus);
                result = new TrucResult(
                    result.Winner,
                    result.IsTie,
                    "Xavi e Iniesta: asistencia lista (+2 niveles si tu siguiente carta es de Deportes).",
                    result.InstantMatchOver,
                    result.MatchWinner);
            }
        }
    }
}
