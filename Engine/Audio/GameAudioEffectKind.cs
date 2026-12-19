
namespace Engine.Audio
{
    /// <summary>
    /// Identifies which native effect a managed effect descriptor wraps, so no native effect type
    /// is exposed on the public surface.
    /// </summary>
    public enum GameAudioEffectKind
    {
        /// <summary>
        /// Mastering limiter effect
        /// </summary>
        MasteringLimiter = 0,
        /// <summary>
        /// Reverb effect
        /// </summary>
        Reverb = 1,
    }
}