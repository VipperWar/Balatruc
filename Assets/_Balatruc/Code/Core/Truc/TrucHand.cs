namespace Balatruc.Core.Truc
{
    using System;
    using System.Collections.Generic;
    using Balatruc.Core.Cards;
    using Balatruc.Core.Cards.Special;

    /// <summary>
    /// Máquina de estados de una mano de Truc: reparto, ventana de envit, apuestas, 3 bazas y puntuación.
    /// </summary>
    public sealed class TrucHand
    {
        private readonly List<CardModel>[] hands = { new List<CardModel>(), new List<CardModel>() };
        private readonly List<CardModel>[] initialHands = { new List<CardModel>(), new List<CardModel>() };
        private readonly int[] trucWins = new int[2];
        private readonly List<int> trucWinners = new List<int>(3);
        private readonly MatchRules rules;
        private CardModel firstCard;
        private int firstCardSide = -1;
        private int openingSide;
        private EnvitLevel pendingEnvitLevel;
        private int envitProposer = -1;
        private readonly TrucContext context;

        public TrucHand(
            IReadOnlyList<CardModel> playerHand,
            IReadOnlyList<CardModel> opponentHand,
            int openingSide = ScoreBoard.Player,
            MatchRules rules = null,
            TrucContext context = null)
        {
            ValidateHand(playerHand, nameof(playerHand));
            ValidateHand(opponentHand, nameof(opponentHand));
            ValidateSide(openingSide);

            CopyHand(playerHand, hands[ScoreBoard.Player], nameof(playerHand));
            CopyHand(opponentHand, hands[ScoreBoard.Opponent], nameof(opponentHand));
            CopyHand(playerHand, initialHands[ScoreBoard.Player], nameof(playerHand));
            CopyHand(opponentHand, initialHands[ScoreBoard.Opponent], nameof(opponentHand));

            this.openingSide = openingSide;
            this.rules = rules ?? MatchRules.Default;
            this.context = context ?? new TrucContext();
            this.context.SetInitialHand(ScoreBoard.Player, initialHands[ScoreBoard.Player]);
            this.context.SetInitialHand(ScoreBoard.Opponent, initialHands[ScoreBoard.Opponent]);
            this.context.ClearSilenceNextCard();
            Bets = new BetState(openingSide);
            Phase = HandPhase.AwaitingAction;
            Turn = openingSide;
        }

        public TrucContext Context => context;

        public HandPhase Phase { get; private set; }
        public int Turn { get; private set; }
        public int OpeningSide => openingSide;
        public BetState Bets { get; }
        public MatchRules Rules => rules;
        public IReadOnlyList<int> TrucWinners => trucWinners;
        public int PlayerTrucWins => trucWins[ScoreBoard.Player];
        public int OpponentTrucWins => trucWins[ScoreBoard.Opponent];
        public int Winner { get; private set; } = -1;
        public int PointsAwarded { get; private set; }
        public TrucResult LastTruc { get; private set; }
        public CardModel CurrentTrucFirstCard => firstCard;
        public int CurrentTrucFirstSide => firstCardSide;
        public int PlayerEnvit => EnvitCalculator.CalculateEffective(initialHands[ScoreBoard.Player], ScoreBoard.Player, context, initialHands[ScoreBoard.Opponent]);
        public int OpponentEnvit => EnvitCalculator.CalculateEffective(initialHands[ScoreBoard.Opponent], ScoreBoard.Opponent, context, initialHands[ScoreBoard.Player]);
        public EnvitLevel EnvitLevel { get; private set; } = EnvitLevel.None;
        public EnvitLevel PendingEnvitLevel => pendingEnvitLevel;
        public int EnvitProposer => envitProposer;
        public int EnvitResponder => envitProposer < 0 ? -1 : 1 - envitProposer;
        public bool WaitingForEnvitResponse => pendingEnvitLevel != EnvitLevel.None;
        public bool EnvitResolved { get; private set; }
        public bool EnvitWasRejected { get; private set; }
        public int EnvitWinner { get; private set; } = -1;
        public int EnvitPointsAwarded { get; private set; }
        public bool CanCallEnvit =>
            Phase == HandPhase.AwaitingAction &&
            !EnvitResolved &&
            !WaitingForEnvitResponse &&
            trucWinners.Count == 0;

        public IReadOnlyList<CardModel> GetHand(int side)
        {
            ValidateSide(side);
            return hands[side].AsReadOnly();
        }

        /// <summary>
        /// Cambia la carta <paramref name="cardIndex"/> de la mano de <paramref name="side"/> por <paramref name="card"/>
        /// (objetos como Trufa, que entierra una carta y roba otra). Solo cuando le toca jugar carta a ese lado. Si el
        /// envit aún se puede cantar, su valor se recalcula con la mano nueva. false si no corresponde.
        /// </summary>
        public bool TryReplaceCard(int side, int cardIndex, CardModel card)
        {
            ValidateSide(side);
            if (card == null || Phase != HandPhase.AwaitingAction || side != Turn) return false;
            if (cardIndex < 0 || cardIndex >= hands[side].Count) return false;

            hands[side][cardIndex] = card;
            if (!EnvitResolved && !WaitingForEnvitResponse && trucWinners.Count == 0 && cardIndex < initialHands[side].Count)
            {
                initialHands[side][cardIndex] = card;
                context.SetInitialHand(side, initialHands[side]);
            }
            return true;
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
                    return TryOfferEnvit(action.Side, action.Value);
                default:
                    return false;
            }
        }

        private bool TryOfferEnvit(int side, int value)
        {
            ValidateSide(side);
            EnvitLevel targetLevel = value > 0 && Enum.IsDefined(typeof(EnvitLevel), value)
                ? (EnvitLevel)value
                : (WaitingForEnvitResponse ? EnvitLevel.Torne : EnvitLevel.Envit);

            if (EnvitResolved || trucWinners.Count > 0) return false;

            if (!WaitingForEnvitResponse)
            {
                if (Phase != HandPhase.AwaitingAction || side != Turn || targetLevel != EnvitLevel.Envit)
                    return false;

                pendingEnvitLevel = EnvitLevel.Envit;
                envitProposer = side;
                Phase = HandPhase.AwaitingBetResponse;
                return true;
            }
            else
            {
                // Subir a Torne mientras se espera respuesta al Envit
                if (Phase != HandPhase.AwaitingBetResponse || side != EnvitResponder ||
                    pendingEnvitLevel != EnvitLevel.Envit || targetLevel != EnvitLevel.Torne)
                    return false;

                EnvitLevel = EnvitLevel.Envit;
                pendingEnvitLevel = EnvitLevel.Torne;
                envitProposer = side;
                return true;
            }
        }

        private bool TryPlayCard(int side, int cardIndex)
        {
            if (Phase != HandPhase.AwaitingAction || side != Turn || cardIndex < 0 || cardIndex >= hands[side].Count)
                return false;
            if (firstCard != null && firstCardSide == side)
                return false;

            CardModel card = hands[side][cardIndex];
            hands[side].RemoveAt(cardIndex);

            // Dementor solo se activa si se juega en la 1.ª baza (y no está silenciado por Pikachu/contexto)
            if (trucWinners.Count == 0 && card?.Modifier is DementorDrainModifier dementor)
            {
                bool silencedByContext = context.IsNextCardSilenced(side);
                bool silencedByPikachu = firstCard != null &&
                                         firstCard.Modifier is PikachuShockModifier &&
                                         !context.IsNextCardSilenced(firstCardSide);
                if (!silencedByContext && !silencedByPikachu)
                {
                    dementor.ActivateBeforeEnvit(side, context);
                    if (EnvitResolved && !EnvitWasRejected)
                    {
                        EnvitWinner = ResolveEnvit();
                    }
                }
            }

            if (firstCard == null)
            {
                firstCard = card;
                firstCardSide = side;
                Turn = 1 - side;
                return true;
            }

            Phase = HandPhase.ResolvingTruc;
            context.CurrentTrucIndex = trucWinners.Count;
            LastTruc = TrucResolver.Resolve(firstCard, firstCardSide, card, side, context);

            if (LastTruc.InstantMatchOver)
            {
                Finish(LastTruc.MatchWinner, rules.PointsFor(Bets.Level));
                return true;
            }

            if (LastTruc.InstantHandOver)
            {
                Finish(LastTruc.HandWinner, rules.PointsFor(Bets.Level));
                return true;
            }

            int trucWinner = LastTruc.IsTie ? -1 : LastTruc.Winner;
            trucWinners.Add(trucWinner);

            if (trucWinner >= 0)
            {
                trucWins[trucWinner]++;
                if (trucWins[trucWinner] >= 2)
                {
                    Finish(trucWinner, rules.PointsFor(Bets.Level));
                    return true;
                }
            }

            if (trucWinners.Count == 3)
            {
                Finish(ResolveHandWinner(), rules.PointsFor(Bets.Level));
                return true;
            }

            Turn = LastTruc.IsTie ? firstCardSide : LastTruc.Winner;
            firstCard = null;
            firstCardSide = -1;
            Phase = HandPhase.AwaitingAction;
            return true;
        }

        private bool TryOfferTruc(int side)
        {
            if (Phase != HandPhase.AwaitingAction || side != Turn) return false;
            bool offered = Bets.Offer(side, TrucLevel.Truc);
            if (offered) Phase = HandPhase.AwaitingBetResponse;
            return offered;
        }

        private bool TryRaise(int side, int value)
        {
            if (!Enum.IsDefined(typeof(TrucLevel), value)) return false;
            TrucLevel level = (TrucLevel)value;
            if (level == TrucLevel.None) return false;

            // Si el otro jugador nos acaba de ofrecer una apuesta (ej. Truc) y estamos en AwaitingBetResponse,
            // podemos aceptar implícitamente y subir inmediatamente al siguiente nivel (ej. Retruc).
            if (Phase == HandPhase.AwaitingBetResponse && !WaitingForEnvitResponse && Bets.Responder == side)
            {
                if (!Bets.CanRaiseFromPending(side, level)) return false;
                if (!Bets.Accept(side)) return false;
                bool raised = Bets.Offer(side, level);
                if (raised)
                {
                    Phase = HandPhase.AwaitingBetResponse;
                    return true;
                }
                Phase = HandPhase.AwaitingAction;
                return false;
            }

            if (Phase != HandPhase.AwaitingAction || side != Turn) return false;

            bool offered = Bets.Offer(side, level);
            if (offered) Phase = HandPhase.AwaitingBetResponse;
            return offered;
        }

        private bool TryAccept(int side)
        {
            if (Phase != HandPhase.AwaitingBetResponse) return false;

            if (WaitingForEnvitResponse)
            {
                if (side != EnvitResponder) return false;
                EnvitLevel = pendingEnvitLevel;
                pendingEnvitLevel = EnvitLevel.None;
                envitProposer = -1;
                EnvitResolved = true;
                EnvitWasRejected = false;
                EnvitWinner = ResolveEnvit();
                EnvitPointsAwarded = rules.PointsFor(EnvitLevel);
                Phase = HandPhase.AwaitingAction;
                return true;
            }

            if (!Bets.Accept(side)) return false;
            context.HasTrucAccepted = true;
            // Mantener intacto Turn: aceptar una apuesta de Truc nunca debe alterar a quién le toca tirar carta.
            Phase = HandPhase.AwaitingAction;
            return true;
        }

        private bool TryReject(int side)
        {
            if (Phase != HandPhase.AwaitingBetResponse) return false;

            if (WaitingForEnvitResponse)
            {
                if (side != EnvitResponder) return false;
                int winner = envitProposer;
                int points = EnvitLevel == EnvitLevel.None ? 1 : rules.PointsFor(EnvitLevel);
                pendingEnvitLevel = EnvitLevel.None;
                envitProposer = -1;
                EnvitResolved = true;
                EnvitWasRejected = true;
                EnvitWinner = winner;
                EnvitPointsAwarded = points;
                Phase = HandPhase.AwaitingAction;
                return true;
            }

            BetDecision decision = Bets.Reject(side);
            if (!decision.Resolved) return false;
            Finish(decision.Winner, decision.Points);
            return true;
        }

        private bool TryFold(int side)
        {
            if (Phase != HandPhase.AwaitingAction || side != Turn) return false;
            BetDecision decision = Bets.Concede(side);
            if (!decision.Resolved) return false;
            Finish(decision.Winner, decision.Points);
            return true;
        }

        private int ResolveHandWinner()
        {
            // La primera baza no empatada decide cualquier secuencia de pardas sin dos
            // victorias del mismo lado. Si todas son pardas, gana quien era mano.
            for (int i = 0; i < trucWinners.Count; i++)
                if (trucWinners[i] >= 0) return trucWinners[i];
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
            context.ClearSilenceNextCard();
            context.ConsumePendingFamilyPowerBonus(ScoreBoard.Player);
            context.ConsumePendingFamilyPowerBonus(ScoreBoard.Opponent);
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
