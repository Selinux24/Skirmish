
namespace Engine.Audio
{
    /// <summary>
    /// Managed output filter parameters, so no native filter parameter type is exposed on the
    /// public surface.
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    /// <param name="type">Filter type</param>
    /// <param name="frequency">Filter cutoff frequency in hertz</param>
    /// <param name="oneOverQ">One over Q resonance factor</param>
    public sealed class GameAudioFilterParameters(GameAudioFilterType type, float frequency, float oneOverQ)
    {
        /// <summary>
        /// Filter type
        /// </summary>
        public GameAudioFilterType Type { get; } = type;
        /// <summary>
        /// Filter cutoff frequency in hertz
        /// </summary>
        public float Frequency { get; } = frequency;
        /// <summary>
        /// One over Q resonance factor
        /// </summary>
        public float OneOverQ { get; } = oneOverQ;
    }
}