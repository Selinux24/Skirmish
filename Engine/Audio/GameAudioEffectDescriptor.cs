
namespace Engine.Audio
{
    /// <summary>
    /// Managed effect chain descriptor, so no native effect descriptor type is exposed on the
    /// public surface.
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    /// <param name="kind">Effect kind</param>
    /// <param name="initialState">Initial state enabled flag</param>
    /// <param name="outputChannelCount">Output channel count</param>
    public sealed class GameAudioEffectDescriptor(GameAudioEffectKind kind, bool initialState, uint outputChannelCount)
    {
        /// <summary>
        /// Effect kind
        /// </summary>
        public GameAudioEffectKind Kind { get; } = kind;
        /// <summary>
        /// Initial state enabled flag
        /// </summary>
        public bool InitialState { get; } = initialState;
        /// <summary>
        /// Output channel count
        /// </summary>
        public uint OutputChannelCount { get; } = outputChannelCount;
    }
}