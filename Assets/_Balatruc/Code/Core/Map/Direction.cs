namespace Balatruc.Core.Map
{
    /// <summary>
    /// Las 4 direcciones de puerta. Con la cámara mirando hacia +Z (inclinada en X):
    /// North = fondo de la sala (arriba en pantalla), South = primer plano (abajo),
    /// East = derecha, West = izquierda.
    /// </summary>
    public enum Direction
    {
        North,
        South,
        East,
        West
    }
}
