using System;
using System.Diagnostics.CodeAnalysis;
using Vortice.XAudio2;

namespace Engine.Audio
{
    /// <summary>
    /// Wraps the native XAudio2 device.
    /// </summary>
    [ExcludeFromCodeCoverage]
    class AudioDeviceAdapter(IXAudio2 device) : IGameAudioDevice
    {
        private readonly IXAudio2 device = device;

        /// <inheritdoc/>
        public void StartEngine() => device.StartEngine();
        /// <inheritdoc/>
        public void StopEngine() => device.StopEngine();
        /// <inheritdoc/>
        public void CommitChanges(uint operationSet) => device.CommitChanges(operationSet);

        /// <inheritdoc/>
        public IGameAudioSourceVoice CreateSourceVoice(GameAudioWaveFormat waveFormat, bool useFilter)
        {
            var format = XAudio2Conversions.ToWaveFormat(waveFormat);
            var voice = useFilter
                ? device.CreateSourceVoice(format, VoiceFlags.UseFilter, XAudio2.MaximumFilterFrequency)
                : device.CreateSourceVoice(format);

            return new AudioSourceVoiceAdapter(voice);
        }

        /// <inheritdoc/>
        public IGameAudioSubmixVoice CreateSubmixVoice(uint inputChannelCount, uint inputSampleRate)
            => new AudioSubmixVoiceAdapter(device.CreateSubmixVoice(inputChannelCount, inputSampleRate));

        /// <summary>
        /// Destuctor
        /// </summary>
        ~AudioDeviceAdapter() => Dispose(false);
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
                device.Dispose();
            }
        }
    }
}