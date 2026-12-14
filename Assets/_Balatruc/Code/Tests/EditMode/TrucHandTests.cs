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
            Assert.AreEqual(2, hand.PlayerTrucWins);
        }

        [Test]
        public void CambiarCarta_EnSuTurno_CambiaLaManoYRecalculaElEnvit()
        {
            var hand = new TrucHand(
                Cards((Suit.Oros, 3), (Suit.Espadas, 7), (Suit.Copas, 4)),
                Cards((Suit.Copas, 7), (Suit.Oros, 4), (Suit.Bastos, 5)));
            var nueva = new CardModel(Suit.Oros, 6);

            Assert.IsTrue(hand.TryReplaceCard(ScoreBoard.Player, 2, nueva));

            Assert.AreSame(nueva, hand.GetHand(ScoreBoard.Player)[2]);
            Assert.AreEqual(3, hand.GetHand(ScoreBoard.Player).Count);
            Assert.AreEqual(EnvitCalculator.Calculate(hand.GetHand(ScoreBoard.Player)), hand.PlayerEnvit);
        }

        [Test]
        public void CambiarCarta_FueraDeSuTurnoOIndiceMalo_NoHaceNada()
        {
            var hand = new TrucHand(
                Cards((Suit.Oros, 3), (Suit.Espadas, 7), (Suit.Copas, 4)),
                Cards((Suit.Copas, 7), (Suit.Oros, 4), (Suit.Bastos, 5)));

            Assert.IsFalse(hand.TryReplaceCard(ScoreBoard.Opponent, 0, new CardModel(Suit.Oros, 6)));
            Assert.IsFalse(hand.TryReplaceCard(ScoreBoard.Player, 3, new CardModel(Suit.Oros, 6)));
            Assert.IsFalse(hand.TryReplaceCard(ScoreBoard.Player, 0, null));
        }

        [Test]
        public void CambiarCarta_TrasLaPrimeraBaza_NoCambiaElEnvit()
        {
            var hand = new TrucHand(
                Cards((Suit.Oros, 3), (Suit.Espadas, 7), (Suit.Copas, 4)),
                Cards((Suit.Copas, 7), (Suit.Oros, 4), (Suit.Bastos, 5)));
            int envit = hand.PlayerEnvit;
            hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0));   // 3 de oros gana al 7 de copas
            hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0));

            Assert.AreEqual(ScoreBoard.Player, hand.Turn);
            Assert.IsTrue(hand.TryReplaceCard(ScoreBoard.Player, 1, new CardModel(Suit.Espadas, 6)));
            Assert.AreEqual(envit, hand.PlayerEnvit);
        }

        [Test]
        public void PardaHaceQueVuelvaASalirQuienAbrioLaBaza()
        {
            var hand = new TrucHand(
                Cards((Suit.Oros, 3), (Suit.Oros, 4), (Suit.Espadas, 7)),
                Cards((Suit.Copas, 3), (Suit.Copas, 5), (Suit.Bastos, 4)));

            hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0));
            hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0));

            Assert.IsTrue(hand.LastTruc.IsTie);
            Assert.AreEqual(ScoreBoard.Player, hand.Turn);
            Assert.AreEqual(-1, hand.TrucWinners[0]);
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

        [Test]
        public void SubirTrucARetrucYAceptarNoCambiaElTurnoDeCartas()
        {
            var hand = new TrucHand(
                Cards((Suit.Oros, 3), (Suit.Espadas, 7), (Suit.Copas, 4)),
                Cards((Suit.Copas, 7), (Suit.Oros, 4), (Suit.Bastos, 5)),
                openingSide: ScoreBoard.Player);

            Assert.AreEqual(ScoreBoard.Player, hand.Turn);
            Assert.IsTrue(hand.TryApply(PlayerAction.CallTruc(ScoreBoard.Player)));
            Assert.IsTrue(hand.TryApply(PlayerAction.Raise(ScoreBoard.Opponent, (int)TrucLevel.Retruc)));
            Assert.IsTrue(hand.TryApply(PlayerAction.Accept(ScoreBoard.Player)));

            Assert.AreEqual(HandPhase.AwaitingAction, hand.Phase);
            Assert.AreEqual(TrucLevel.Retruc, hand.Bets.Level);
            Assert.AreEqual(ScoreBoard.Player, hand.Turn);
            Assert.IsFalse(hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0)));
            Assert.IsTrue(hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));
        }

        [Test]
        public void SubirTrucTrasCartaDelRivalNoPermiteQueElRivalTireDosVeces()
        {
            var hand = new TrucHand(
                Cards((Suit.Oros, 3), (Suit.Espadas, 7), (Suit.Copas, 4)),
                Cards((Suit.Copas, 7), (Suit.Oros, 4), (Suit.Bastos, 5)),
                openingSide: ScoreBoard.Opponent);

            // El rival abre la baza tirando su primera carta; ahora toca al jugador responder
            Assert.IsTrue(hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0)));
            Assert.AreEqual(ScoreBoard.Player, hand.Turn);
            Assert.AreEqual(ScoreBoard.Opponent, hand.CurrentTrucFirstSide);

            // El jugador canta Truc, el rival sube a Retruc y el jugador acepta
            Assert.IsTrue(hand.TryApply(PlayerAction.CallTruc(ScoreBoard.Player)));
            Assert.IsTrue(hand.TryApply(PlayerAction.Raise(ScoreBoard.Opponent, (int)TrucLevel.Retruc)));
            Assert.IsTrue(hand.TryApply(PlayerAction.Accept(ScoreBoard.Player)));

            // Debe seguir tocando al jugador responder a la baza, nunca al rival tirar otra vez
            Assert.AreEqual(ScoreBoard.Player, hand.Turn);
            Assert.IsFalse(hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Opponent, 0)));
            Assert.IsTrue(hand.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, 0)));
            Assert.AreEqual(1, hand.TrucWinners.Count);
        }

        [Test]
        public void RetirarseEnTurnoPropioFuncionaAunqueElRivalSubieraElTruc()
        {
            var hand = new TrucHand(
                Cards((Suit.Oros, 4), (Suit.Espadas, 5), (Suit.Copas, 4)),
                Cards((Suit.Espadas, 1), (Suit.Bastos, 1), (Suit.Espadas, 7)),
                openingSide: ScoreBoard.Player);

            Assert.IsTrue(hand.TryApply(PlayerAction.CallTruc(ScoreBoard.Player)));
            Assert.IsTrue(hand.TryApply(PlayerAction.Raise(ScoreBoard.Opponent, (int)TrucLevel.Retruc)));
            Assert.IsTrue(hand.TryApply(PlayerAction.Accept(ScoreBoard.Player)));

            Assert.AreEqual(ScoreBoard.Player, hand.Turn);
            Assert.IsTrue(hand.TryApply(PlayerAction.Fold(ScoreBoard.Player)));
            Assert.AreEqual(HandPhase.Finished, hand.Phase);
            Assert.AreEqual(ScoreBoard.Opponent, hand.Winner);
            Assert.AreEqual(3, hand.PointsAwarded);
        }

        [Test]
        public void SubidaInvalidaEnRespuestaNoMutaElNivelDeApuesta()
        {
            var hand = new TrucHand(
                Cards((Suit.Oros, 3), (Suit.Espadas, 7), (Suit.Copas, 4)),
                Cards((Suit.Copas, 7), (Suit.Oros, 4), (Suit.Bastos, 5)),
                openingSide: ScoreBoard.Player);

            Assert.IsTrue(hand.TryApply(PlayerAction.CallTruc(ScoreBoard.Player)));
            // Intentar saltar directamente de Truc a JocFora debe fallar sin aceptar el Truc ni cambiar fase
            Assert.IsFalse(hand.TryApply(PlayerAction.Raise(ScoreBoard.Opponent, (int)TrucLevel.JocFora)));
            Assert.AreEqual(HandPhase.AwaitingBetResponse, hand.Phase);
            Assert.AreEqual(TrucLevel.None, hand.Bets.Level);
            Assert.AreEqual(TrucLevel.Truc, hand.Bets.PendingLevel);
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
