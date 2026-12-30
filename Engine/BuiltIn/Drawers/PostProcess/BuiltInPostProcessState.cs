using Engine.Mathematics;
using System.Collections.Generic;

namespace Engine.BuiltIn.Drawers.PostProcess
{
    /// <summary>
    /// Built-in post process drawer state
    /// </summary>
    public class BuiltInPostProcessState : IPostProcessState
    {
        /// <summary>
        /// Max active effects
        /// </summary>
        private const int MaxEffects = 8;

        /// <summary>
        /// Gets the empty effect
        /// </summary>
        public static BuiltInPostProcessState Empty
        {
            get
            {
                return new BuiltInPostProcessState();
            }
        }

        /// <summary>
        /// Effect list
        /// </summary>
        private readonly List<BuiltInPostProcessEffects> effects = [];

        /// <summary>
        /// Gray scale intensity
        /// </summary>
        public float GrayscaleIntensity { get; set; }

        /// <summary>
        /// Sepia intensity
        /// </summary>
        public float SepiaIntensity { get; set; }

        /// <summary>
        /// Grain intensity
        /// </summary>
        public float GrainIntensity { get; set; }

        /// <summary>
        /// Blur intensity
        /// </summary>
        public float BlurIntensity { get; set; }
        /// <summary>
        /// Blur directions
        /// </summary>
        public float BlurDirections { get; set; }
        /// <summary>
        /// Blur quality
        /// </summary>
        public float BlurQuality { get; set; }
        /// <summary>
        /// Blur size
        /// </summary>
        public float BlurSize { get; set; }

        /// <summary>
        /// Vignette intensity
        /// </summary>
        public float VignetteIntensity { get; set; }
        /// <summary>
        /// Vignette outer
        /// </summary>
        public float VignetteOuter { get; set; }
        /// <summary>
        /// Vignette inner
        /// </summary>
        public float VignetteInner { get; set; }

        /// <summary>
        /// Blur & Vignette intensity
        /// </summary>
        public float BlurVignetteIntensity { get; set; }
        /// <summary>
        /// Blur & Vignette directions
        /// </summary>
        public float BlurVignetteDirections { get; set; }
        /// <summary>
        /// Blur & Vignette quality
        /// </summary>
        public float BlurVignetteQuality { get; set; }
        /// <summary>
        /// Blur & Vignette size
        /// </summary>
        public float BlurVignetteSize { get; set; }
        /// <summary>
        /// Blur & Vignette outer
        /// </summary>
        public float BlurVignetteOuter { get; set; }
        /// <summary>
        /// Blur & Vignette inner
        /// </summary>
        public float BlurVignetteInner { get; set; }

        /// <summary>
        /// Bloom intensity
        /// </summary>
        public float BloomIntensity { get; set; }
        /// <summary>
        /// Bloom force
        /// </summary>
        public float BloomForce { get; set; }
        /// <summary>
        /// Bloom directions
        /// </summary>
        public float BloomDirections { get; set; }
        /// <summary>
        /// Bloom quality
        /// </summary>
        public float BloomQuality { get; set; }
        /// <summary>
        /// Bloom size
        /// </summary>
        public float BloomSize { get; set; }

        /// <summary>
        /// Tone mapping intensity
        /// </summary>
        public float ToneMappingIntensity { get; set; }
        /// <summary>
        /// Tone mapping tone
        /// </summary>
        public BuiltInToneMappingTones ToneMappingTone { get; set; }

        /// <summary>
        /// Color ramp intensity
        /// </summary>
        public float ColorRampIntensity { get; set; }
        /// <summary>
        /// Color ramp color mapped from black luminance
        /// </summary>
        public Color3 ColorRampShadows { get; set; }
        /// <summary>
        /// Color ramp color mapped from mid luminance
        /// </summary>
        public Color3 ColorRampMidtones { get; set; }
        /// <summary>
        /// Color ramp color mapped from white luminance
        /// </summary>
        public Color3 ColorRampHighlights { get; set; }

