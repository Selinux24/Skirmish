using System;

namespace Engine.Audio
{
    /// <summary>
    /// Audio loader
    /// </summary>
    public class AudioLoader : IGameAudioLoader
    {
        /// <inheritdoc/>
        public Func<IGameAudio> GetDelegate(uint sampleRate) => () => new AudioEngine(sampleRate);
    }
}
