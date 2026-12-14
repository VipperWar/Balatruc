using System;
using System.Reflection;
using UnityEngine;

namespace Balatruc.Data
{
    /// <summary>
    /// Mensajes de consola de los objetos, todos con el prefijo «[Objetos]» para filtrarlos: qué se usa, qué efectos se
    /// aplican, por qué no se puede usar algo y qué ha pasado. Solo en el editor y en builds de desarrollo
    /// (<see cref="Enabled"/>).
    /// </summary>
    public static class ItemLog
    {
        public const string Prefix = "[Objetos]";

        /// <summary>Se escriben los mensajes (editor y builds de desarrollo).</summary>
        public static bool Enabled => Debug.isDebugBuild;

        /// <summary>Un mensaje suelto: «[Objetos] mensaje».</summary>
        public static void Info(string message)
        {
            if (Enabled) Debug.Log($"{Prefix} {message}");
        }

        /// <summary>Algo que no se ha podido hacer, con el motivo.</summary>
        public static void Denied(string itemName, string reason)
        {
            if (Enabled) Debug.Log($"{Prefix} ✗ {itemName}: no se usa. {reason}");
        }

        /// <summary>Un efecto de un objeto que actúa: «[Objetos]   · Hucha de cerdito → Interés...: +3 garbanzos».</summary>
        public static void Effect(string itemName, IItemEffect effect, string what)
        {
            if (Enabled) Debug.Log($"{Prefix}   · {itemName} → {LabelOf(effect)}: {what}");
        }

        /// <summary>Nombre del efecto en el inspector ([TypeLabel]) o el de su clase.</summary>
        public static string LabelOf(object effect)
        {
            if (effect == null) return "(efecto vacío)";
            Type type = effect.GetType();
            var label = type.GetCustomAttribute<TypeLabelAttribute>();
            return label != null ? label.Label : type.Name;
        }
    }
}
