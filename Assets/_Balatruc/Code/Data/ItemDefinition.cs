#if ODIN_INSPECTOR
using Sirenix.OdinInspector;
#endif
using UnityEngine;

namespace Balatruc.Data
{
    /// <summary>
    /// Objeto de cofre: qué modificadores aplica y a qué carta.
    /// </summary>
    [CreateAssetMenu(fileName = "NewItemDefinition", menuName = "Balatruc/Item Definition")]
#if ODIN_INSPECTOR
    public sealed class ItemDefinition : SerializedScriptableObject
#else
    // TODO: quitar el fallback cuando Odin esté importado.
    public sealed class ItemDefinition : ScriptableObject
#endif
    {
        // TODO: implementar
    }
}
