namespace Balatruc.Core.Truc
{
    /// <summary>
    /// Configuración del combate: pedres objetivo, efecto del joc fora, reglas especiales de jefe.
    /// </summary>
    public sealed class MatchRules
    {
        public int TargetScore { get; }
        public int BaseTrucPoints { get; }
        public int TrucPoints { get; }
        public int RetrucPoints { get; }
        public int QuatreValPoints { get; }
        public int EnvitPoints { get; }
        public int TornePoints { get; }

        public MatchRules(
            int targetScore = 15,
            int baseTrucPoints = 1,
            int trucPoints = 2,
            int retrucPoints = 3,
            int quatreValPoints = 4,
            int envitPoints = 2,
            int tornePoints = 3)
        {
            if (targetScore <= 0) throw new System.ArgumentOutOfRangeException(nameof(targetScore));
            if (baseTrucPoints <= 0 || trucPoints <= baseTrucPoints ||
                retrucPoints <= trucPoints || quatreValPoints <= retrucPoints ||
                envitPoints <= 0 || tornePoints <= envitPoints)
                throw new System.ArgumentException("Los valores de apuesta deben ser positivos y crecientes.");

            TargetScore = targetScore;
            BaseTrucPoints = baseTrucPoints;
            TrucPoints = trucPoints;
            RetrucPoints = retrucPoints;
            QuatreValPoints = quatreValPoints;
            EnvitPoints = envitPoints;
            TornePoints = tornePoints;
        }

        public static MatchRules Default => new MatchRules();

        public int PointsFor(TrucLevel level) => level switch
        {
            TrucLevel.None => BaseTrucPoints,
            TrucLevel.Truc => TrucPoints,
            TrucLevel.Retruc => RetrucPoints,
            TrucLevel.QuatreVal => QuatreValPoints,
            TrucLevel.JocFora => QuatreValPoints,
            _ => throw new System.ArgumentOutOfRangeException(nameof(level))
        };

        public int PointsFor(EnvitLevel level) => level switch
        {
            EnvitLevel.None => BaseTrucPoints,
            EnvitLevel.Envit => EnvitPoints,
            EnvitLevel.Torne => TornePoints,
            EnvitLevel.Falta => throw new System.ArgumentOutOfRangeException(nameof(level), "Falta no forma parte de esta variante."),
            _ => throw new System.ArgumentOutOfRangeException(nameof(level))
        };
    }
}
