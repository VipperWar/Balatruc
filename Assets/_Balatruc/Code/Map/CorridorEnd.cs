namespace Balatruc.Map
{
    /// <summary>
    /// Extremo de un pasillo. Todos los pasillos se montan a lo largo del eje X: Start a la izquierda (−X) y End a la
    /// derecha (+X). Qué sala hay en cada extremo lo dice CorridorController.RoomAt: normalmente Start = fromId,
    /// pero en los pasillos hacia el oeste se invierte, para que la sala del oeste quede a la izquierda.
    /// </summary>
    public enum CorridorEnd
    {
        Start,
        End
    }
}
