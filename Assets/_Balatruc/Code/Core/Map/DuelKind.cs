namespace Balatruc.Core.Map
{
    /// <summary>
    /// Tipo de duelo de la expedición. Lo decide quien lanza el duelo (el pasillo, la sala del jefe o el tutorial)
    /// y sirve para la recompensa, la carga de los activos y los objetos que distinguen rivales.
    /// Los números no se cambian: pueden guardarse.
    /// </summary>
    public enum DuelKind
    {
        /// <summary>Rival normal de un pasillo.</summary>
        Normal = 0,

        /// <summary>Guardián del piso: el duelo del pasillo que entra en la salida (CorridorNode.guardian).</summary>
        Guardian = 1,

        /// <summary>Jefe del sector (sala Boss).</summary>
        Boss = 2
    }

    public static class DuelKindExtensions
    {
        /// <summary>Guardián o jefe: cargan 2 partes del activo (ActiveCharge.ForVictory) y no huyen de los objetos.</summary>
        public static bool IsGuardianOrBoss(this DuelKind kind) => kind == DuelKind.Guardian || kind == DuelKind.Boss;
    }
}
