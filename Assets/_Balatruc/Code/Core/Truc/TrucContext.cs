using System;
using System.Collections.Generic;
using Balatruc.Core.Cards;

namespace Balatruc.Core.Truc
{
    /// <summary>
    /// Contexto de resolución de baza y duelo que proporciona información del marcador,
    /// historial de la mano, modificadores temporales y estados de cartas especiales / Reyes.
    /// </summary>
    public sealed class TrucContext
    {
        private readonly List<CardModel> playerPlayedCards = new List<CardModel>(3);
        private readonly List<CardModel> opponentPlayedCards = new List<CardModel>(3);
        private readonly List<CardModel>[] initialHandCards = { new List<CardModel>(3), new List<CardModel>(3) };
        private readonly List<CardModel>[] activeKings = { new List<CardModel>(2), new List<CardModel>(2) };
        private readonly int[] pendingPowerPenalty = new int[2];
        private readonly int[] pendingPowerBonus = new int[2];
        private readonly CardFamily?[] pendingFamilyBonusTarget = new CardFamily?[2];
        private readonly int[] pendingFamilyBonusAmount = new int[2];
        private readonly bool[] silenceNextCard = new bool[2];
        private readonly bool[] penaltyShield = new bool[2];
        private readonly Suit?[] lastHandLastSuit = new Suit?[2];
        private readonly Suit?[] markedWeakSuit = new Suit?[2];
        private readonly int[] premonitionTurns = new int[2];
        private readonly bool[] kingDisabled = new bool[2];
        private readonly bool[] nextEffectDelayed = new bool[2];
        private readonly int[] nextDealCardCount = new int[2];
        private readonly bool[] preserveHandOnLoss = new bool[2];
        private readonly bool[] sevenWondersEra1 = new bool[2];
        private readonly bool[] sevenWondersEra2 = new bool[2];
        private readonly int[] hourglassCountdown = new int[2];
        private readonly bool[] hourglassBonusReady = new bool[2];
        private readonly int[] pendingEnvitDelta = new int[2];
        private readonly bool[] orderBlocked = new bool[2];
        private readonly bool[] recoveredDuelAbility = new bool[2];
        private readonly int[] exodiaProgress = new int[2];
        private readonly List<CardFamily>[] familyStreak = { new List<CardFamily>(3), new List<CardFamily>(3) };

        public TrucContext(ScoreBoard scoreBoard = null, Random rng = null)
        {
            ScoreBoard = scoreBoard;
            Rng = rng ?? new Random();
            LastTrucWinner = -1;
            TrickLeaderSide = -1;
            BombHolderSide = -1;
        }

        public ScoreBoard ScoreBoard { get; }
        public Random Rng { get; }

        public int CurrentTrucIndex { get; set; }
        public int TrickLeaderSide { get; set; }
        public bool InvertPowerComparison { get; set; }
        public bool IgnoreTemporaryPowerModifiers { get; set; }
        public bool HasTrucAccepted { get; set; }
        public int LastTrucWinner { get; set; }
        public int BombHolderSide { get; private set; }

        public IReadOnlyList<CardModel> PlayerPlayedCards => playerPlayedCards;
        public IReadOnlyList<CardModel> OpponentPlayedCards => opponentPlayedCards;

        public void RecordCardPlayed(int side, CardModel card)
        {
            if (card == null) return;
            if (side == ScoreBoard.Player) playerPlayedCards.Add(card);
            else if (side == ScoreBoard.Opponent) opponentPlayedCards.Add(card);
        }

        public IReadOnlyList<CardModel> GetPlayedCards(int side)
        {
            return side == ScoreBoard.Player ? playerPlayedCards : opponentPlayedCards;
        }

        // --- Mano inicial de la ronda actual (Naruto) ---

        public void SetInitialHand(int side, IEnumerable<CardModel> cards)
        {
            if (!IsValidSide(side)) return;
            initialHandCards[side].Clear();
            if (cards == null) return;
            foreach (var card in cards)
            {
                if (card != null) initialHandCards[side].Add(card);
            }
        }

        public IReadOnlyList<CardModel> GetInitialHand(int side)
        {
            return IsValidSide(side) ? initialHandCards[side] : Array.Empty<CardModel>();
        }

        // --- Reyes pasivos activos por bando ---

