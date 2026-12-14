using System;
using System.Collections.Generic;
using Balatruc.Core.Cards;
using Balatruc.Core.Map;
using Balatruc.Data;
using NUnit.Framework;

namespace Balatruc.Tests
{
    /// <summary>Efectos de los objetos con un contexto falso (sin run ni escena).</summary>
    public sealed class ItemEffectsTests
    {
        private sealed class FakeContext : IItemContext
        {
            public int Chickpeas { get; set; }
            public int FloorIndex { get; set; }
            public bool IsTutorial { get; set; }
            public IDuelEncounter CurrentEncounter { get; set; }
            public IDuelSession CurrentDuel { get; set; }
            public int Refunds { get; private set; }
            public void RefundCompanionUse() => Refunds++;
            public void AddChickpeas(int amount) => Chickpeas = System.Math.Max(0, Chickpeas + amount);
            public int Keys { get; set; }
            public void AddKeys(int amount) => Keys = System.Math.Max(0, Keys + amount);
            public int ConcealedSecretRoomsNextToPlayer { get; set; }
            public int PaintRequests { get; private set; }
            public void ChooseDeckCardToPaint() => PaintRequests++;
            public int Revealed { get; private set; }

            public int RevealSecretRoomsNextToPlayer()
            {
                int count = ConcealedSecretRoomsNextToPlayer;
                Revealed += count;
                ConcealedSecretRoomsNextToPlayer = 0;
                return count;
            }
        }

        private sealed class FakeEncounter : IDuelEncounter
        {
            public DuelKind Kind { get; set; }
            public bool IsPending { get; set; } = true;
            public bool CanBeSkipped { get; set; }
            public bool Skipped { get; private set; }
            public int PlayerStart { get; private set; }
            public int RivalStart { get; private set; }

            public void Skip()
            {
                if (CanBeSkipped) Skipped = true;
            }

            public void AddStartScore(int player, int rival)
            {
                PlayerStart += player;
                RivalStart += rival;
            }
        }

        private sealed class FakeDuel : IDuelSession
        {
            public bool PlayerCanAct { get; set; } = true;
            public int PlayerScore { get; set; }
            public int RivalScore { get; set; }
            public int TargetScore { get; set; } = 15;
            public IReadOnlyList<CardModel> PlayerHand { get; set; } = Array.Empty<CardModel>();
            public IReadOnlyList<CardModel> RivalHand { get; set; } = Array.Empty<CardModel>();
            public bool CanSetAsideCard { get; set; } = true;
            public int SetAsideIndex { get; private set; } = -1;
            public int ChooseAnswer { get; set; } = -1;
            public readonly List<string> Said = new List<string>();

            public bool SetAsideCardForNextHand(int playerHandIndex)
            {
                if (!CanSetAsideCard) return false;
                SetAsideIndex = playerHandIndex;
                return true;
            }

            public void Announce(string message) => Said.Add(message);
            public void ChooseCard(string prompt, IReadOnlyList<CardModel> cards, Action<int> onChosen) => onChosen(ChooseAnswer);
        }

        // ------------------------------------------------------------------ Hucha de cerdito

        [Test]
        public void Key_AddsOneKeyEachTime()
        {
            var context = new FakeContext();
            var key = new GrantKeysEffect();

            key.Apply(context);
            key.Apply(context);

            Assert.AreEqual(2, context.Keys); // se acumulan, como en Isaac
        }

        [Test]
        public void Key_NegativeAmountNeverGoesBelowZero()
        {
            var context = new FakeContext { Keys = 1 };
            new GrantKeysEffect { amount = -3 }.Apply(context);
            Assert.AreEqual(0, context.Keys);
        }

        [Test]
        public void Piggy_PaysInterestWhenLeavingAFloor()
        {
            var context = new FakeContext { Chickpeas = 23 };
            var piggy = new ChickpeaInterestEffect { perChickpeas = 5, maxPerFloor = 10 };

            piggy.OnRunEvent(context, new RunEvent(RunEventKind.FloorLeft, floorIndex: 0));

            Assert.AreEqual(27, context.Chickpeas); // +4
        }

        [Test]
        public void Piggy_CapsAtMaxPerFloor()
        {
            var context = new FakeContext { Chickpeas = 120 };
            new ChickpeaInterestEffect { perChickpeas = 5, maxPerFloor = 10 }
                .OnRunEvent(context, new RunEvent(RunEventKind.FloorLeft));
            Assert.AreEqual(130, context.Chickpeas);
        }

