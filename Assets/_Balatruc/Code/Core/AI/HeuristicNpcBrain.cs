using System;
using System.Collections.Generic;
using Balatruc.Core.Cards;
using Balatruc.Core.Truc;

namespace Balatruc.Core.AI
{
    /// <summary>
    /// Primera IA basada en heurísticas y personalidad.
    /// </summary>
    public sealed class HeuristicNpcBrain : INpcBrain
    {
        private readonly NpcPersonality personality;

        public HeuristicNpcBrain(NpcPersonality personality = null)
        {
            this.personality = personality ?? NpcPersonality.Default;
        }

        public PlayerAction Decide(TrucHand hand, CardModel opponentPlayedCardInTrick = null)
        {
            if (hand == null) throw new ArgumentNullException(nameof(hand));

            IReadOnlyList<CardModel> npcCards = hand.GetHand(ScoreBoard.Opponent);

            if (hand.Phase == HandPhase.AwaitingBetResponse)
            {
                if (hand.WaitingForEnvitResponse && hand.EnvitResponder == ScoreBoard.Opponent)
                {
                    return DecideEnvitResponse(hand);
                }

                if (hand.Bets.Responder == ScoreBoard.Opponent)
                {
                    return DecideBetResponse(hand, npcCards);
                }
            }

            if (hand.Phase == HandPhase.AwaitingAction && hand.Turn == ScoreBoard.Opponent && npcCards.Count > 0)
            {
                int index = SelectCardIndex(npcCards, opponentPlayedCardInTrick);
                return PlayerAction.PlayCard(ScoreBoard.Opponent, index);
            }

            return null;
        }

        private PlayerAction DecideBetResponse(TrucHand hand, IReadOnlyList<CardModel> npcCards)
        {
            int bestPower = 0;
            for (int i = 0; i < npcCards.Count; i++)
            {
                int power = TrickPowerTable.GetPower(npcCards[i]);
                if (power > bestPower) bestPower = power;
            }

            TrucLevel pending = hand.Bets.PendingLevel;
            int acceptThreshold = pending switch
            {
                TrucLevel.Truc => personality.MinPowerToAcceptTruc,
                TrucLevel.Retruc => personality.MinPowerToAcceptRetruc,
                TrucLevel.QuatreVal => personality.MinPowerToAcceptQuatreVal,
                TrucLevel.JocFora => personality.MinPowerToAcceptQuatreVal,
                _ => personality.MinPowerToAcceptTruc
            };

            // Si el rival tiene una mano muy fuerte (brava o baza ganada + tres), sube la apuesta
            TrucLevel nextRaise = GetNextTrucLevel(pending);
            if (nextRaise != TrucLevel.None)
            {
                int raiseThreshold = nextRaise switch
                {
                    TrucLevel.Retruc => personality.MinPowerToAcceptQuatreVal, // >= 97 (7 de oros o superior)
                    TrucLevel.QuatreVal => 99,                                 // As de bastos o As de espadas
                    TrucLevel.JocFora => 100,                                  // As de espadas
                    _ => 101
                };

                if (bestPower >= raiseThreshold || (hand.OpponentTrickWins >= 1 && bestPower >= personality.MinPowerToAcceptRetruc))
                {
                    return PlayerAction.Raise(ScoreBoard.Opponent, (int)nextRaise);
                }
            }

            if (hand.OpponentTrickWins >= 1 || bestPower >= acceptThreshold)
            {
                return PlayerAction.Accept(ScoreBoard.Opponent);
            }

            return PlayerAction.Reject(ScoreBoard.Opponent);
        }

        private static TrucLevel GetNextTrucLevel(TrucLevel current) => current switch
        {
            TrucLevel.None => TrucLevel.Truc,
            TrucLevel.Truc => TrucLevel.Retruc,
            TrucLevel.Retruc => TrucLevel.QuatreVal,
            TrucLevel.QuatreVal => TrucLevel.JocFora,
            _ => TrucLevel.None
        };

        private static PlayerAction DecideEnvitResponse(TrucHand hand)
        {
            int envit = hand.OpponentEnvit;
            int minEnvit = hand.PendingEnvitLevel == EnvitLevel.Torne ? 28 : 26;
            return envit >= minEnvit
                ? PlayerAction.Accept(ScoreBoard.Opponent)
                : PlayerAction.Reject(ScoreBoard.Opponent);
        }

        public static int SelectCardIndex(IReadOnlyList<CardModel> npcCards, CardModel opponentPlayedCard = null)
        {
            if (npcCards == null || npcCards.Count == 0) return -1;
            if (npcCards.Count == 1) return 0;

            if (opponentPlayedCard != null)
            {
                int opponentPower = TrickPowerTable.GetPower(opponentPlayedCard);
                int lowestWinningIndex = -1;
                int lowestWinningPower = int.MaxValue;
                int tyingIndex = -1;
                int lowestOverallIndex = 0;
                int lowestOverallPower = TrickPowerTable.GetPower(npcCards[0]);

                for (int i = 0; i < npcCards.Count; i++)
                {
                    int power = TrickPowerTable.GetPower(npcCards[i]);
                    if (power < lowestOverallPower)
                    {
                        lowestOverallPower = power;
                        lowestOverallIndex = i;
                    }

                    if (power > opponentPower && power < lowestWinningPower)
                    {
                        lowestWinningPower = power;
                        lowestWinningIndex = i;
                    }
                    else if (power == opponentPower && tyingIndex < 0)
                    {
                        tyingIndex = i;
                    }
                }

                if (lowestWinningIndex >= 0) return lowestWinningIndex;
                if (tyingIndex >= 0) return tyingIndex;
                return lowestOverallIndex;
            }
            else
            {
                // Si el rival abre la baza, juega su carta más fuerte para tomar la iniciativa
                int highestIndex = 0;
                int highestPower = TrickPowerTable.GetPower(npcCards[0]);
                for (int i = 1; i < npcCards.Count; i++)
                {
                    int power = TrickPowerTable.GetPower(npcCards[i]);
                    if (power > highestPower)
                    {
                        highestPower = power;
                        highestIndex = i;
                    }
                }
                return highestIndex;
            }
        }
    }
}
