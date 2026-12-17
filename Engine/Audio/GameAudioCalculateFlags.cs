using System;

namespace Engine.Audio
{
    /// <summary>
    /// Managed 3D audio calculate flags, so no native flag type is exposed on the public surface.
    /// </summary>
    [Flags]
    public enum GameAudioCalculateFlags : uint
    {
        /// <summary>
        /// No flags
        /// </summary>
        None = 0,
        /// <summary>
        /// Compute the output matrix
        /// </summary>
        Matrix = 1,
        /// <summary>
        /// Compute the Doppler factor
        /// </summary>
        Doppler = 2,
        /// <summary>
        /// Compute the direct path low pass filter
        /// </summary>
        LpfDirect = 4,
        /// <summary>
        /// Redirect mono source data to the LFE destination channel
        /// </summary>
        RedirectToLfe = 8,
        /// <summary>
        /// Compute the reverb output matrix
        /// </summary>
        Reverb = 16,
        /// <summary>
        /// Compute the reverb low pass filter
        /// </summary>
        LpfReverb = 32,
    }
}