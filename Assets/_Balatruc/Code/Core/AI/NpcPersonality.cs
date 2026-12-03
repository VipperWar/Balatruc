namespace Balatruc.Core.AI
{
    /// <summary>
    /// Parámetros puros: tasa de farol, agresividad, umbrales de envit.
    /// </summary>
    public sealed class NpcPersonality
    {
        public int MinPowerToAcceptTruc { get; }
        public int MinPowerToAcceptRetruc { get; }
        public int MinPowerToAcceptQuatreVal { get; }

        public NpcPersonality(
            int minPowerToAcceptTruc = 80,
            int minPowerToAcceptRetruc = 90,
            int minPowerToAcceptQuatreVal = 97)
        {
            MinPowerToAcceptTruc = minPowerToAcceptTruc;
            MinPowerToAcceptRetruc = minPowerToAcceptRetruc;
            MinPowerToAcceptQuatreVal = minPowerToAcceptQuatreVal;
        }

        public static NpcPersonality Default => new NpcPersonality();
    }
}
