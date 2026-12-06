using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// Conjunto SET_EXODIA (5 piezas): Cabeza, Brazo Izquierdo, Brazo Derecho, Pierna Izquierda y Pierna Derecha.
    /// Cada pieza tiene fuerza 0, sin palo y no cuenta para el envit.
    /// Al jugar las 5 piezas distintas durante un mismo duelo, ganas el duelo inmediatamente sin importar el marcador.
    /// </summary>
    public sealed class ExodiaPieceModifier : CardModifierBase
    {
        public const string SetId = "SET_EXODIA";
        public const string HeadId = "SPC_EXODIA_HEAD";
        public const string LeftArmId = "SPC_EXODIA_ARM_L";
        public const string RightArmId = "SPC_EXODIA_ARM_R";
        public const string LeftLegId = "SPC_EXODIA_LEG_L";
        public const string RightLegId = "SPC_EXODIA_LEG_R";

        public ExodiaPieceModifier(string pieceId, string pieceDisplayName) : base(
            pieceId,
            pieceDisplayName,
            "Pieza de Exodia (Fuerza 0, sin palo). Juega las 5 piezas distintas durante el duelo para ganar inmediatamente.")
        {
        }

        public override void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
            if (context == null) return;

            int count = context.RecordExodiaPiece(selfSide, Id);
            if (context.HasCompletedExodia(selfSide))
            {
                context.ScoreBoard?.SetInstantWin(selfSide);
                result = new TrickResult(
                    winner: selfSide,
                    isTie: false,
                    specialMessage: "¡EXODIA EL PROHIBIDO! ¡Has reunido las 5 piezas: victoria instantánea del duelo!",
                    instantMatchOver: true,
                    matchWinner: selfSide);
            }
            else
            {
                result = new TrickResult(
                    result.Winner,
                    result.IsTie,
                    $"Exodia: pieza registrada ({count}/5).",
                    result.InstantMatchOver,
                    result.MatchWinner);
            }
        }
    }
}
