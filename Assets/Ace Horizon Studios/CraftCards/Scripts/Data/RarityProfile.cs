using UnityEngine;

namespace CraftCards
{
    // --- Enums ---
    public enum HoloAnimationType
    {
        LinearSweep,    // Scanning light
        DiagonalRain,   // Matrix effect
        RainbowLoop,    // RGB Gamer style
        GlitchJump,     // Cyberpunk random offset
        StaticParallax, // Mouse interaction only
        PulsingGlow     // Breathing effect
    }

    public enum HoloBlendMode
    {
        Additive,       // Best for lights/holograms
        Multiply,       // Darkens
        Screen,         // Soft light
        Overlay         // Contrast
    }

    /// <summary>
    /// Defines the visual style for a card rarity (Common, Legendary, etc).
    /// Controls Frames, Backgrounds, Fonts, and the Holographic VFX system.
    /// </summary>
    [CreateAssetMenu(menuName = "CraftCards/Rarity Profile", fileName = "NewRarity")]
    public class RarityProfile : ScriptableObject
    {
        #region Base Style
        [Header("Frame Style")]
        [Tooltip("Name displayed in UI or used for logic.")]
        public string rarityName = "Common";

        [Tooltip("Multiplies the frame sprite color.")]
        public Color frameTint = Color.white;

        [Tooltip("Overrides the default card frame.")]
        public Sprite frameOverride;

        [Header("Background Style")]
        [Tooltip("Overrides the default card background.")]
        public Sprite backgroundOverride;

        [Tooltip("Tints the background.")]
        public Color backgroundTint = Color.white;

        [Header("Typography")]
        public TMPro.TMP_FontAsset fontOverride;
        public Color nameColor = Color.white;
        #endregion

        #region Holographic VFX
        [Space(15)]
        [Header("HOLOGRAPHIC SYSTEM")]

        [Tooltip("Enable dynamic foil effects for this rarity.")]
        public bool isHolographic = false;

        [Header("Texture & Blending")]
        [Tooltip("The noise or pattern texture. Import setting 'Wrap Mode' must be 'Repeat'.")]
        public Texture2D holoTexture;
        public HoloBlendMode blendMode = HoloBlendMode.Additive;

        [Header("Animation Logic")]
        public HoloAnimationType animationType = HoloAnimationType.DiagonalRain;

        [Range(0.1f, 5f)]
        [Tooltip("Global speed multiplier for the effect.")]
        public float speed = 1f;

        [Tooltip("Tiling scale (X, Y). Smaller numbers = Bigger pattern.")]
        public Vector2 tiling = new Vector2(0.3f, 0.3f);

        [Header("Color & Intensity")]
        [Tooltip("Cycles through RGB spectrum.")]
        public bool rainbowMode = false;

        [Range(0f, 1f)] public float minAlpha = 0.3f;
        [Range(0f, 1f)] public float maxAlpha = 0.8f;

        [Range(1f, 5f)]
        [Tooltip("Boosts the brightness of the additive shader.")]
        public float brightness = 1.5f;

        [Header("Special FX")]
        public bool enableScanlines = true;
        [Range(10, 100)] public float scanlineDensity = 50f;
        [Range(0, 5)] public float scanlineSpeed = 0.5f;

        public bool enableRimLight = true;
        [Range(0, 1)] public float rimStrength = 0.3f;

        [Range(0f, 2f)]
        [Tooltip("Intensity for Glitch or Pulse animations.")]
        public float distortionAmount = 0.3f;
        #endregion

        /// <summary>
        /// Returns a user-friendly description for the editor.
        /// </summary>
        public string GetAnimationDescription()
        {
            return animationType switch
            {
                HoloAnimationType.LinearSweep => "Scanning light passing horizontally.",
                HoloAnimationType.DiagonalRain => "Falling diagonal shimmer (Foil effect).",
                HoloAnimationType.RainbowLoop => "Full RGB color cycle.",
                HoloAnimationType.GlitchJump => "Randomized positional jumps (Cyberpunk).",
                HoloAnimationType.PulsingGlow => "Smooth breathing zoom in/out.",
                HoloAnimationType.StaticParallax => "Only moves when mouse hovers.",
                _ => "Custom animation."
            };
        }
    }
}