        public void SetActiveKings(int side, IEnumerable<CardModel> kings)
        {
            if (!IsValidSide(side)) return;
            activeKings[side].Clear();
            if (kings == null) return;
            foreach (var king in kings)
            {
                if (king != null) activeKings[side].Add(king);
            }
        }

        public IReadOnlyList<CardModel> GetActiveKings(int side)
        {
            return IsValidSide(side) ? activeKings[side] : Array.Empty<CardModel>();
        }

        // --- Penalizaciones y bonificaciones temporales de fuerza ---

        public int GetPendingPowerPenalty(int side) => IsValidSide(side) ? pendingPowerPenalty[side] : 0;

        public void SetPendingPowerPenalty(int side, int penalty)
        {
            if (IsValidSide(side)) pendingPowerPenalty[side] = Math.Max(0, penalty);
        }

        public void ConsumePowerPenalty(int side)
        {
            if (IsValidSide(side)) pendingPowerPenalty[side] = 0;
        }

        public int GetPendingPowerBonus(int side) => IsValidSide(side) ? pendingPowerBonus[side] : 0;

        public void SetPendingPowerBonus(int side, int bonus)
        {
            if (IsValidSide(side)) pendingPowerBonus[side] = Math.Max(0, bonus);
        }

        public void ConsumePowerBonus(int side)
        {
            if (IsValidSide(side))
            {
                pendingPowerBonus[side] = 0;
                hourglassBonusReady[side] = false;
            }
        }

        // --- Bonificación pendiente condicionada por familia (Xavi e Iniesta) ---

        public void SetPendingFamilyPowerBonus(int side, CardFamily family, int bonus)
        {
            if (!IsValidSide(side)) return;
            if (bonus <= 0)
            {
                pendingFamilyBonusTarget[side] = null;
                pendingFamilyBonusAmount[side] = 0;
                return;
            }
            pendingFamilyBonusTarget[side] = family;
            pendingFamilyBonusAmount[side] = bonus;
        }

        public bool TryGetPendingFamilyPowerBonus(int side, out CardFamily family, out int bonus)
        {
            if (IsValidSide(side) && pendingFamilyBonusTarget[side].HasValue && pendingFamilyBonusAmount[side] > 0)
            {
                family = pendingFamilyBonusTarget[side].Value;
                bonus = pendingFamilyBonusAmount[side];
                return true;
            }

            family = default;
            bonus = 0;
            return false;
        }

        public void ConsumePendingFamilyPowerBonus(int side)
        {
            if (!IsValidSide(side)) return;
            pendingFamilyBonusTarget[side] = null;
            pendingFamilyBonusAmount[side] = 0;
        }

        // --- Anulación de efectos propios de la siguiente carta en esta mano (Pikachu) ---

        public void SetSilenceNextCard(int side, bool silenced)
        {
            if (IsValidSide(side)) silenceNextCard[side] = silenced;
        }

        public bool IsNextCardSilenced(int side) => IsValidSide(side) && silenceNextCard[side];

        public bool ConsumeSilenceNextCard(int side)
        {
            if (!IsValidSide(side) || !silenceNextCard[side]) return false;
            silenceNextCard[side] = false;
            return true;
        }

        public void ClearSilenceNextCard()
        {
            silenceNextCard[0] = false;
            silenceNextCard[1] = false;
        }

        // --- Escudos contra reducciones de fuerza (Carolina Marín, Doraemon, Reina, Época III, Peón) ---

        public void GrantPenaltyShield(int side)
        {
            if (IsValidSide(side)) penaltyShield[side] = true;
        }

        public bool HasPenaltyShield(int side) => IsValidSide(side) && penaltyShield[side];

        public bool ConsumePenaltyShield(int side)
        {
            if (!IsValidSide(side) || !penaltyShield[side]) return false;
            penaltyShield[side] = false;
            return true;
        }

        // --- Memoria de palo de mano anterior (Jörmungandr) ---

        public void SetLastHandLastSuit(int side, Suit? suit)
        {
            if (IsValidSide(side)) lastHandLastSuit[side] = suit;
        }

        public Suit? GetLastHandLastSuit(int side) => IsValidSide(side) ? lastHandLastSuit[side] : null;

        // --- Marca de palo debilitado (Dullahan / Basilisco) ---

