using NUnit.Framework;
using Balatruc.Core.Cards;
using Balatruc.Core.Truc;

namespace Balatruc.Tests
{
    public sealed class TrucHandTests
    {
        [Test]
        public void DosBazasGananLaManoYDanElValorAceptado()
        {
            var hand = new TrucHand(
                Cards((Suit.Oros, 3), (Suit.Espadas, 7), (Suit.Copas, 4)),
                Cards((Suit.Copas, 7), (Suit.Oros, 4), (Suit.Bastos, 5)));

            Assert.IsTrue(hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));
            Assert.IsTrue(hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0)));
            Assert.IsTrue(hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));
            Assert.IsTrue(hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0)));

            Assert.AreEqual(HandPhase.Finished, hand.Phase);
            Assert.AreEqual(ScoreBoard.Player, hand.Winner);
            Assert.AreEqual(1, hand.PointsAwarded);
            Assert.AreEqual(2, hand.PlayerTrickWins);
        }

        [Test]
        public void PardaHaceQueVuelvaASalirQuienAbrioLaBaza()
        {
            var hand = new TrucHand(
                Cards((Suit.Oros, 3), (Suit.Oros, 4), (Suit.Espadas, 7)),
                Cards((Suit.Copas, 3), (Suit.Copas, 5), (Suit.Bastos, 4)));

            hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0));
            hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0));

            Assert.IsTrue(hand.LastTrick.IsTie);
            Assert.AreEqual(ScoreBoard.Player, hand.Turn);
            Assert.AreEqual(-1, hand.TrickWinners[0]);
        }

        [Test]
        public void RechazarTrucTerminaLaManoConUnTanto()
        {
            var hand = new TrucHand(
                Cards((Suit.Oros, 3), (Suit.Oros, 4), (Suit.Oros, 5)),
                Cards((Suit.Copas, 3), (Suit.Copas, 4), (Suit.Copas, 5)));

            Assert.IsTrue(hand.TryApply(PlayerAction.CallTruc(ScoreBoard.Player)));
            Assert.AreEqual(HandPhase.AwaitingBetResponse, hand.Phase);
            Assert.IsTrue(hand.TryApply(PlayerAction.Reject(ScoreBoard.Opponent)));

            Assert.AreEqual(HandPhase.Finished, hand.Phase);
            Assert.AreEqual(ScoreBoard.Player, hand.Winner);
            Assert.AreEqual(1, hand.PointsAwarded);
        }

        [Test]
        public void CalculaElEnvitDeLasManosIniciales()
        {
            var hand = new TrucHand(
                Cards((Suit.Oros, 7), (Suit.Oros, 3), (Suit.Copas, 6)),
                Cards((Suit.Bastos, 7), (Suit.Espadas, 6), (Suit.Copas, 3)));

            Assert.AreEqual(30, hand.PlayerEnvit);
            Assert.AreEqual(7, hand.OpponentEnvit);
            Assert.AreEqual(ScoreBoard.Player, hand.ResolveEnvit());
        }

        [Test]
        public void EnvitAceptadoCalculaGanadorYSumaPuntosSinTerminarLaMano()
        {
            var hand = new TrucHand(
                Cards((Suit.Oros, 7), (Suit.Oros, 3), (Suit.Copas, 6)),
                Cards((Suit.Bastos, 7), (Suit.Espadas, 6), (Suit.Copas, 3)));

            Assert.IsTrue(hand.TryApply(PlayerAction.CallEnvit(ScoreBoard.Player)));
            Assert.AreEqual(HandPhase.AwaitingBetResponse, hand.Phase);
            Assert.IsTrue(hand.WaitingForEnvitResponse);

            Assert.IsTrue(hand.TryApply(PlayerAction.Accept(ScoreBoard.Opponent)));
            Assert.AreEqual(HandPhase.AwaitingAction, hand.Phase);
            Assert.IsTrue(hand.EnvitResolved);
            Assert.AreEqual(ScoreBoard.Player, hand.EnvitWinner);
            Assert.AreEqual(2, hand.EnvitPointsAwarded);
        }

        [Test]
        public void EnvitSubidoATorneYRechazadoOtorgaDosPuntosAlAnterior()
        {
            var hand = new TrucHand(
                Cards((Suit.Oros, 7), (Suit.Oros, 3), (Suit.Copas, 6)),
                Cards((Suit.Bastos, 7), (Suit.Bastos, 6), (Suit.Copas, 3)));

            Assert.IsTrue(hand.TryApply(PlayerAction.CallEnvit(ScoreBoard.Player)));
            Assert.IsTrue(hand.TryApply(PlayerAction.CallEnvit(ScoreBoard.Opponent, EnvitLevel.Torne)));
            Assert.AreEqual(EnvitLevel.Torne, hand.PendingEnvitLevel);

            Assert.IsTrue(hand.TryApply(PlayerAction.Reject(ScoreBoard.Player)));
            Assert.AreEqual(HandPhase.AwaitingAction, hand.Phase);
            Assert.IsTrue(hand.EnvitResolved);
            Assert.AreEqual(ScoreBoard.Opponent, hand.EnvitWinner);
            Assert.AreEqual(2, hand.EnvitPointsAwarded);
        }

        private static CardModel[] Cards(params (Suit suit, int number)[] cards)
        {
            var result = new CardModel[cards.Length];
            for (int i = 0; i < cards.Length; i++)
                result[i] = new CardModel(cards[i].suit, cards[i].number);
            return result;
        }
    }
}
