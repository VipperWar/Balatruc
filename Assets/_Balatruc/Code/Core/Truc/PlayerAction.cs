namespace Balatruc.Core.Truc
{
    public enum PlayerActionType
    {
        PlayCard,
        CallEnvit,
        CallTruc,
        Accept,
        Reject,
        Raise,
        Fold
    }

    /// <summary>
    /// Comando del jugador o del NPC: jugar carta, envidar, trucar, aceptar, rechazar, subir, me'n vaig.
    /// </summary>
    public sealed class PlayerAction
    {
        private PlayerAction(PlayerActionType type, int side, int value)
        {
            Type = type;
            Side = side;
            Value = value;
        }

        public PlayerActionType Type { get; }
        public int Side { get; }
        /// <summary>Índice de carta, o nivel solicitado cuando la acción es una subida.</summary>
        public int Value { get; }

        public static PlayerAction PlayCard(int side, int cardIndex) => Create(PlayerActionType.PlayCard, side, cardIndex);
        public static PlayerAction CallEnvit(int side) => Create(PlayerActionType.CallEnvit, side, (int)EnvitLevel.Envit);
        public static PlayerAction CallEnvit(int side, EnvitLevel level) => Create(PlayerActionType.CallEnvit, side, (int)level);
        public static PlayerAction CallTruc(int side) => Create(PlayerActionType.CallTruc, side, 0);
        public static PlayerAction Accept(int side) => Create(PlayerActionType.Accept, side, 0);
        public static PlayerAction Reject(int side) => Create(PlayerActionType.Reject, side, 0);
        public static PlayerAction Raise(int side, int level) => Create(PlayerActionType.Raise, side, level);
        public static PlayerAction Fold(int side) => Create(PlayerActionType.Fold, side, 0);

        private static PlayerAction Create(PlayerActionType type, int side, int value)
        {
            if (side != ScoreBoard.Player && side != ScoreBoard.Opponent)
                throw new System.ArgumentOutOfRangeException(nameof(side));
            if ((type == PlayerActionType.PlayCard || type == PlayerActionType.Raise) && value < 0)
                throw new System.ArgumentOutOfRangeException(nameof(value));
            return new PlayerAction(type, side, value);
        }
    }
}
