using NUnit.Framework;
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
    }
}
