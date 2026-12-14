using Balatruc.Core.Economy;
using Balatruc.Core.Map;
using NUnit.Framework;

namespace Balatruc.Tests
{
    /// <summary>Garbanzos de la bolsa: recompensa de los duelos e interés.</summary>
    public sealed class ChickpeaRulesTests
    {
        [Test]
        public void Reward_DefaultFollowsGdd_FifteenOrMore()
        {
            var table = DuelRewardTable.Default;
            Assert.AreEqual(15, table.For(DuelKind.Normal));
            Assert.GreaterOrEqual(table.For(DuelKind.Guardian), 15);
            Assert.GreaterOrEqual(table.For(DuelKind.Boss), table.For(DuelKind.Guardian));
        }

        [Test]
        public void Reward_NeverNegative()
        {
            var table = new DuelRewardTable { normal = -3, guardian = 0, boss = 7 };
            Assert.AreEqual(0, table.For(DuelKind.Normal));
            Assert.AreEqual(0, table.For(DuelKind.Guardian));
            Assert.AreEqual(7, table.For(DuelKind.Boss));
        }

        [Test]
        public void Interest_OnePerFive_UpToMax()
        {
            Assert.AreEqual(0, ChickpeaRules.Interest(4, 5, 10));
            Assert.AreEqual(1, ChickpeaRules.Interest(5, 5, 10));
            Assert.AreEqual(4, ChickpeaRules.Interest(23, 5, 10));
            Assert.AreEqual(10, ChickpeaRules.Interest(50, 5, 10));
            Assert.AreEqual(10, ChickpeaRules.Interest(200, 5, 10));
        }

        [Test]
        public void Interest_ZeroWithEmptyBagOrBadParameters()
        {
            Assert.AreEqual(0, ChickpeaRules.Interest(0, 5, 10));
            Assert.AreEqual(0, ChickpeaRules.Interest(-5, 5, 10));
            Assert.AreEqual(0, ChickpeaRules.Interest(50, 0, 10));
            Assert.AreEqual(0, ChickpeaRules.Interest(50, 5, 0));
        }

        [Test]
        public void GuardianOrBoss_OnlyThoseTwo()
        {
            Assert.IsFalse(DuelKind.Normal.IsGuardianOrBoss());
            Assert.IsTrue(DuelKind.Guardian.IsGuardianOrBoss());
            Assert.IsTrue(DuelKind.Boss.IsGuardianOrBoss());
        }
    }
}
