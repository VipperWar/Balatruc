namespace Balatruc.Core.Map
{
    /// <summary>
    /// Cómo se recorre un piso. Los dos modos usan el mismo FloorMap (misma semilla → mismas salas);
    /// solo cambia cómo se presenta cada conexión. Los valores son fijos porque se guardan (RunState, PlayerPrefs).
    /// </summary>
    public enum MapLayoutMode
    {
        /// <summary>Estilo Isaac: al cruzar una puerta se aparece en la sala vecina. Los duelos están en salas.</summary>
        RoomToRoom = 0,

        /// <summary>Estilo Darkest Dungeon: cada conexión es un pasillo. Los duelos están en los pasillos.</summary>
        RoomCorridorRoom = 1
    }
}
