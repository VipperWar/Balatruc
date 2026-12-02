using Balatruc.Core.Items;
using NUnit.Framework;

namespace Balatruc.Tests
{
    /// <summary>Barra de carga de los objetos activos (estilo Isaac).</summary>
    public sealed class ActiveChargeTests
    {
        [Test]
        public void Full_StartsFullAndCanBeUsed()
        {
            var charge = ActiveCharge.Full(3);
            Assert.AreEqual(3, charge.charge);
            Assert.IsTrue(charge.IsFull(3));
        }

        [Test]
        public void Victories_NormalGivesOne_GuardianOrBossGivesTwo()
        {
            Assert.AreEqual(1, ActiveCharge.ForVictory(false));
            Assert.AreEqual(2, ActiveCharge.ForVictory(true));

            var charge = ActiveCharge.Empty.Add(ActiveCharge.ForVictory(false), 4);
            Assert.AreEqual(1, charge.charge);
            charge = charge.Add(ActiveCharge.ForVictory(true), 4);
            Assert.AreEqual(3, charge.charge);
            Assert.IsFalse(charge.IsFull(4));
        }

        [Test]
        public void Add_OverflowIsLost()
        {
            var charge = ActiveCharge.Empty.Add(2, 3).Add(2, 3);
            Assert.AreEqual(3, charge.charge);
            Assert.IsTrue(charge.IsFull(3));
        }

        [Test]
        public void Tick_FillsAfterTheSeconds_AndStopsWhenFull()
        {
            var charge = ActiveCharge.Empty.Tick(5f, 10f, 1);
            Assert.AreEqual(0, charge.charge);
            Assert.AreEqual(0.5f, charge.Fill(1, 10f, byTime: true), 1e-4f);

            charge = charge.Tick(5f, 10f, 1);
            Assert.IsTrue(charge.IsFull(1));
            Assert.AreEqual(0f, charge.timer);

            charge = charge.Tick(100f, 10f, 1);
            Assert.AreEqual(1, charge.charge, "Llena no acumula tiempo");
            Assert.AreEqual(0f, charge.timer);
        }

        [Test]
        public void Victory_AlsoFillsATimedBar()
        {
            var charge = ActiveCharge.Empty.Tick(3f, 10f, 1).Add(ActiveCharge.ForVictory(false), 1);
            Assert.IsTrue(charge.IsFull(1));
            Assert.AreEqual(0f, charge.timer);
        }

        [Test]
        public void Fill_CountsPartsForVictoryBars()
        {
            var charge = ActiveCharge.Empty.Add(1, 4);
            Assert.AreEqual(0.25f, charge.Fill(4, 0f, byTime: false), 1e-4f);
            Assert.AreEqual(0f, ActiveCharge.Empty.Fill(4, 0f, byTime: false));
        }

        [Test]
        public void Parts_AreClampedBetweenOneAndMax()
        {
            Assert.AreEqual(1, ActiveCharge.ClampParts(0));
            Assert.AreEqual(ActiveCharge.MaxParts, ActiveCharge.ClampParts(99));
        }
    }
}
