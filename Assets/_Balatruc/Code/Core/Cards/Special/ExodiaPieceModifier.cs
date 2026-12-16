using System;
using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// Exodia El Prohibido (carta única evolutiva con 5 fases durante el duelo).
    /// Tiene nivel 0, sin palo y no cuenta para el envit.
    /// Cada vez que se juega avanza visual y lógicamente por sus 5 piezas en orden:
    /// Pierna Izquierda -> Pierna Derecha -> Brazo Izquierdo -> Brazo Derecho -> Cabeza.
    /// Al jugar la 5.ª pieza (Cabeza), ganas el duelo inmediatamente sin importar el marcador.
    /// </summary>
    public sealed class ExodiaPieceModifier : CardModifierBase
    {
        public const string SetId = "SET_EXODIA";
        public const string CardId = "SPC_EXODIA_HEAD";
        public const string HeadId = CardId;
        public const int TotalStages = 5;

        private static readonly string[] StageNames =
        {
            "Pierna Izquierda",
            "Pierna Derecha",
            "Brazo Izquierdo",
            "Brazo Derecho",
            "Cabeza del Prohibido"
        };

        public ExodiaPieceModifier() : base(
            CardId,
            "Exodia El Prohibido",
            "Nivel 0, sin palo. Avanza una pieza cada vez que la juegas en el duelo (Pierna Izq., Pierna Der., Brazo Izq., Brazo Der., Cabeza). Al jugar la 5.ª pieza, ganas la partida al instante.")
        {
        }

        public static bool IsExodiaId(string id)
        {
            return !string.IsNullOrWhiteSpace(id) &&
                   string.Equals(id.Trim(), CardId, StringComparison.OrdinalIgnoreCase);
        }

        public static int ClampStageIndex(int progress)
        {
            if (progress < 0) return 0;
            if (progress >= TotalStages) return TotalStages - 1;
            return progress;
        }

        public static string GetStageName(int stageIndex)
        {
            return StageNames[ClampStageIndex(stageIndex)];
        }

        public static string GetDisplayNameForStage(int stageIndex)
        {
            int idx = ClampStageIndex(stageIndex);
            return idx >= TotalStages - 1
                ? "Exodia El Prohibido"
                : $"Exodia · {StageNames[idx]}";
        }

        public override void OnTrucResolved(CardModel self, CardModel opponentCard, int selfSide, TrucContext context, ref TrucResult result)
        {
            if (context == null) return;

            int count = context.AdvanceExodiaProgress(selfSide);
            if (context.HasCompletedExodia(selfSide))
            {
                context.ScoreBoard?.SetInstantWin(selfSide);
                result = new TrucResult(
                    winner: selfSide,
                    isTie: false,
                    specialMessage: "¡EXODIA EL PROHIBIDO! ¡Has completado las 5 piezas: victoria instantánea del duelo!",
                    instantMatchOver: true,
                    matchWinner: selfSide);
            }
            else
            {
                string pieceName = GetStageName(count - 1);
                result = new TrucResult(
                    result.Winner,
                    result.IsTie,
                    $"Exodia: {pieceName} ({count}/{TotalStages}).",
                    result.InstantMatchOver,
                    result.MatchWinner);
            }
        }
    }
}
