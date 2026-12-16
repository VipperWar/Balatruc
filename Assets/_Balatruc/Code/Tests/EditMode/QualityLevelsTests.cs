using Balatruc.Run;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Balatruc.Tests
{
    /// <summary>Niveles de calidad del proyecto y paso de los índices que ya hubiera guardados (Rendering, fase 4).</summary>
    public sealed class QualityLevelsTests
    {
        [Test]
        public void ProjectHasLowMediumAndHigh() =>
            CollectionAssert.AreEqual(new[] { "Low", "Medium", "High" }, QualitySettings.names);

        [TestCase(0, 1)]
        [TestCase(1, 2)]
        [TestCase(2, 4)]
        public void EachLevelHasItsOwnAsset(int level, int msaa)
        {
            var asset = QualitySettings.GetRenderPipelineAssetAt(level) as UniversalRenderPipelineAsset;
            Assert.IsNotNull(asset, "Ejecuta Balatruc > Rendering > Configurar escenas de mapa.");
            Assert.AreEqual(msaa, asset.msaaSampleCount);
        }

        [Test]
        public void AllLevelsHaveTheSameNumberOfRenderers()
        {
            int Count(int level) => ((UniversalRenderPipelineAsset)QualitySettings.GetRenderPipelineAssetAt(level)).rendererDataList.Length;
            Assert.AreEqual(Count(2), Count(0));
            Assert.AreEqual(Count(2), Count(1));
        }

        [TestCase(0, 0)]
        [TestCase(1, 0)]
        [TestCase(2, 1)]
        [TestCase(3, 1)]
        [TestCase(4, 2)]
        [TestCase(5, 2)]
        public void OldLevelsMapToTheNewOnes(int old, int expected) => Assert.AreEqual(expected, DisplayOptions.FromOldQuality(old));
    }
}
