using Balatruc.Presentation.Hud;
using NUnit.Framework;
using UnityEngine;

namespace Balatruc.Tests
{
    /// <summary>Los botones de la partida siguen la escala de la interfaz mientras caben.</summary>
    public sealed class BetButtonsScaleTests
    {
        private const float PanelBottom = 628f; // Panel_Info_Partida: 28 de margen y 600 de alto

        [Test]
        public void UsesTheRequestedScaleWhenItFits() =>
            Assert.AreEqual(0.75f, BetButtonsView.EscalaQueCabe(0.75f, new Vector2(1440f, 1080f), PanelBottom), 0.001f);

        [TestCase(1440f, 1080f)] // 16:9
        [TestCase(1247f, 1247f)] // 4:3
        [TestCase(1650f, 943f)]  // 21:9
        public void NeverCoversTheInfoPanelNorTheHand(float width, float height)
        {
            float scale = BetButtonsView.EscalaQueCabe(1.5f, new Vector2(width, height), PanelBottom);
            Assert.Less(scale, 1.5f);
            Assert.LessOrEqual(45f + 357f * scale, height - PanelBottom);
            Assert.LessOrEqual(45f + 220f * scale, width * 0.5f - 345f);
        }
    }
}
