namespace Balatruc.Core.Truc
{
    using System;
    using System.Collections.Generic;
    using Balatruc.Core.Cards;

    /// <summary>
    /// Máquina de estados de una mano de Truc: reparto, ventana de envit, apuestas, 3 bazas y puntuación.
    /// </summary>
    public sealed class TrucHand
    {
        private readonly List<CardModel>[] hands = { new List<CardModel>(), new List<CardModel>() };
        private readonly int[] trickWins = new int[2];
        private readonly List<int> trickWinners = new List<int>(3);
        private readonly MatchRules rules;
        private CardModel firstCard;
        private int firstCardSide = -1;
        private int openingSide;

        public TrucHand(
            IReadOnlyList<CardModel> playerHand,
            IReadOnlyList<CardModel> opponentHand,
            int openingSide = ScoreBoard.Player,
            MatchRules rules = null)
        {
            ValidateHand(playerHand, nameof(playerHand));
            ValidateHand(opponentHand, nameof(opponentHand));
            ValidateSide(openingSide);

            CopyHand(playerHand, hands[ScoreBoard.Player], nameof(playerHand));
            CopyHand(opponentHand, hands[ScoreBoard.Opponent], nameof(opponentHand));

            this.openingSide = openingSide;
            this.rules = rules ?? MatchRules.Default;
            Bets = new BetState(openingSide);
            Phase = HandPhase.AwaitingAction;
            Turn = openingSide;
        }

        public HandPhase Phase { get; private set; }
        public int Turn { get; private set; }
        public int OpeningSide => openingSide;
        public BetState Bets { get; }
        public MatchRules Rules => rules;
        public IReadOnlyList<int> TrickWinners => trickWinners;
        public int PlayerTrickWins => trickWins[ScoreBoard.Player];
        public int OpponentTrickWins => trickWins[ScoreBoard.Opponent];
        public int Winner { get; private set; } = -1;
        public int PointsAwarded { get; private set; }
        public TrickResult LastTrick { get; private set; }
        public int PlayerEnvit => EnvitCalculator.Calculate(hands[ScoreBoard.Player]);
        public int OpponentEnvit => EnvitCalculator.Calculate(hands[ScoreBoard.Opponent]);

        public IReadOnlyList<CardModel> GetHand(int side)
        {
            ValidateSide(side);
            return hands[side].AsReadOnly();
        }

        /// <summary>Devuelve quién ganaría el envit según los valores iniciales y la mano.</summary>
        public int ResolveEnvit()
        {
            return EnvitCalculator.Winner(PlayerEnvit, OpponentEnvit, openingSide);
        }

        /// <summary>
        /// Aplica una acción válida de la mano. Devuelve false si no corresponde a la fase,
        /// al turno o al estado actual de las apuestas.
        /// </summary>
        public bool TryApply(PlayerAction action)
        {
            if (action == null || Phase == HandPhase.Finished) return false;

            switch (action.Type)
            {
                case PlayerActionType.PlayCard:
                    return TryPlayCard(action.Side, action.Value);
                case PlayerActionType.CallTruc:
                    return TryOfferTruc(action.Side);
                case PlayerActionType.Raise:
                    return TryRaise(action.Side, action.Value);
                case PlayerActionType.Accept:
                    return TryAccept(action.Side);
                case PlayerActionType.Reject:
                    return TryReject(action.Side);
                case PlayerActionType.Fold:
                    return TryFold(action.Side);
                case PlayerActionType.CallEnvit:
                    // El envit se calcula antes de la primera carta; sus subidas se integrarán
                    // cuando se modele la apuesta separada de envit.
                    return false;
                default:
                    return false;
            }
        }

