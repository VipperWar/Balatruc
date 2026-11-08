using UnityEngine;
using UnityEngine.UI;

namespace CraftCards
{
    /// <summary>
    /// Manages the custom shader material for holographic/foil effects.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class HoloEffect : MonoBehaviour
    {
        private const string HOLO_SHADER_NAME = "CraftCards/UI/HoloOverlay";

        #region Inspector References
        [Header("Components")]
        [Tooltip("The Image component that will render the holographic overlay.")]
        [SerializeField] private Image _targetImage;

        [Header("Fallback")]
        [Tooltip(
            "Assign the HoloOverlay material here as a fallback. " +
            "This guarantees the shader is included in builds without manual configuration. " +
            "If null, Shader.Find() is used (requires 'Always Included Shaders' setup).")]
        [SerializeField] private Material _fallbackMaterial;
        #endregion

        #region Internal State
        private Material _instancedMaterial;
        private RarityProfile _profile;
        private bool _isHovering;

        // Shader Property IDs (Cached for Performance)
        private static readonly int HoloTexID = Shader.PropertyToID("_HoloTex");
        private static readonly int HoloOffsetID = Shader.PropertyToID("_HoloOffset");
        private static readonly int HoloTilingID = Shader.PropertyToID("_HoloTiling");
        private static readonly int BrightnessID = Shader.PropertyToID("_Brightness");
        private static readonly int ScanlinesID = Shader.PropertyToID("_Scanlines");
        private static readonly int RimStrengthID = Shader.PropertyToID("_RimStrength");

        // Animation Timers
        private float _timeAccumulator;
        private float _glitchTimer;
        private float _hueShiftTimer;

        // Transform Values
        private Vector2 _currentOffset = Vector2.zero;
        private Vector2 _currentTiling = Vector2.one;
        private Vector2 _glitchOffset = Vector2.zero;
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            if (_targetImage == null)
                _targetImage = GetComponent<Image>();
        }

        private void OnDisable() => CleanUpMaterial();
        private void OnDestroy() => CleanUpMaterial();
        #endregion

        // ---------------------------------------------------------------
        // PUBLIC API
        // ---------------------------------------------------------------

        /// <summary>
        /// Initializes the effect based on the provided Rarity Profile.
        /// Safe to call multiple times — previous material instance is properly destroyed.
        /// </summary>
        public void Setup(RarityProfile profile)
        {
            if (profile == null) return;

            _profile = profile;

            if (!profile.isHolographic)
            {
                gameObject.SetActive(false);
                if (_targetImage) _targetImage.enabled = false;
                enabled = false;
                return;
            }

            gameObject.SetActive(true);
            enabled = true;
            if (_targetImage) _targetImage.enabled = true;

            CreateOrUpdateMaterial();
            ApplyStaticProperties();
            ResetTimers();
            UpdateColorAndAlpha();
        }

        /// <summary>
        /// Updates the hover state, adjusting brightness and opacity.
        /// </summary>
        public void SetHoverState(bool isHovering)
        {
            if (!isActiveAndEnabled || _profile == null) return;
            _isHovering = isHovering;
            UpdateColorAndAlpha();
        }

        // ---------------------------------------------------------------
        // PRIVATE — Setup
        // ---------------------------------------------------------------

        private void CreateOrUpdateMaterial()
        {
            CleanUpMaterial();

            Material sourceMaterial = GetSourceMaterial();

            if (sourceMaterial == null)
            {
                Debug.LogError(
                    "[CraftCards] HoloEffect: Could not find shader " +
                    $"'{HOLO_SHADER_NAME}'. " +
                    "Assign a Fallback Material in the HoloEffect inspector, " +
                    "or add the shader to Project Settings > Graphics > " +
                    "Always Included Shaders.",
                    this);
                enabled = false;
                return;
            }

            _instancedMaterial = new Material(sourceMaterial);
            _targetImage.material = _instancedMaterial;
        }

        /// <summary>
        /// Returns the source material to instance from.
        /// Priority: Fallback Material serialized field > Shader.Find (editor only safe path)
        /// </summary>
        private Material GetSourceMaterial()
        {
            // Priority 1: Use serialized fallback — build-safe, no Shader.Find needed
            if (_fallbackMaterial != null) return _fallbackMaterial;

            // Priority 2: Current material on the image already has correct shader
            if (_targetImage.material != null &&
                _targetImage.material.shader != null &&
                _targetImage.material.shader.name == HOLO_SHADER_NAME)
            {
                return _targetImage.material;
            }

            // Priority 3: Shader.Find — works in editor, risky in builds
            Shader shader = Shader.Find(HOLO_SHADER_NAME);

#if UNITY_EDITOR
            if (shader == null)
            {
                Debug.LogWarning(
                    $"[CraftCards] Shader '{HOLO_SHADER_NAME}' not found. " +
                    "Assign a Fallback Material to the HoloEffect component.",
                    this);
            }
#endif
            return shader != null ? new Material(shader) : null;
        }