        public void SetMarkedWeakSuit(int side, Suit? suit)
        {
            if (IsValidSide(side)) markedWeakSuit[side] = suit;
        }

        public Suit? GetMarkedWeakSuit(int side) => IsValidSide(side) ? markedWeakSuit[side] : null;

        public void ConsumeMarkedWeakSuit(int side)
        {
            if (IsValidSide(side)) markedWeakSuit[side] = null;
        }

        // --- Ojo de Premonición (Rudeus) ---

        public void SetPremonitionTurns(int side, int turns)
        {
            if (IsValidSide(side)) premonitionTurns[side] = Math.Max(0, turns);
        }

        public int GetPremonitionTurns(int side) => IsValidSide(side) ? premonitionTurns[side] : 0;

        public void ConsumePremonitionTurn(int side)
        {
            if (IsValidSide(side) && premonitionTurns[side] > 0) premonitionTurns[side]--;
        }

        // --- Control de Reyes rivales (Nicol Bolas / Ladrón de Catán) ---

        public void DisableKing(int side)
        {
            if (IsValidSide(side)) kingDisabled[side] = true;
        }

        public bool IsKingDisabled(int side) => IsValidSide(side) && kingDisabled[side];

        public void ClearKingDisabled(int side)
        {
            if (IsValidSide(side)) kingDisabled[side] = false;
        }

        // --- Aplazamiento de efectos rivales (Dio Brando) ---

        public void DelayNextEffect(int side)
        {
            if (IsValidSide(side)) nextEffectDelayed[side] = true;
        }

        public bool IsNextEffectDelayed(int side) => IsValidSide(side) && nextEffectDelayed[side];

        public bool ConsumeDelayedEffect(int side)
        {
            if (!IsValidSide(side) || !nextEffectDelayed[side]) return false;
            nextEffectDelayed[side] = false;
            return true;
        }

        // --- Tamaño del próximo reparto (UNO +2 / +4) y conservación de mano (Mimic) ---

        public void SetNextDealCardCount(int side, int count)
        {
            if (IsValidSide(side)) nextDealCardCount[side] = Math.Max(nextDealCardCount[side], count);
        }

        public int GetNextDealCardCount(int side) => IsValidSide(side) ? nextDealCardCount[side] : 0;

        public void SetPreserveHandOnLoss(int side, bool preserve)
        {
            if (IsValidSide(side)) preserveHandOnLoss[side] = preserve;
        }

        public bool ShouldPreserveHandOnLoss(int side) => IsValidSide(side) && preserveHandOnLoss[side];

        // --- Progresión 7 Wonders (Épocas I, II, III) ---

        public void CompleteEra1(int side)
        {
            if (IsValidSide(side)) sevenWondersEra1[side] = true;
        }

        public bool HasCompletedEra1(int side) => IsValidSide(side) && sevenWondersEra1[side];

        public void CompleteEra2(int side)
        {
            if (IsValidSide(side) && sevenWondersEra1[side]) sevenWondersEra2[side] = true;
        }

        public bool HasCompletedEra2(int side) => IsValidSide(side) && sevenWondersEra2[side];

        public void ConsumeSevenWondersChain(int side)
        {
            if (IsValidSide(side))
            {
                sevenWondersEra1[side] = false;
                sevenWondersEra2[side] = false;
            }
        }

        // --- Reloj de arena (cuenta atrás de 2 bazas, persistente entre manos del duelo) ---

        public void StartHourglass(int side, int tricks = 2)
        {
            if (IsValidSide(side) && hourglassCountdown[side] <= 0)
            {
                hourglassCountdown[side] = Math.Max(1, tricks);
            }
        }

        public void SetHourglassState(int side, int remainingTricks, bool bonusReady, int bonusAmount = 20)
        {
            if (!IsValidSide(side)) return;
            hourglassCountdown[side] = Math.Max(0, remainingTricks);
            hourglassBonusReady[side] = bonusReady;
            if (bonusReady && bonusAmount > 0)
            {
                SetPendingPowerBonus(side, Math.Max(GetPendingPowerBonus(side), bonusAmount));
            }
        }

        public int GetHourglassRemaining(int side) => IsValidSide(side) ? hourglassCountdown[side] : 0;

        public bool HasHourglassBonusReady(int side) => IsValidSide(side) && hourglassBonusReady[side] && pendingPowerBonus[side] > 0;