        /// <summary>
        /// Ambient occlusion intensity
        /// </summary>
        public float AmbientOcclusionIntensity { get; set; }
        /// <summary>
        /// Ambient occlusion radius (world units)
        /// </summary>
        public float AmbientOcclusionRadius { get; set; }
        /// <summary>
        /// Ambient occlusion depth bias
        /// </summary>
        public float AmbientOcclusionBias { get; set; }
        /// <summary>
        /// Ambient occlusion power
        /// </summary>
        public float AmbientOcclusionPower { get; set; }
        /// <summary>
        /// Ambient occlusion radius is measured and adapted at runtime to the scene scale
        /// </summary>
        public bool AmbientOcclusionAutoTune { get; set; }
        /// <summary>
        /// Gets whether the ambient occlusion effect is currently enabled
        /// </summary>
        public bool AmbientOcclusionEnabled { get; private set; }
        /// <summary>
        /// Gets whether the state has configured effects or not
        /// </summary>
        public bool Ready
        {
            get
            {
                return effects.Count > 0 || AmbientOcclusionEnabled;
            }
        }

        /// <summary>
        /// Constructor
        /// </summary>
        public BuiltInPostProcessState()
        {

        }

        /// <summary>
        /// Gets the effect list
        /// </summary>
        public IEnumerable<BuiltInPostProcessEffects> GetEffects()
        {
            List<BuiltInPostProcessEffects> list = new(effects.Count);

            for (int i = 0; i < effects.Count; i++)
            {
                BuiltInPostProcessEffects effect = effects[i];
                if (effect != BuiltInPostProcessEffects.None)
                {
                    list.Add(effect);
                }
            }

            return list;
        }

        /// <summary>
        /// Adds an effect to the effect collection
        /// </summary>
        /// <param name="effect">Effects</param>
        private bool AddEffect(BuiltInPostProcessEffects effect)
        {
            if (effects.Count >= MaxEffects)
            {
                return false;
            }

            if (effects.Contains(effect))
            {
                return true;
            }

            effects.Add(effect);

            return true;
        }

