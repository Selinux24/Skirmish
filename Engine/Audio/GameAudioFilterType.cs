
namespace Engine.Audio
{
    /// <summary>
    /// Managed filter type for output filter parameters, so no native filter type is exposed on
    /// the public surface.
    /// </summary>
    public enum GameAudioFilterType
    {
        /// <summary>
        /// Low pass filter
        /// </summary>
        LowPassFilter = 0,
        /// <summary>
        /// High pass filter
        /// </summary>
        HighPassFilter = 1,
        /// <summary>
        /// Band pass filter
        /// </summary>
        BandPassFilter = 2,
        /// <summary>
        /// Notch filter
        /// </summary>
        NotchFilter = 3,
    }
}