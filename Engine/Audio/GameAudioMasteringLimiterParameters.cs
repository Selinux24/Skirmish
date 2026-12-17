
namespace Engine.Audio
{
    /// <summary>
    /// Managed mastering limiter parameters, so no native limiter parameter type is exposed on the
    /// public surface.
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    /// <param name="release">Limiter release time</param>
    /// <param name="loudness">Limiter loudness threshold</param>
    public sealed class GameAudioMasteringLimiterParameters(uint release, uint loudness)
    {
        /// <summary>
        /// Limiter release time
        /// </summary>
        public uint Release { get; } = release;
        /// <summary>
        /// Limiter loudness threshold
        /// </summary>
        public uint Loudness { get; } = loudness;
    }
}