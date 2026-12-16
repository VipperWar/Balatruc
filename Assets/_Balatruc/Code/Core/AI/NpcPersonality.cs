using System;

namespace Balatruc.Core.AI
{
    /// <summary>
    /// Parámetros inmutables de personalidad y dificultad de una IA de Truc.
    /// Al ser inmutable, garantiza que el rival mantenga exactamente la misma dificultad
    /// durante toda la partida, pudiendo escalar entre combates distintos.
    /// </summary>
    public sealed class NpcPersonality
    {
        public NpcDifficulty Difficulty { get; }

        // Umbrales clásicos por potencia de carta (compatibilidad y respuestas rápidas)
        public int MinPowerToAcceptTruc { get; }
        public int MinPowerToAcceptRetruc { get; }
        public int MinPowerToAcceptQuatreVal { get; }

        // Umbrales para iniciar/subir apuestas por valor real
        public double MinStrengthToCallTruc { get; }
        public double MinStrengthToRaiseTruc { get; }
        public double MinStrengthToAcceptTruc { get; }
        public int MinEnvitToCall { get; }
        public int MinEnvitToAccept { get; }
        public int MinEnvitToTorne { get; }

        // Engaño, táctica y lectura del rival (0..1)
        public double BluffRate { get; }
        public double BluffQuality { get; }
        public double SlowPlayRate { get; }
        public double CardPlaySkill { get; }
        public double PlayerReadWeight { get; }
        public double ScoreAwareness { get; }
        public double ThresholdJitter { get; }

        public NpcPersonality(
            int minPowerToAcceptTruc = 80,
            int minPowerToAcceptRetruc = 90,
            int minPowerToAcceptQuatreVal = 100,
            NpcDifficulty difficulty = NpcDifficulty.Standard,
            double minStrengthToCallTruc = 0.66,
            double minStrengthToRaiseTruc = 0.80,
            double minStrengthToAcceptTruc = 0.48,
            int minEnvitToCall = 27,
            int minEnvitToAccept = 25,
            int minEnvitToTorne = 30,
            double bluffRate = 0.16,
            double bluffQuality = 0.55,
            double slowPlayRate = 0.15,
            double cardPlaySkill = 0.70,
            double playerReadWeight = 0.25,
            double scoreAwareness = 0.50,
            double thresholdJitter = 0.06)
        {
            Difficulty = difficulty;
            MinPowerToAcceptTruc = minPowerToAcceptTruc;
            MinPowerToAcceptRetruc = minPowerToAcceptRetruc;
            MinPowerToAcceptQuatreVal = minPowerToAcceptQuatreVal;

            MinStrengthToCallTruc = Clamp01(minStrengthToCallTruc);
            MinStrengthToRaiseTruc = Clamp01(minStrengthToRaiseTruc);
            MinStrengthToAcceptTruc = Clamp01(minStrengthToAcceptTruc);
            MinEnvitToCall = Math.Max(0, Math.Min(33, minEnvitToCall));
            MinEnvitToAccept = Math.Max(0, Math.Min(33, minEnvitToAccept));
            MinEnvitToTorne = Math.Max(0, Math.Min(33, minEnvitToTorne));

            BluffRate = Clamp01(bluffRate);
            BluffQuality = Clamp01(bluffQuality);
            SlowPlayRate = Clamp01(slowPlayRate);
            CardPlaySkill = Clamp01(cardPlaySkill);
            PlayerReadWeight = Clamp01(playerReadWeight);
            ScoreAwareness = Clamp01(scoreAwareness);
            ThresholdJitter = Math.Max(0.0, Math.Min(0.20, thresholdJitter));
        }

        /// <summary>Nivel 1 (Tutorial / primeros combates): directo, comete pequeños fallos tácticos, pocos faroles y no lee al rival.</summary>
        public static NpcPersonality Novice => new NpcPersonality(
            minPowerToAcceptTruc: 70,
            minPowerToAcceptRetruc: 85,
            minPowerToAcceptQuatreVal: 95,
            difficulty: NpcDifficulty.Novice,
            minStrengthToCallTruc: 0.78,
            minStrengthToRaiseTruc: 0.90,
            minStrengthToAcceptTruc: 0.38,
            minEnvitToCall: 29,
            minEnvitToAccept: 24,
            minEnvitToTorne: 32,
            bluffRate: 0.05,
            bluffQuality: 0.20,
            slowPlayRate: 0.0,
            cardPlaySkill: 0.30,
            playerReadWeight: 0.0,
            scoreAwareness: 0.15,
            thresholdJitter: 0.05);

