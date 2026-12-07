using NUnit.Framework;
using Balatruc.Core.Cards;
using Balatruc.Core.Truc;

namespace Balatruc.Tests
{
    public sealed class TrucBetAndScoreTests
    {
        [Test]
        public void ScoreBoard_LimitaElMarcadorYDeclaraGanadorAlLlegarA15()
        {
            var score = new ScoreBoard();

            Assert.IsTrue(score.Add(ScoreBoard.Player, 20));
            Assert.AreEqual(15, score.PlayerScore);
            Assert.AreEqual(ScoreBoard.Player, score.Winner);
            Assert.IsFalse(score.Add(ScoreBoard.Opponent, 1));
        }

        [Test]
        public void BetState_ExigeRespuestaAntesDePermitirOtraSubida()
        {
            var bets = new BetState(ScoreBoard.Player);

            Assert.IsTrue(bets.Offer(ScoreBoard.Player, TrucLevel.Truc));
            Assert.IsFalse(bets.Offer(ScoreBoard.Opponent, TrucLevel.Retruc));
            Assert.IsTrue(bets.Accept(ScoreBoard.Opponent));
            Assert.AreEqual(TrucLevel.Truc, bets.Level);
            Assert.AreEqual(ScoreBoard.Player, bets.Turn);
        }

        [Test]
        public void BetState_RechazoConcedeElValorAnteriorAlProponente()
        {
            var bets = new BetState(ScoreBoard.Player);
            bets.Offer(ScoreBoard.Player, TrucLevel.Truc);

            var result = bets.Reject(ScoreBoard.Opponent);

            Assert.IsTrue(result.Resolved);
            Assert.AreEqual(ScoreBoard.Player, result.Winner);
            Assert.AreEqual(1, result.Points);
        }

        [Test]
        public void BetState_QuienTrucaNoPuedeVolverASubirSiElRivalSoloAcepta()
        {
            var bets = new BetState(ScoreBoard.Player);

            Assert.IsTrue(bets.Offer(ScoreBoard.Player, TrucLevel.Truc));
            Assert.IsTrue(bets.Accept(ScoreBoard.Opponent));

            // El jugador ya cantó Truc; solo el rival puede subir a Retruc
            Assert.IsFalse(bets.CanSideRaise(ScoreBoard.Player));
            Assert.IsFalse(bets.Offer(ScoreBoard.Player, TrucLevel.Retruc));

            Assert.IsTrue(bets.CanSideRaise(ScoreBoard.Opponent));
            Assert.IsTrue(bets.Offer(ScoreBoard.Opponent, TrucLevel.Retruc));
            Assert.IsTrue(bets.Accept(ScoreBoard.Player));

            // Ahora el rival cantó Retruc, por lo que el derecho a subir a Quatre val vuelve al jugador
            Assert.IsTrue(bets.CanSideRaise(ScoreBoard.Player));
            Assert.IsFalse(bets.CanSideRaise(ScoreBoard.Opponent));
        }

