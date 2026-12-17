
namespace Engine.Audio
{
    /// <summary>
    /// Managed wave format description used across the audio seams, so no native format type is
    /// exposed on the public surface.
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    /// <param name="channels">Channel count</param>
    /// <param name="sampleRate">Sample rate in hertz</param>
    /// <param name="bitsPerSample">Bits per sample</param>
    /// <param name="blockAlign">Block align (bytes per sample frame)</param>
    /// <param name="averageBytesPerSecond">Average bytes per second</param>
    /// <param name="encoding">Wave format encoding identifier</param>
    public sealed class GameAudioWaveFormat(uint channels, uint sampleRate, ushort bitsPerSample, uint blockAlign, uint averageBytesPerSecond, int encoding)
    {
        /// <summary>
        /// Channel count
        /// </summary>
        public uint Channels { get; } = channels;
        /// <summary>
        /// Sample rate in hertz
        /// </summary>
        public uint SampleRate { get; } = sampleRate;
        /// <summary>
        /// Bits per sample
        /// </summary>
        public ushort BitsPerSample { get; } = bitsPerSample;
        /// <summary>
        /// Block align (bytes per sample frame)
        /// </summary>
        public uint BlockAlign { get; } = blockAlign;
        /// <summary>
        /// Average bytes per second
        /// </summary>
        public uint AverageBytesPerSecond { get; } = averageBytesPerSecond;
        /// <summary>
        /// Wave format encoding identifier
        /// </summary>
        public int Encoding { get; } = encoding;
    }
}