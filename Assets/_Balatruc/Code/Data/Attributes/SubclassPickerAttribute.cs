using UnityEngine;

namespace Balatruc.Data
{
    /// <summary>
    /// En un campo [SerializeReference] (o una lista), muestra en el inspector un desplegable para elegir
    /// la clase concreta: todas las que implementan el tipo del campo. El dibujo lo hace SubclassPickerDrawer (Editor).
    /// </summary>
    public sealed class SubclassPickerAttribute : PropertyAttribute
    {
    }
}