        [Test]
        public void Piggy_DoesNothingOnPickupOrOtherEvents()
        {
            var context = new FakeContext { Chickpeas = 50 };
            var piggy = new ChickpeaInterestEffect();

            piggy.Apply(context);
            piggy.OnRunEvent(context, new RunEvent(RunEventKind.DuelWon, DuelKind.Guardian));
            piggy.OnRunEvent(context, new RunEvent(RunEventKind.DuelLost));
            piggy.OnRunEvent(context, RunEvent.DuelStarting(new DuelPreparation(DuelKind.Normal), 0));

            Assert.AreEqual(50, context.Chickpeas);
        }

        [Test]
        public void Piggy_EmptyBag_NoInterest()
        {
            var context = new FakeContext { Chickpeas = 4 };
            new ChickpeaInterestEffect().OnRunEvent(context, new RunEvent(RunEventKind.FloorLeft));
            Assert.AreEqual(4, context.Chickpeas);
        }

        // ------------------------------------------------------------------ Ristra de petardos

        [Test]
        public void Firecrackers_CannotBeUsedWithoutADuelNearby()
        {
            var context = new FakeContext();
            var firecrackers = new ScareCorridorRivalEffect();

            Assert.IsFalse(firecrackers.CanApply(context));
            Assert.DoesNotThrow(() => firecrackers.Apply(context));
        }

        [Test]
        public void Firecrackers_NormalRivalFlees()
        {
            var rival = new FakeEncounter { Kind = DuelKind.Normal, CanBeSkipped = true };
            var context = new FakeContext { CurrentEncounter = rival };
            var firecrackers = new ScareCorridorRivalEffect { guardianHeadStart = 3 };

            Assert.IsTrue(firecrackers.CanApply(context));
            firecrackers.Apply(context);

            Assert.IsTrue(rival.Skipped);
            Assert.AreEqual(0, rival.PlayerStart);
        }

        [TestCase(DuelKind.Guardian)]
        [TestCase(DuelKind.Boss)]
        public void Firecrackers_GuardianOrBossDoesNotFlee_ButYouStartAhead(DuelKind kind)
        {
            var rival = new FakeEncounter { Kind = kind, CanBeSkipped = false };
            var context = new FakeContext { CurrentEncounter = rival };
            var firecrackers = new ScareCorridorRivalEffect { guardianHeadStart = 3 };

            Assert.IsTrue(firecrackers.CanApply(context));
            firecrackers.Apply(context);

            Assert.IsFalse(rival.Skipped);
            Assert.AreEqual(3, rival.PlayerStart);
            Assert.AreEqual(0, rival.RivalStart);
        }

        [Test]
        public void Firecrackers_NormalRivalThatCannotFlee_IsUnavailable()
        {
            // Tutorial: el rival normal no se puede pasar, así que los petardos no se gastan.
            var rival = new FakeEncounter { Kind = DuelKind.Normal, CanBeSkipped = false };
            var context = new FakeContext { CurrentEncounter = rival, IsTutorial = true };

            Assert.IsFalse(new ScareCorridorRivalEffect().CanApply(context));
        }

        [Test]
        public void Firecrackers_NoHeadStart_GuardianIsUnavailable()
        {
            var rival = new FakeEncounter { Kind = DuelKind.Guardian };
            var context = new FakeContext { CurrentEncounter = rival };
            Assert.IsFalse(new ScareCorridorRivalEffect { guardianHeadStart = 0 }.CanApply(context));
        }

        // ------------------------------------------------------------------ Pau, el de las señas

        [Test]
        public void Pau_OnlyInsideADuel()
        {
            var pau = new SignalRivalTopCardsEffect();
            Assert.IsFalse(pau.CanApply(new FakeContext()));
            Assert.IsTrue(pau.CanApply(new FakeContext { CurrentDuel = new FakeDuel() }));
            Assert.DoesNotThrow(() => pau.Apply(new FakeContext()));
        }

        [Test]
        public void Pau_NamesTheRivalsTopCards_InOrder()
        {
            var duel = new FakeDuel
            {
                RivalHand = new[] { new CardModel(Suit.Oros, 7), new CardModel(Suit.Copas, 3), new CardModel(Suit.Espadas, 1) }
            };
            new SignalRivalTopCardsEffect().Apply(new FakeContext { CurrentDuel = duel });

            Assert.AreEqual(1, duel.Said.Count);
            Assert.AreEqual("Pau te hace una seña: el rival lleva el as de espadas y el 7 de oros.", duel.Said[0]);
        }

        [Test]
        public void Pau_NoTopCards()
        {
            string signal = SignalRivalTopCardsEffect.Signal(new[]
            {
                new CardModel(Suit.Copas, 3), new CardModel(Suit.Oros, 6), new CardModel(Suit.Copas, 7)
            });
            StringAssert.Contains("no lleva ninguna carta grande", signal);
        }

