using UnityEngine;

namespace CraftCards
{
    /// <summary>
    /// Base class for all card gameplay effects (e.g. Damage, Heal, Draw).
    /// </summary>
    public abstract class CardEffectSO : ScriptableObject
    {
        public abstract void Execute(GameObject source, GameObject target);
    }
}
