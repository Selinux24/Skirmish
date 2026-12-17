using Vortice.XAudio2;

namespace Engine.Audio
{
    /// <summary>
    /// Internal native seam that exposes the underlying XAudio2 voice so the source voice adapter
    /// can route output sends. It is not part of the public managed surface.
    /// </summary>
    interface INativeAudioVoice
    {
        /// <summary>
        /// Native XAudio2 voice
        /// </summary>
        IXAudio2Voice NativeVoice { get; }
    }
}