        private bool TryPlayCard(int side, int cardIndex)
        {
            if (Phase != HandPhase.AwaitingAction || side != Turn || cardIndex < 0 || cardIndex >= hands[side].Count)
                return false;

            CardModel card = hands[side][cardIndex];
            hands[side].RemoveAt(cardIndex);

            if (firstCard == null)
            {
                firstCard = card;
                firstCardSide = side;
                Turn = 1 - side;
                return true;
            }

            Phase = HandPhase.ResolvingTrick;
            LastTrick = TrickResolver.Resolve(firstCard, firstCardSide, card, side);
            int trickWinner = LastTrick.IsTie ? -1 : LastTrick.Winner;
            trickWinners.Add(trickWinner);

            if (trickWinner >= 0)
            {
                trickWins[trickWinner]++;
                if (trickWins[trickWinner] >= 2)
                {
                    Finish(trickWinner, rules.PointsFor(Bets.Level));
                    return true;
                }
            }

            if (trickWinners.Count == 3)
            {
                Finish(ResolveHandWinner(), rules.PointsFor(Bets.Level));
                return true;
            }

            Turn = LastTrick.IsTie ? firstCardSide : LastTrick.Winner;
            firstCard = null;
            firstCardSide = -1;
            Phase = HandPhase.AwaitingAction;
            return true;
        }

        private bool TryOfferTruc(int side)
        {
            if (Phase != HandPhase.AwaitingAction) return false;
            bool offered = Bets.Offer(side, TrucLevel.Truc);
            if (offered) Phase = HandPhase.AwaitingBetResponse;
            return offered;
        }

        private bool TryRaise(int side, int value)
        {
            if (Phase != HandPhase.AwaitingAction || !Enum.IsDefined(typeof(TrucLevel), value)) return false;
            TrucLevel level = (TrucLevel)value;
            if (level == TrucLevel.None) return false;

            bool offered = Bets.Offer(side, level);
            if (offered) Phase = HandPhase.AwaitingBetResponse;
            return offered;
        }

        private bool TryAccept(int side)
        {
            if (Phase != HandPhase.AwaitingBetResponse || !Bets.Accept(side)) return false;
            Phase = HandPhase.AwaitingAction;
            Turn = Bets.Turn;
            return true;
        }

        private bool TryReject(int side)
        {
            if (Phase != HandPhase.AwaitingBetResponse) return false;
            BetDecision decision = Bets.Reject(side);
            if (!decision.Resolved) return false;
            Finish(decision.Winner, decision.Points);
            return true;
        }

        private bool TryFold(int side)
        {
            if (Phase != HandPhase.AwaitingAction) return false;
            BetDecision decision = Bets.Fold(side);
            if (!decision.Resolved) return false;
            Finish(decision.Winner, decision.Points);
            return true;
        }

        private int ResolveHandWinner()
        {
            // La primera baza no empatada decide cualquier secuencia de pardas sin dos
            // victorias del mismo lado. Si todas son pardas, gana quien era mano.
            for (int i = 0; i < trickWinners.Count; i++)
                if (trickWinners[i] >= 0) return trickWinners[i];
            return openingSide;
        }

        private void Finish(int winner, int points)
        {
            Winner = winner;
            PointsAwarded = points;
            Phase = HandPhase.Scoring;
            Phase = HandPhase.Finished;
            firstCard = null;
            firstCardSide = -1;
        }

        private static void ValidateHand(IReadOnlyList<CardModel> hand, string name)
        {
            if (hand == null) throw new ArgumentNullException(name);
            if (hand.Count != 3) throw new ArgumentException("Cada jugador debe recibir exactamente tres cartas.", name);
        }

        private static void CopyHand(IReadOnlyList<CardModel> source, List<CardModel> target, string name)
        {
            for (int i = 0; i < source.Count; i++)
            {
                if (source[i] == null) throw new ArgumentException("La mano no puede contener cartas nulas.", name);
                target.Add(source[i]);
            }
        }

        private static void ValidateSide(int side)
        {
            if (side != ScoreBoard.Player && side != ScoreBoard.Opponent)
                throw new ArgumentOutOfRangeException(nameof(side));
        }
    }
}
