using Balatruc.Core.Common;
using Balatruc.Data;
using Balatruc.Core.Map;
using Balatruc.Rewards;
using Balatruc.Run;

namespace Balatruc.Map
{
    /// <summary>
    /// Cartas que se eligen al ganar un duelo de la expedición, además de los garbanzos:
    ///   · Rival normal: 1 carta entre 3.
    ///   · Guardián: 1 sobre entre 3, del que te quedas 1 de sus 3 cartas.
    ///   · Jefe: 1 sobre entre 3, con sus 3 cartas.
    /// En el tutorial no hay: lo de allí no pasa a la colección (GDD 6.1).
    /// </summary>
    public static class DuelCardRewards
    {
        public static RewardSetup For(DuelKind kind, string encounterKey)
        {
            var run = RunManager.Instance;
            if (run == null || run.State == null || run.State.tutorial) return null;

            int seed = SeededRng.Derive(run.State.seed, run.State.floorIndex, KeyNumber(encounterKey));
            switch (kind)
            {
                case DuelKind.Guardian: return RewardSetup.CreateBoosterChoice(cardsToPickFromPack: 1, seed: seed);
                case DuelKind.Boss: return RewardSetup.CreateBoosterChoice(seed: seed);
                default: return RewardSetup.CreateCardChoice(seed: seed);
            }
        }

        // string.GetHashCode puede cambiar entre plataformas: mismo duelo y misma semilla, mismas cartas.
        private static int KeyNumber(string key)
        {
            int number = 17;
            if (key != null)
                foreach (char c in key) number = unchecked(number * 31 + c);
            return number;
        }
    }
}
