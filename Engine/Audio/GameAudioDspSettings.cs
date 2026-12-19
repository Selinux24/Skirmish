
namespace Engine.Audio
{
    /// <summary>
    /// Managed DSP settings produced by the 3D audio calculation, so no native DSP type is
    /// exposed on the public surface.
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    /// <param name="dopplerFactor">Doppler frequency ratio factor</param>
    /// <param name="lpfDirectCoefficient">Direct path low pass filter coefficient</param>
    /// <param name="matrixCoefficients">Output matrix coefficients</param>
    public sealed class GameAudioDspSettings(float dopplerFactor, float lpfDirectCoefficient, float[] matrixCoefficients)
    {
        /// <summary>
        /// Doppler frequency ratio factor
        /// </summary>
        public float DopplerFactor { get; } = dopplerFactor;
        /// <summary>
        /// Direct path low pass filter coefficient
        /// </summary>
        public float LpfDirectCoefficient { get; } = lpfDirectCoefficient;
        /// <summary>
        /// Output matrix coefficients
        /// </summary>
        public float[] MatrixCoefficients { get; } = matrixCoefficients;
    }
}