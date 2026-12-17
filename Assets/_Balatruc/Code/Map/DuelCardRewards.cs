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
    /// En el tutorial los dos duelos dan sobre, y lo elegido pasa a la colección:
    ///   · Duelo de la abuela (Normal): como el guardián, 1 sobre entre 3 y te quedas 1 de sus 3 cartas.
    ///   · Práctica (Boss): como el jefe, 1 sobre entre 3 con sus 3 cartas.
    /// </summary>
    public static class DuelCardRewards
    {
        public static RewardSetup For(DuelKind kind, string encounterKey)
        {
            var run = RunManager.Instance;
            if (run == null || run.State == null) return null;

            int seed = SeededRng.Derive(run.State.seed, run.State.floorIndex, KeyNumber(encounterKey));
            if (run.State.tutorial)
            {
                return kind == DuelKind.Boss
                    ? RewardSetup.CreateBoosterChoice(seed: seed)
                    : RewardSetup.CreateBoosterChoice(cardsToPickFromPack: 1, seed: seed);
            }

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
