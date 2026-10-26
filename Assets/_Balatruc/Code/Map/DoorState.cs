namespace Balatruc.Map
{
    /// <summary>
    /// Estado de un hueco de puerta de una sala.
    /// </summary>
    public enum DoorState
    {
        /// <summary>No hay sala en esa dirección: se tapia.</summary>
        Wall,
        /// <summary>Se puede cruzar.</summary>
        Open,
        /// <summary>Entrada a la sala secreta: parece pared hasta que se revela.</summary>
        Hidden
    }
}