        /// <summary>Nivel 2 (Combates intermedios): juego sólido, inicia apuestas con criterio, faroles moderados y algo de engaño.</summary>
        public static NpcPersonality Standard => new NpcPersonality(
            minPowerToAcceptTruc: 80,
            minPowerToAcceptRetruc: 90,
            minPowerToAcceptQuatreVal: 100,
            difficulty: NpcDifficulty.Standard,
            minStrengthToCallTruc: 0.66,
            minStrengthToRaiseTruc: 0.80,
            minStrengthToAcceptTruc: 0.48,
            minEnvitToCall: 27,
            minEnvitToAccept: 26,
            minEnvitToTorne: 30,
            bluffRate: 0.14,
            bluffQuality: 0.55,
            slowPlayRate: 0.12,
            cardPlaySkill: 0.70,
            playerReadWeight: 0.25,
            scoreAwareness: 0.50,
            thresholdJitter: 0.05);

        /// <summary>Nivel 3 (Piso 2 / Élites): táctica fina, faroles situacionales creíbles, trampas disciplinadas y lectura del jugador.</summary>
        public static NpcPersonality Veteran => new NpcPersonality(
            minPowerToAcceptTruc: 85,
            minPowerToAcceptRetruc: 95,
            minPowerToAcceptQuatreVal: 110,
            difficulty: NpcDifficulty.Veteran,
            minStrengthToCallTruc: 0.61,
            minStrengthToRaiseTruc: 0.75,
            minStrengthToAcceptTruc: 0.47,
            minEnvitToCall: 26,
            minEnvitToAccept: 26,
            minEnvitToTorne: 29,
            bluffRate: 0.20,
            bluffQuality: 0.85,
            slowPlayRate: 0.22,
            cardPlaySkill: 0.90,
            playerReadWeight: 0.65,
            scoreAwareness: 0.80,
            thresholdJitter: 0.06);

        /// <summary>Nivel 4 (Jefes / final de run): juego óptimo de bazas, apuestas agresivas por valor, faroles creíbles y lectura completa del rival.</summary>
        public static NpcPersonality Master => new NpcPersonality(
            minPowerToAcceptTruc: 85,
            minPowerToAcceptRetruc: 100,
            minPowerToAcceptQuatreVal: 110,
            difficulty: NpcDifficulty.Master,
            minStrengthToCallTruc: 0.58,
            minStrengthToRaiseTruc: 0.72,
            minStrengthToAcceptTruc: 0.46,
            minEnvitToCall: 26,
            minEnvitToAccept: 26,
            minEnvitToTorne: 29,
            bluffRate: 0.24,
            bluffQuality: 1.0,
            slowPlayRate: 0.28,
            cardPlaySkill: 1.0,
            playerReadWeight: 0.95,
            scoreAwareness: 1.0,
            thresholdJitter: 0.06);

        public static NpcPersonality Default => Standard;

        public static NpcPersonality ForDifficulty(NpcDifficulty difficulty) => difficulty switch
        {
            NpcDifficulty.Novice => Novice,
            NpcDifficulty.Standard => Standard,
            NpcDifficulty.Veteran => Veteran,
            NpcDifficulty.Master => Master,
            _ => Standard
        };

        /// <summary>
        /// Selecciona una dificultad progresiva fija para un combate concreto según el piso,
        /// cuántos combates previos ha superado el jugador y si es un jefe.
        /// </summary>
        public static NpcPersonality ForProgression(int floorIndex, bool isBoss, int resolvedCombatsInFloor = 0)
        {
            int safeFloor = Math.Max(0, floorIndex);
            int safeCombats = Math.Max(0, resolvedCombatsInFloor);

            if (isBoss)
            {
                return safeFloor == 0 ? Veteran : Master;
            }

            if (safeFloor == 0)
            {
                return safeCombats <= 0 ? Novice : Standard;
            }

            if (safeFloor == 1)
            {
                return safeCombats <= 0 ? Standard : Veteran;
            }

            return safeCombats <= 0 ? Veteran : Master;
        }

        private static double Clamp01(double value) => Math.Max(0.0, Math.Min(1.0, value));
    }
}
