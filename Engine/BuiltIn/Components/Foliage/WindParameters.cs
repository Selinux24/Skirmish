
namespace Engine.BuiltIn.Components.Foliage
{
    /// <summary>
    /// Wind shape parameters used by the foliage sway shader
    /// </summary>
    /// <remarks>
    /// Defaults approximate the wind look hardcoded in IncHelpers.hlsl before these parameters were exposed.
    /// It is a class so the instance can be shared and mutated in place: the wind editor mutates it directly
    /// and the scene reads it every frame. A struct would leave the editor working on a copy
    /// </remarks>
    public class WindParameters
    {
        /// <summary>
        /// Gust envelope sweep speed over time
        /// </summary>
        public float GustSpeed { get; set; } = 0.35f;
        /// <summary>
        /// Gust envelope depth: 0 is a constant wind, 1 leaves the grass perfectly still outside the gust bands and at full sway inside them
        /// </summary>
        public float GustDepth { get; set; } = 0.45f;
        /// <summary>
        /// Gust envelope spatial wave length: distance along the wind between gust bands
        /// </summary>
        public float GustWaveLength { get; set; } = 0.06f;
        /// <summary>
        /// Main sway frequency over time
        /// </summary>
        public float SwaySpeed { get; set; } = 2.1f;
        /// <summary>
        /// Main sway spatial wave length: distance along the wind between sway crests
        /// </summary>
        public float SwayWaveLength { get; set; } = 0.85f;
        /// <summary>
        /// Global sway amplitude multiplier
        /// </summary>
        public float SwayAmplitude { get; set; } = 1f;
        /// <summary>
        /// Second sway octave frequency over time
        /// </summary>
        public float Octave2Speed { get; set; } = 3.8f;
        /// <summary>
        /// Second sway octave amplitude relative to the main octave
        /// </summary>
        public float Octave2Amplitude { get; set; } = 0.45f;
    }
}