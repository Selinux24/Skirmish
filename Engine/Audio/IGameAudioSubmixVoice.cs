using System;

namespace Engine.Audio
{
    /// <summary>
    /// Managed seam over the XAudio2 reverb submix voice.
    /// </summary>
    public interface IGameAudioSubmixVoice : IGameAudioDestinationVoice, IDisposable
    {
        /// <summary>
        /// Sets the submix effect chain
        /// </summary>
        /// <param name="descriptor">Effect descriptor</param>
        void SetEffectChain(GameAudioEffectDescriptor descriptor);
        /// <summary>
        /// Sets the reverb effect parameters
        /// </summary>
        /// <param name="index">Effect index</param>
        /// <param name="preset">Reverb preset</param>
        /// <param name="operationSet">Operation set</param>
        void SetEffectParameters(uint index, GameAudioReverbPresets preset, uint operationSet);
        /// <summary>
        /// Enables an effect
        /// </summary>
        /// <param name="index">Effect index</param>
        /// <param name="operationSet">Operation set</param>
        void EnableEffect(uint index, uint operationSet);
        /// <summary>
        /// Disables an effect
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