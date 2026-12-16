namespace Balatruc.Data
{
    /// <summary>
    /// Efecto que no siempre se puede usar (por ejemplo, la Ristra de petardos sin un duelo cerca).
    /// Si algún efecto de un activo dice que no, el activo no se usa ni se gasta la carga: el recuadro tiembla
    /// (RunInventory.UseResult.Unavailable). Solo cuenta para activos y acompañantes.
    /// </summary>
    public interface IItemUseCondition
    {
        bool CanApply(IItemContext context);
    }
}
