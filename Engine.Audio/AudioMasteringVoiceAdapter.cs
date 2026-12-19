using System;
using System.Diagnostics.CodeAnalysis;
using Vortice.XAudio2;

namespace Engine.Audio
{
    /// <summary>
    /// Wraps the native mastering voice.
    /// </summary>
    [ExcludeFromCodeCoverage]
    class AudioMasteringVoiceAdapter(IXAudio2MasteringVoice voice) : IGameAudioMasteringVoice, INativeAudioVoice
    {
        /// <inheritdoc/>
        public float Volume { get => voice.Volume; set => voice.Volume = value; }
        /// <inheritdoc/>
        public uint InputChannels => voice.VoiceDetails.InputChannels;
        /// <inheritdoc/>
        public uint InputSampleRate => voice.VoiceDetails.InputSampleRate;
        /// <inheritdoc/>
        public int ChannelMask => voice.ChannelMask;
        /// <inheritdoc/>
        public IXAudio2Voice NativeVoice => voice;

        /// <inheritdoc/>
        public void SetVolume(float volume) => voice.SetVolume(volume).CheckError();
        /// <inheritdoc/>
        public void SetEffectParameters(uint index, GameAudioMasteringLimiterParameters parameters, uint operationSet)
            => voice.SetEffectParameters(index, XAudio2Conversions.ToMasteringLimiterParameters(parameters), operationSet).CheckError();
        /// <inheritdoc/>
        public void SetEffectChain(GameAudioEffectDescriptor descriptor)
            => XAudio2Conversions.SetEffectChain(voice, descriptor);
        /// <inheritdoc/>
        public void DisableEffect(uint index, uint operationSet) => voice.DisableEffect(index, operationSet).CheckError();
        /// <inheritdoc/>
        public void DestroyVoice() => voice.DestroyVoice();

        /// <summary>
        /// Destructor
        /// </summary>
        ~AudioMasteringVoiceAdapter() => Dispose(false);
        /// <inheritdoc/>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }
        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                voice?.Dispose();
            }
        }
    }
}