        public bool TickHourglass(int side, int bonusOnComplete = 20)
        {
            if (!IsValidSide(side) || hourglassCountdown[side] <= 0) return false;
            hourglassCountdown[side]--;
            if (hourglassCountdown[side] == 0)
            {
                hourglassBonusReady[side] = true;
                SetPendingPowerBonus(side, Math.Max(GetPendingPowerBonus(side), bonusOnComplete));
                return true;
            }
            return false;
        }

        // --- Gato explosivo (bomba compartida) ---

        public void PlantBomb(int initialHolderSide)
        {
            if (IsValidSide(initialHolderSide)) BombHolderSide = initialHolderSide;
        }

        public void PassBombOnTrickWin(int winnerSide)
        {
            if (BombHolderSide >= 0 && winnerSide == BombHolderSide)
            {
                BombHolderSide = 1 - BombHolderSide;
            }
        }

        public int DetonateBombAtHandEnd(int penalty = 10)
        {
            int victim = BombHolderSide;
            if (IsValidSide(victim))
            {
                SetPendingPowerPenalty(victim, Math.Max(GetPendingPowerPenalty(victim), penalty));
            }
            BombHolderSide = -1;
            return victim;
        }

        // --- Exodia El Prohibido (progresión de 5 piezas en una sola carta) ---

        public int AdvanceExodiaProgress(int side)
        {
            if (!IsValidSide(side)) return 0;
            if (exodiaProgress[side] < 5)
            {
                exodiaProgress[side]++;
            }
            return exodiaProgress[side];
        }

        public void SetExodiaProgress(int side, int count)
        {
            if (!IsValidSide(side)) return;
            exodiaProgress[side] = Math.Max(0, Math.Min(5, count));
        }

        public int GetExodiaPieceCount(int side) => IsValidSide(side) ? exodiaProgress[side] : 0;

        public bool HasCompletedExodia(int side) => GetExodiaPieceCount(side) >= 5;

        // --- Ajustes de Envit (Dementor / Edward Elric) ---

        public void AddPendingEnvitDelta(int side, int delta)
        {
            if (IsValidSide(side)) pendingEnvitDelta[side] += delta;
        }

        public int GetPendingEnvitDelta(int side) => IsValidSide(side) ? pendingEnvitDelta[side] : 0;

        public void ConsumePendingEnvitDelta(int side)
        {
            if (IsValidSide(side)) pendingEnvitDelta[side] = 0;
        }

        // --- Bloqueo de orden (Basilisco) y recuperación por duelo (Fénix) ---

        public void SetOrderBlocked(int side, bool blocked)
        {
            if (IsValidSide(side)) orderBlocked[side] = blocked;
        }

        public bool IsOrderBlocked(int side) => IsValidSide(side) && orderBlocked[side];

        public void MarkDuelAbilityRecovered(int side)
        {
            if (IsValidSide(side)) recoveredDuelAbility[side] = true;
        }

        public bool HasRecoveredDuelAbility(int side) => IsValidSide(side) && recoveredDuelAbility[side];

        // --- Cadena de familias distintas (Tony Hawk) ---

        public int RecordFamilyForStreak(int side, CardFamily family)
        {
            if (!IsValidSide(side)) return 0;
            var streak = familyStreak[side];
            if (streak.Contains(family))
            {
                streak.Clear();
            }
            streak.Add(family);
            return streak.Count;
        }

        public int GetDistinctFamilyStreakCount(int side) => IsValidSide(side) ? familyStreak[side].Count : 0;

        public void ResetFamilyStreak(int side)
        {
            if (IsValidSide(side)) familyStreak[side].Clear();
        }

        // --- Helpers de marcador ---

        public bool IsSideLosing(int side)
        {
            if (ScoreBoard == null) return false;
            int otherSide = 1 - side;
            return ScoreBoard.GetScore(side) < ScoreBoard.GetScore(otherSide);
        }

        public int GetScoreDifference(int side)
        {
            if (ScoreBoard == null) return 0;
            int otherSide = 1 - side;
            return ScoreBoard.GetScore(otherSide) - ScoreBoard.GetScore(side);
        }

        private static bool IsValidSide(int side) => side == ScoreBoard.Player || side == ScoreBoard.Opponent;
    }
}
