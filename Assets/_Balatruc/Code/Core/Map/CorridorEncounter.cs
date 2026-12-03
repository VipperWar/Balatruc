namespace Balatruc.Core.Map
{
    /// <summary>Qué hay en un pasillo (modo RoomCorridorRoom). Valores fijos: se guardan en la partida.</summary>
    public enum CorridorEncounter
    {
        /// <summary>Pasillo vacío: solo se recorre.</summary>
        None = 0,
        /// <summary>Duelo de Truc contra un NPC.</summary>
        Combat = 1
    }
}
