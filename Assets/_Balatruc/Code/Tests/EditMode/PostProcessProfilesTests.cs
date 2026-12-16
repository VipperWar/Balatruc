using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Balatruc.Tests
{
    /// <summary>Los perfiles de postprocesado respetan lo decidido en el plan (Rendering, fase 3).</summary>
    public sealed class PostProcessProfilesTests
    {
        private static readonly HashSet<System.Type> Allowed = new HashSet<System.Type>
        {
            typeof(Tonemapping), typeof(Bloom), typeof(Vignette), typeof(WhiteBalance), typeof(ColorAdjustments), typeof(SplitToning),
        };

        [TestCase("PP_Base")]
        [TestCase("PP_Sector_Dream")]
        [TestCase("PP_Sector_School")]
        [TestCase("PP_State_Duel")]
        public void ProfileOnlyUsesAgreedEffects(string name)
        {
            var profile = Load(name);
            Assert.IsNotEmpty(profile.components);
            foreach (var effect in profile.components)
                Assert.IsTrue(Allowed.Contains(effect.GetType()), $"{name}: {effect.GetType().Name} no se usa en el juego.");
            if (profile.TryGet<Tonemapping>(out var tonemapping) && tonemapping.mode.overrideState)
                Assert.AreEqual(TonemappingMode.Neutral, tonemapping.mode.value);
        }

        [Test]
        public void BaseProfileSetsNeutralTonemapping()
        {
            Assert.IsTrue(Load("PP_Base").TryGet<Tonemapping>(out var tonemapping));
            Assert.IsTrue(tonemapping.mode.overrideState);
            Assert.AreEqual(TonemappingMode.Neutral, tonemapping.mode.value);
        }

        private static VolumeProfile Load(string name)
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>($"Assets/_Balatruc/Settings/Rendering/{name}.asset");
            Assert.IsNotNull(profile, $"Falta {name}. Ejecuta Balatruc > Rendering > Configurar escenas de mapa.");
            return profile;
        }
    }
}