        [Test]
        public void ApplyHand_SumaEnvitPrimeroYGanaQuienLlegaA15PorEnvitAunqueElOtroGaneElTruc()
        {
            var score = new ScoreBoard(15);
            score.Add(ScoreBoard.Player, 13);
            score.Add(ScoreBoard.Opponent, 13);

            // Jugador tiene envit 33 (7+6 de oros), pero pierde las bazas contra As de espadas y As de bastos
            var hand = new TrucHand(
                new[] { new CardModel(Suit.Oros, 7), new CardModel(Suit.Oros, 6), new CardModel(Suit.Copas, 4) },
                new[] { new CardModel(Suit.Espadas, 1), new CardModel(Suit.Bastos, 1), new CardModel(Suit.Copas, 5) },
                openingSide: ScoreBoard.Player);

            Assert.IsTrue(hand.TryApply(PlayerAction.CallEnvit(ScoreBoard.Player)));
            Assert.IsTrue(hand.TryApply(PlayerAction.Accept(ScoreBoard.Opponent)));
            Assert.IsTrue(hand.TryApply(PlayerAction.CallTruc(ScoreBoard.Player)));
            Assert.IsTrue(hand.TryApply(PlayerAction.Accept(ScoreBoard.Opponent)));

            // El rival gana 2 bazas (Truc vale 2 puntos -> le llevaría a 15 si contase)
            Assert.IsTrue(hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));
            Assert.IsTrue(hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0)));
            Assert.IsTrue(hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0)));
            Assert.IsTrue(hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));

            Assert.AreEqual(HandPhase.Finished, hand.Phase);
            Assert.AreEqual(ScoreBoard.Player, hand.EnvitWinner);
            Assert.AreEqual(ScoreBoard.Opponent, hand.Winner);

            HandScoreSummary summary = score.ApplyHand(hand);

            Assert.IsTrue(summary.MatchFinished);
            Assert.IsTrue(summary.MatchEndedByEnvit);
            Assert.AreEqual(ScoreBoard.Player, summary.MatchWinner);
            Assert.AreEqual(ScoreBoard.Player, score.Winner);
            Assert.AreEqual(15, score.PlayerScore);
            Assert.AreEqual(13, score.OpponentScore);
            Assert.AreEqual(2, summary.EnvitPointsApplied);
            Assert.AreEqual(0, summary.TrucPointsApplied);
        }

        [Test]
        public void ApplyHand_RivalGanaPorEnvitAntesQueJugadorPorTrucSiAmbosLleganA15()
        {
            var score = new ScoreBoard(15);
            score.Add(ScoreBoard.Player, 14);
            score.Add(ScoreBoard.Opponent, 13);

            // Rival tiene envit 31 (6+5 de bastos), pero el jugador gana 2 bazas con As de espadas y 7 de espadas
            var hand = new TrucHand(
                new[] { new CardModel(Suit.Espadas, 1), new CardModel(Suit.Espadas, 7), new CardModel(Suit.Copas, 4) },
                new[] { new CardModel(Suit.Bastos, 6), new CardModel(Suit.Bastos, 5), new CardModel(Suit.Copas, 5) },
                openingSide: ScoreBoard.Player);

            Assert.IsTrue(hand.TryApply(PlayerAction.CallEnvit(ScoreBoard.Player)));
            Assert.IsTrue(hand.TryApply(PlayerAction.Accept(ScoreBoard.Opponent)));

            Assert.IsTrue(hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));
            Assert.IsTrue(hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0)));
            Assert.IsTrue(hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));
            Assert.IsTrue(hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0)));

            Assert.AreEqual(HandPhase.Finished, hand.Phase);
            Assert.AreEqual(ScoreBoard.Opponent, hand.EnvitWinner);
            Assert.AreEqual(ScoreBoard.Player, hand.Winner);

            HandScoreSummary summary = score.ApplyHand(hand);

            Assert.IsTrue(summary.MatchEndedByEnvit);
            Assert.AreEqual(ScoreBoard.Opponent, score.Winner);
            Assert.AreEqual(15, score.OpponentScore);
            Assert.AreEqual(14, score.PlayerScore);
            Assert.AreEqual(0, summary.TrucPointsApplied);
        }

        [Test]
        public void ApplyHand_AplicaEnvitYTrucCuandoNadieLlegaAlObjetivoConElEnvit()
        {
            var score = new ScoreBoard(15);
            score.Add(ScoreBoard.Player, 5);
            score.Add(ScoreBoard.Opponent, 6);

            var hand = new TrucHand(
                new[] { new CardModel(Suit.Oros, 7), new CardModel(Suit.Oros, 6), new CardModel(Suit.Copas, 4) },
                new[] { new CardModel(Suit.Espadas, 1), new CardModel(Suit.Bastos, 1), new CardModel(Suit.Copas, 5) },
                openingSide: ScoreBoard.Player);

            hand.TryApply(PlayerAction.CallEnvit(ScoreBoard.Player));
            hand.TryApply(PlayerAction.Accept(ScoreBoard.Opponent));
            hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0));
            hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0));
            hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0));
            hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0));

            HandScoreSummary summary = score.ApplyHand(hand);

            Assert.IsFalse(summary.MatchFinished);
            Assert.IsFalse(summary.MatchEndedByEnvit);
            Assert.AreEqual(7, score.PlayerScore);
            Assert.AreEqual(7, score.OpponentScore);
            Assert.AreEqual(2, summary.PointsFor(ScoreBoard.Player));
            Assert.AreEqual(1, summary.PointsFor(ScoreBoard.Opponent));
        }
    }
}