        private void ApplyStaticProperties()
        {
            if (_instancedMaterial == null || _profile == null) return;

            if (_profile.holoTexture != null)
                _instancedMaterial.SetTexture(HoloTexID, _profile.holoTexture);

            _currentTiling = _profile.tiling;

            _instancedMaterial.SetFloat(
                ScanlinesID,
                _profile.enableScanlines ? _profile.scanlineDensity : 0f);

            _instancedMaterial.SetFloat(
                RimStrengthID,
                _profile.enableRimLight ? _profile.rimStrength : 0f);

            _instancedMaterial.SetFloat(BrightnessID, _profile.brightness);
        }

        private void ResetTimers()
        {
            _timeAccumulator = 0f;
            _glitchTimer = 0f;
            _hueShiftTimer = 0f;
        }

        private void UpdateColorAndAlpha()
        {
            if (_profile == null || _targetImage == null) return;

            float targetAlpha = _isHovering ? _profile.maxAlpha : _profile.minAlpha;
            Color col = _targetImage.color;
            col.a = targetAlpha;
            _targetImage.color = col;
        }

        // ---------------------------------------------------------------
        // PRIVATE — Update Loop
        // ---------------------------------------------------------------

        private void Update()
        {
            if (_profile == null || _instancedMaterial == null) return;

            float dt = Time.deltaTime;
            _timeAccumulator += dt * (_profile.speed * GetAnimationSpeedMultiplier());

            HandleRainbowMode(dt);
            CalculateAnimation(dt);

            _instancedMaterial.SetVector(
                HoloOffsetID,
                new Vector4(_currentOffset.x, _currentOffset.y, 0, 0));

            _instancedMaterial.SetVector(
                HoloTilingID,
                new Vector4(_currentTiling.x, _currentTiling.y, 0, 0));
        }

        private void HandleRainbowMode(float dt)
        {
            if (_profile.rainbowMode)
            {
                _hueShiftTimer += dt * 0.8f * _profile.speed;
                float hue = Mathf.Repeat(_hueShiftTimer, 1f);
                Color rainbow = Color.HSVToRGB(hue, 0.8f, 1f);
                rainbow.a = _targetImage.color.a;
                _targetImage.color = rainbow;
            }
            else
            {
                Color c = Color.white;
                c.a = _targetImage.color.a;
                _targetImage.color = c;
            }
        }

        private void CalculateAnimation(float dt)
        {
            _currentTiling = _profile.tiling;

            switch (_profile.animationType)
            {
                case HoloAnimationType.LinearSweep:
                    _currentOffset.x = Mathf.Repeat(_timeAccumulator * 0.5f, 1f);
                    _currentOffset.y = 0;
                    break;

                case HoloAnimationType.DiagonalRain:
                    _currentOffset.x = _timeAccumulator * 0.2f;
                    _currentOffset.y = _timeAccumulator * 0.5f;
                    break;

                case HoloAnimationType.RainbowLoop:
                    _currentOffset.x = Mathf.Sin(_timeAccumulator * 0.8f) * 0.1f;
                    _currentOffset.y = Mathf.Cos(_timeAccumulator * 0.8f) * 0.1f;
                    break;

                case HoloAnimationType.GlitchJump:
                    HandleGlitchAnimation(dt);
                    break;

                case HoloAnimationType.PulsingGlow:
                    float pulse = Mathf.Sin(_timeAccumulator * 1.5f) * 0.1f;
                    _currentTiling += new Vector2(pulse, pulse);
                    _currentOffset = Vector2.zero;
                    break;

                case HoloAnimationType.StaticParallax:
                    _currentOffset = Vector2.zero;
                    break;
            }

            if (_isHovering &&
                _profile.animationType != HoloAnimationType.GlitchJump)
            {
                ApplyMouseParallax();
            }
        }

        private void HandleGlitchAnimation(float dt)
        {
            _glitchTimer += dt;
            float interval = 0.2f / Mathf.Max(_profile.speed, 0.1f);

            if (_glitchTimer > interval)
            {
                _glitchOffset = new Vector2(
                    Random.Range(-0.2f, 0.2f),
                    Random.Range(-0.2f, 0.2f));

                if (Random.value > 0.8f)
                    _currentTiling = _profile.tiling * Random.Range(0.9f, 1.1f);

                _glitchTimer = 0;
            }
            _currentOffset = _glitchOffset;
        }

        private void ApplyMouseParallax()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            Vector2 mousePos = Input.mousePosition;
            Vector2 normalized = new Vector2(
                mousePos.x / Screen.width - 0.5f,
                mousePos.y / Screen.height - 0.5f);
            _currentOffset += normalized * 0.1f;
#endif
        }

        private float GetAnimationSpeedMultiplier()
        {
            return _profile.animationType switch
            {
                HoloAnimationType.LinearSweep => 0.8f,
                HoloAnimationType.DiagonalRain => 0.6f,
                HoloAnimationType.RainbowLoop => 0.4f,
                HoloAnimationType.GlitchJump => 0.3f,
                HoloAnimationType.PulsingGlow => 0.5f,
                _ => 0.5f
            };
        }

        private void CleanUpMaterial()
        {
            if (_instancedMaterial != null && Application.isPlaying)
            {
                Destroy(_instancedMaterial);
                _instancedMaterial = null;
            }
        }
    }
}