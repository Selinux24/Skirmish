using System;

namespace Engine.Audio
{
    /// <summary>
    /// Managed seam over the XAudio2 mastering voice.
    /// </summary>
    public interface IGameAudioMasteringVoice : IGameAudioDestinationVoice, IDisposable
    {
        /// <summary>
        /// Master volume
        /// </summary>
        float Volume { get; set; }
        /// <summary>
        /// Input sample rate
        /// </summary>
        uint InputSampleRate { get; }
        /// <summary>
        /// Channel mask
        /// </summary>
        int ChannelMask { get; }
        /// <summary>
        /// Sets the master volume
        /// </summary>
        /// <param name="volume">Volume value</param>
        void SetVolume(float volume);
        /// <summary>
        /// Sets the mastering limiter effect parameters
        /// </summary>
        /// <param name="index">Effect index</param>
        /// <param name="parameters">Limiter parameters</param>
        /// <param name="operationSet">Operation set</param>
        void SetEffectParameters(uint index, GameAudioMasteringLimiterParameters parameters, uint operationSet);
        /// <summary>
        /// Sets the mastering effect chain
        /// </summary>
        /// <param name="descriptor">Effect descriptor</param>
        void SetEffectChain(GameAudioEffectDescriptor descriptor);
        /// <summary>
        /// Disables a mastering effect
        /// </summary>
        /// <param name="index">Effect index</param>
        /// <param name="operationSet">Operation set</param>
        void DisableEffect(uint index, uint operationSet);
        /// <summary>
        /// Destroys the voice
        /// </summary>
        void DestroyVoice();
    }
}