        /// <summary>
        /// Adds the gray scale effect
        /// </summary>
        /// <param name="intensity">Intensity</param>
        public void AddGrayScale(float intensity = 1f)
        {
            if (!AddEffect(BuiltInPostProcessEffects.Grayscale))
            {
                return;
            }

            GrayscaleIntensity = intensity;
        }
        /// <summary>
        /// Adds the sepia effect
        /// </summary>
        /// <param name="intensity">Intensity</param>
        public void AddSepia(float intensity = 1f)
        {
            if (!AddEffect(BuiltInPostProcessEffects.Sepia))
            {
                return;
            }

            SepiaIntensity = intensity;
        }
        /// <summary>
        /// Adds the grain effect
        /// </summary>
        /// <param name="intensity">Intensity</param>
        public void AddGrain(float intensity = 1f)
        {
            if (!AddEffect(BuiltInPostProcessEffects.Grain))
            {
                return;
            }

            GrainIntensity = intensity;
        }
        /// <summary>
        /// Adds the blur effect
        /// </summary>
        /// <param name="intensity">Intensity</param>
        public void AddBlur(float intensity = 1f)
        {
            if (!AddEffect(BuiltInPostProcessEffects.Blur))
            {
                return;
            }

            BlurIntensity = intensity;
            BlurDirections = 16;
            BlurQuality = 3;
            BlurSize = 4;
        }
        /// <summary>
        /// Adds the strong blur effect
        /// </summary>
        /// <param name="intensity">Intensity</param>
        public void AddBlurStrong(float intensity = 1f)
        {
            if (!AddEffect(BuiltInPostProcessEffects.Blur))
            {
                return;
            }

            BlurIntensity = intensity;
            BlurDirections = 16;
            BlurQuality = 3;
            BlurSize = 8;
        }
        /// <summary>
        /// Adds the vignette effect
        /// </summary>
        /// <param name="intensity">Intensity</param>
        public void AddVignette(float intensity = 1f)
        {
            if (!AddEffect(BuiltInPostProcessEffects.Vignette))
            {
                return;
            }

            VignetteIntensity = intensity;
            VignetteOuter = 1f;
            VignetteInner = 0.05f;
        }
        /// <summary>
        /// Adds the thin vignette effect
        /// </summary>
        /// <param name="intensity">Intensity</param>
        public void AddVignetteThin(float intensity = 1f)
        {
            if (!AddEffect(BuiltInPostProcessEffects.Vignette))
            {
                return;
            }

            VignetteIntensity = intensity;
            VignetteOuter = 1f;
            VignetteInner = 0.66f;
        }
        /// <summary>
        /// Adds the strong vignette effect
        /// </summary>
        /// <param name="intensity">Intensity</param>
        public void AddVignetteStrong(float intensity = 1f)
        {
            if (!AddEffect(BuiltInPostProcessEffects.Vignette))
            {
                return;
            }

            VignetteIntensity = intensity;
            VignetteOuter = 0.5f;
            VignetteInner = 0.1f;
        }
        /// <summary>
        /// Adds the blur & vignette effect
        /// </summary>
        /// <param name="intensity">Intensity</param>
        public void AddBlurVignette(float intensity = 1f)
        {
            if (!AddEffect(BuiltInPostProcessEffects.BlurVignette))
            {
                return;
            }

            BlurVignetteIntensity = intensity;
            BlurVignetteDirections = 16;
            BlurVignetteQuality = 3;
            BlurVignetteSize = 4;
            BlurVignetteOuter = 1f;
            BlurVignetteInner = 0.05f;
        }
        /// <summary>
        /// Adds the strong blur & vignette effect
        /// </summary>
        /// <param name="intensity">Intensity</param>
        public void AddBlurVignetteStrong(float intensity = 1f)
        {
            if (!AddEffect(BuiltInPostProcessEffects.BlurVignette))
            {
                return;
            }

            BlurVignetteIntensity = intensity;
            BlurVignetteDirections = 16;
            BlurVignetteQuality = 3;
            BlurVignetteSize = 8;
            BlurVignetteOuter = 1f;
            BlurVignetteInner = 0.05f;
        }
        /// <summary>
        /// Adds the bloom effect
        /// </summary>
        /// <param name="intensity">Intensity</param>
        public void AddBloom(float intensity = 1f)
        {
            if (!AddEffect(BuiltInPostProcessEffects.Bloom))
            {
                return;
            }

            BloomIntensity = intensity;
            BloomForce = 0.25f;
            BloomDirections = 16;
            BloomQuality = 3;
            BloomSize = 4;
        }
        /// <summary>
        /// Adds the low bloom effect
        /// </summary>
        /// <param name="intensity">Intensity</param>
        public void AddBloomLow(float intensity = 1f)
        {
            if (!AddEffect(BuiltInPostProcessEffects.Bloom))
            {
                return;
            }

            BloomIntensity = intensity;
            BloomForce = 0.15f;
            BloomDirections = 16;
            BloomQuality = 3;
            BloomSize = 4;
        }
        /// <summary>
        /// Adds the high bloom effect
        /// </summary>
        /// <param name="intensity">Intensity</param>
        public void AddBloomHigh(float intensity = 1f)
        {
            if (!AddEffect(BuiltInPostProcessEffects.Bloom))
            {
                return;
            }

            BloomIntensity = intensity;
            BloomForce = 0.35f;
            BloomDirections = 16;
            BloomQuality = 3;
            BloomSize = 4;
        }
        /// <summary>
        /// Adds the tone-mapping effect
        /// </summary>
        /// <param name="tone">Tone-mapping</param>
        /// <param name="intensity">Intensity</param>
        public void AddToneMapping(BuiltInToneMappingTones tone, float intensity = 1f)
        {
            if (!AddEffect(BuiltInPostProcessEffects.ToneMapping))
            {
                return;
            }

            ToneMappingIntensity = intensity;
            ToneMappingTone = tone;
        }
        /// <summary>
        /// Adds the color ramp effect.
        /// </summary>
        /// <remarks>
        /// The scene luminance is mapped through a shadows/midtones/highlights gradient. The applied colors are
        /// default presets: override them through the ColorRampShadows/ColorRampMidtones/ColorRampHighlights
        /// properties after the call to customize the gradient.
        /// </remarks>
        /// <param name="intensity">Intensity</param>
        public void AddColorRamp(float intensity = 1f)
        {
            if (!AddEffect(BuiltInPostProcessEffects.ColorRamp))
            {
                return;
            }

            ColorRampIntensity = intensity;
            ColorRampShadows = new Color3(0.05f, 0.05f, 0.2f);
            ColorRampMidtones = new Color3(0.5f, 0.5f, 0.5f);
            ColorRampHighlights = new Color3(1f, 0.85f, 0.55f);
        }
        /// <summary>
        /// Enables the ambient occlusion effect at runtime.
        /// </summary>
        /// <remarks>
        /// When enabling, default parameters are applied only if the effect is not already active, so existing tuning is preserved on re-enable.
        /// Requires deferred rendering (g-buffer).
        /// </remarks>
        /// <param name="autoTune">Auto tune AO parameters</param>
        /// <param name="intensity">Intensity</param>
        /// <param name="radius">Radius in world units</param>
        /// <param name="bias">Depth bias</param>
        /// <param name="power">AO curve power</param>
        public void AddAmbientOcclusion(bool autoTune = true, float intensity = 0.75f, float radius = 1.4f, float bias = 0.05f, float power = 1f)
        {
            if (AmbientOcclusionEnabled)
            {
                return;
            }

            AmbientOcclusionAutoTune = autoTune;
            AmbientOcclusionIntensity = intensity;
            AmbientOcclusionRadius = radius;
            AmbientOcclusionBias = bias;
            AmbientOcclusionPower = power;
            AmbientOcclusionEnabled = true;
        }

