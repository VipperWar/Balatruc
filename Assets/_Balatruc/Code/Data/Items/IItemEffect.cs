namespace Balatruc.Data
{
    /// <summary>
    /// Lo que hace un objeto. Cada tipo de efecto es una clase [Serializable] con sus parámetros (Items/Effects).
    /// ItemDefinition guarda una lista con [SerializeReference] y en el inspector se elige el tipo en un desplegable.
    /// Ojo: los assets guardan el nombre de la clase, así que renombrarla o moverla de namespace los rompe
    /// (añade [UnityEngine.Scripting.APIUpdating.MovedFrom] si hace falta).
    /// </summary>
    public interface IItemEffect
    {
        void Apply(IItemContext context);
    }
}
