#if ODIN_INSPECTOR
using Sirenix.OdinInspector;
#endif
using UnityEngine;

namespace Balatruc.Data
{
    /// <summary>
    /// Mejora concreta; contendrá un ICardModifier polimórfico.
    /// </summary>
    [CreateAssetMenu(fileName = "NewModifierDefinition", menuName = "Balatruc/Modifier Definition")]
#if ODIN_INSPECTOR
    public sealed class ModifierDefinition : SerializedScriptableObject
#else
    // TODO: quitar el fallback cuando Odin esté importado.
    public sealed class ModifierDefinition : ScriptableObject
#endif
    {
        // TODO: implementar
    }
}
