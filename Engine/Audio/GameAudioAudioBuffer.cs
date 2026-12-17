
namespace Engine.Audio
{
    /// <summary>
    /// Managed audio buffer payload submitted to a source voice, so no native buffer type is
    /// exposed on the public surface.
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    /// <param name="data">Raw sample data</param>
    /// <param name="audioBytes">Number of valid bytes in the data</param>
    /// <param name="endOfStream">End of stream flag</param>
    /// <param name="loopCount">Loop count</param>
    public sealed class GameAudioAudioBuffer(byte[] data, uint audioBytes, bool endOfStream = false, uint loopCount = 0)
    {
        /// <summary>
        /// Raw sample data
        /// </summary>
        public byte[] Data { get; } = data;
        /// <summary>
        /// Number of valid bytes in the data
        /// </summary>
        public uint AudioBytes { get; } = audioBytes;
        /// <summary>
        /// End of stream flag
        /// </summary>
        public bool EndOfStream { get; } = endOfStream;
        /// <summary>
        /// Loop count
        /// </summary>
        public uint LoopCount { get; } = loopCount;
    }
}