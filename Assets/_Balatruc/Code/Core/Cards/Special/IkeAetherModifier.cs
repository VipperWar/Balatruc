using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// ANI_IKE_AETHER: Ike · Éter.
    /// Los efectos sobre Ike valen el doble y los efectos sobre la carta rival valen la mitad.
    /// Ejemplo: si ambas cartas tienen +2 niveles, Ike pasa a +4 y el rival a +1.
    /// </summary>
    public sealed class IkeAetherModifier : CardModifierBase
    {
        public const string CardId = "ANI_IKE_AETHER";
        public const float SelfEffectMultiplier = 2f;
        public const float OpponentEffectMultiplier = 0.5f;

        public IkeAetherModifier() : base(
            CardId,
            "Ike · Éter",
            "Los efectos sobre Ike valen el doble y los efectos sobre la carta rival valen la mitad (si ambas cartas tienen +2 niveles, Ike pasa a +4 y el rival a +1).")
        {
        }
    }
}
