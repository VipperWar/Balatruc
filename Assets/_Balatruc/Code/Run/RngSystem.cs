namespace Balatruc.Run
{
    /// <summary>
    /// Sistemas con su propio SeededRng. Los valores son fijos: cambiarlos cambia todas las runs
    /// generadas con una semilla (y la consola de mapas usa Map = 0).
    /// </summary>
    public enum RngSystem
    {
        Map = 0,
        Loot = 1,
        Shuffle = 2
    }
}