        [Test]
        public void Pau_ThreeTopCards_ListedWithCommas()
        {
            string signal = SignalRivalTopCardsEffect.Signal(new[]
            {
                new CardModel(Suit.Espadas, 7), new CardModel(Suit.Bastos, 1), new CardModel(Suit.Espadas, 1)
            });
            Assert.AreEqual("Pau te hace una seña: el rival lleva el as de espadas, el as de bastos y el 7 de espadas.", signal);
        }

        // ------------------------------------------------------------------ Trufa

        private static FakeDuel DuelWithHand() => new FakeDuel
        {
            PlayerHand = new[] { new CardModel(Suit.Oros, 3), new CardModel(Suit.Espadas, 1), new CardModel(Suit.Copas, 4) }
        };

        [Test]
        public void Trufa_NeedsADuelWhereACardCanBeSetAside()
        {
            var trufa = new BuryCardForNextHandEffect();
            Assert.IsFalse(trufa.CanApply(new FakeContext()));
            Assert.IsFalse(trufa.CanApply(new FakeContext { CurrentDuel = new FakeDuel { CanSetAsideCard = false } }));
            Assert.IsFalse(trufa.CanApply(new FakeContext { CurrentDuel = new FakeDuel() })); // mano vacía
            Assert.IsTrue(trufa.CanApply(new FakeContext { CurrentDuel = DuelWithHand() }));
        }

        [Test]
        public void Trufa_BuriesTheChosenCard()
        {
            var duel = DuelWithHand();
            duel.ChooseAnswer = 1;
            var context = new FakeContext { CurrentDuel = duel };

            new BuryCardForNextHandEffect().Apply(context);

            Assert.AreEqual(1, duel.SetAsideIndex);
            Assert.AreEqual(0, context.Refunds);
            StringAssert.Contains("Trufa entierra el as de espadas", duel.Said[0]);
        }

        [Test]
        public void Trufa_CancelRefundsTheUse()
        {
            var duel = DuelWithHand();
            duel.ChooseAnswer = -1;
            var context = new FakeContext { CurrentDuel = duel };

            new BuryCardForNextHandEffect().Apply(context);

            Assert.AreEqual(-1, duel.SetAsideIndex);
            Assert.AreEqual(1, context.Refunds);
        }

        [Test]
        public void Trufa_IfTheTableRefuses_RefundsTheUse()
        {
            var duel = DuelWithHand();
            duel.ChooseAnswer = 0;
            duel.CanSetAsideCard = false; // p. ej., ya ha cambiado el turno mientras se elegía
            var context = new FakeContext { CurrentDuel = duel };

            new BuryCardForNextHandEffect().Apply(context);

            Assert.AreEqual(1, context.Refunds);
        }

        [Test]
        public void CardNames_ReadNaturally()
        {
            Assert.AreEqual("el as de espadas", CardNames.WithArticle(new CardModel(Suit.Espadas, 1)));
            Assert.AreEqual("el 7 de oros", CardNames.WithArticle(new CardModel(Suit.Oros, 7)));
            Assert.AreEqual("As de Bastos", CardNames.Short(new CardModel(Suit.Bastos, 1)));
        }

        // ------------------------------------------------------------------ Lentes de la verdad

        [Test]
        public void Lenses_OnlyNextToAConcealedSecretRoom()
        {
            var lenses = new RevealSecretRoomsEffect();
            Assert.IsFalse(lenses.CanApply(new FakeContext()));
            Assert.IsTrue(lenses.CanApply(new FakeContext { ConcealedSecretRoomsNextToPlayer = 1 }));
        }

        [Test]
        public void Lenses_RevealTheSecretRoom()
        {
            var context = new FakeContext { ConcealedSecretRoomsNextToPlayer = 1 };
            var lenses = new RevealSecretRoomsEffect();

            lenses.Apply(context);

            Assert.AreEqual(1, context.Revealed);
            Assert.IsFalse(lenses.CanApply(context)); // ya descubierta: no se vuelven a gastar
        }

        [Test]
        public void Marker_OpensTheCardChoice()
        {
            var context = new FakeContext();

            new RecolorDeckCardEffect().Apply(context);

            Assert.AreEqual(1, context.PaintRequests);
        }

        // ------------------------------------------------------------------ Preparación del duelo

        [Test]
        public void Preparation_StartScore_StaysOneBelowTheTarget()
        {
            var preparation = new DuelPreparation(DuelKind.Guardian, 15);
            preparation.AddStartScore(3, 0);
            preparation.AddStartScore(20, 2);

            Assert.AreEqual(14, preparation.PlayerStartScore);
            Assert.AreEqual(2, preparation.RivalStartScore);
        }
    }
}
