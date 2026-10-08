using UnityEngine;

namespace CraftCards
{
    [CreateAssetMenu(fileName = "NewDamageEffect", menuName = "CraftCards/Effects/Damage Effect")]
    public class DamageEffect : CardEffectSO
    {
        public int damageAmount = 5;

        public override void Execute(GameObject source, GameObject target)
        {
            Debug.Log($"[DamageEffect] Dealing {damageAmount} damage to {target?.name ?? "Nothing"}");
            // Implement actual health reduction logic here
        }
    }
}
