using System;
using System.Diagnostics.CodeAnalysis;
using Vortice.XAudio2;

namespace Engine.Audio
{
    /// <summary>
    /// Wraps the native reverb submix voice.
    /// </summary>
    [ExcludeFromCodeCoverage]
    class AudioSubmixVoiceAdapter(IXAudio2SubmixVoice voice) : IGameAudioSubmixVoice, INativeAudioVoice
    {
        private readonly IXAudio2SubmixVoice voice = voice;

        /// <inheritdoc/>
        public uint InputChannels => voice.VoiceDetails.InputChannels;
        /// <inheritdoc/>
        public IXAudio2Voice NativeVoice => voice;

        /// <inheritdoc/>
        public void SetEffectChain(GameAudioEffectDescriptor descriptor)
            => XAudio2Conversions.SetEffectChain(voice, descriptor);
        /// <inheritdoc/>
        public void SetEffectParameters(uint index, GameAudioReverbPresets preset, uint operationSet)
            => voice.SetEffectParameters(index, AudioPresets.Convert(preset), operationSet).CheckError();
        /// <inheritdoc/>
        public void EnableEffect(uint index, uint operationSet) => voice.EnableEffect(index, operationSet).CheckError();
        /// <inheritdoc/>
        public void DisableEffect(uint index, uint operationSet) => voice.DisableEffect(index, operationSet).CheckError();
        /// <inheritdoc/>
        public void DestroyVoice() => voice.DestroyVoice();

        /// <summary>
        /// Destructor
        /// </summary>
        ~AudioSubmixVoiceAdapter() => Dispose(false);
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