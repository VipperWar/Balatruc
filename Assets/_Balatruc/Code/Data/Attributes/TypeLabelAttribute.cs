using System;

namespace Balatruc.Data
{
    /// <summary>Nombre con el que sale una clase en el desplegable de [SubclassPicker]. Sin él, el nombre de la clase.</summary>
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public sealed class TypeLabelAttribute : Attribute
    {
        public string Label { get; }

        public TypeLabelAttribute(string label)
        {
            Label = label;
        }
    }
}