        /// <summary>
        /// Removes the specified effect type
        /// </summary>
        /// <param name="effect">Effect</param>
        public void RemoveEffect(BuiltInPostProcessEffects effect)
        {
            if (!effects.Contains(effect))
            {
                return;
            }

            effects.Remove(effect);
        }
        /// <summary>
        /// Removes the gray scale effect
        /// </summary>
        public void RemoveGrayscale()
        {
            RemoveEffect(BuiltInPostProcessEffects.Grayscale);
        }
        /// <summary>
        /// Removes the speia effect
        /// </summary>
        public void RemoveSepia()
        {
            RemoveEffect(BuiltInPostProcessEffects.Sepia);
        }
        /// <summary>
        /// Removes the grain effect
        /// </summary>
        public void RemoveGrain()
        {
            RemoveEffect(BuiltInPostProcessEffects.Grain);
        }
        /// <summary>
        /// Removes the blur effect
        /// </summary>
        public void RemoveBlur()
        {
            RemoveEffect(BuiltInPostProcessEffects.Blur);
        }
        /// <summary>
        /// Removes the vignette effect
        /// </summary>
        public void RemoveVignette()
        {
            RemoveEffect(BuiltInPostProcessEffects.Vignette);
        }
        /// <summary>
        /// Removes the blur & vignette effect
        /// </summary>
        public void RemoveBlurVignette()
        {
            RemoveEffect(BuiltInPostProcessEffects.BlurVignette);
        }
        /// <summary>
        /// Removes the bloom effect
        /// </summary>
        public void RemoveBloom()
        {
            RemoveEffect(BuiltInPostProcessEffects.Bloom);
        }
        /// <summary>
        /// Removes the tone-mapping effect
        /// </summary>
        public void RemoveToneMapping()
        {
            RemoveEffect(BuiltInPostProcessEffects.ToneMapping);
        }
        /// <summary>
        /// Removes the color ramp effect
        /// </summary>
        public void RemoveColorRamp()
        {
            RemoveEffect(BuiltInPostProcessEffects.ColorRamp);
        }
        /// <summary>
        /// Disables the ambient occlusion effect
        /// </summary>
        public void RemoveAmbientOcclusion()
        {
            AmbientOcclusionEnabled = false;
        }
    }
}
