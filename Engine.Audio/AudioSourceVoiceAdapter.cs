using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Vortice.XAudio2;

namespace Engine.Audio
{
    /// <summary>
    /// Wraps the native source voice.
    /// </summary>
    [ExcludeFromCodeCoverage]
    class AudioSourceVoiceAdapter(IXAudio2SourceVoice voice) : IGameAudioSourceVoice
    {
        private readonly IXAudio2SourceVoice voice = voice;
        private readonly List<Action> bufferEndHandlers = [];
        private bool bufferEndAttached = false;

        /// <inheritdoc/>
        public float Volume => voice.Volume;
        /// <inheritdoc/>
        public uint InputChannels => voice.VoiceDetails.InputChannels;
        /// <inheritdoc/>
        public uint BuffersQueued => voice.State.BuffersQueued;

        /// <inheritdoc/>
        public event Action BufferEnd
        {
            add
            {
                bufferEndHandlers.Add(value);
                if (!bufferEndAttached)
                {
                    voice.BufferEnd += OnBufferEnd;
                    bufferEndAttached = true;
                }
            }
            remove => bufferEndHandlers.Remove(value);
        }

        /// <inheritdoc/>
        public void Start(uint flags) => voice.Start(flags).CheckError();
        /// <inheritdoc/>
        public void Start() => voice.Start().CheckError();
        /// <inheritdoc/>
        public void Stop(uint flags) => voice.Stop(flags).CheckError();
        /// <inheritdoc/>
        public void Stop() => voice.Stop().CheckError();
        /// <inheritdoc/>
        public void SetVolume(float volume, uint operationSet) => voice.SetVolume(volume, operationSet).CheckError();
        /// <inheritdoc/>
        public void SetFrequencyRatio(float frequencyRatio, uint operationSet) => voice.SetFrequencyRatio(frequencyRatio, operationSet).CheckError();
        /// <inheritdoc/>
        public void SubmitSourceBuffer(GameAudioAudioBuffer audioBuffer, uint[] buffers)
            => voice.SubmitSourceBuffer(XAudio2Conversions.ToAudioBuffer(audioBuffer), buffers).CheckError();

        /// <inheritdoc/>
        public void SetOutputVoices(IGameAudioDestinationVoice[] destinations)
        {
            var descriptors = new VoiceSendDescriptor[destinations.Length];
            for (var i = 0; i < destinations.Length; i++)
            {
                descriptors[i] = new VoiceSendDescriptor
                {
                    Flags = VoiceSendFlags.UseFilter,
                    OutputVoice = NativeVoiceOf(destinations[i]),
                };
            }

            voice.SetOutputVoices(descriptors).CheckError();
        }

        /// <inheritdoc/>
        public void SetOutputMatrix(IGameAudioDestinationVoice destination, uint sourceChannels, uint destinationChannels, float[] matrix)
            => voice.SetOutputMatrix(NativeVoiceOf(destination), sourceChannels, destinationChannels, matrix).CheckError();

        /// <inheritdoc/>
        public void SetOutputFilterParameters(IGameAudioDestinationVoice destination, GameAudioFilterParameters parameters, uint operationSet)
            => voice.SetOutputFilterParameters(NativeVoiceOf(destination), XAudio2Conversions.ToFilterParameters(parameters), operationSet).CheckError();

        /// <inheritdoc/>
        public void DestroyVoice() => voice.DestroyVoice();

        /// <summary>
        /// Destructor
        /// </summary>
        ~AudioSourceVoiceAdapter() => Dispose(false);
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

        private void OnBufferEnd(IntPtr obj)
        {
            foreach (var handler in bufferEndHandlers.ToArray())
            {
                handler?.Invoke();
            }
        }

        /// <summary>
        /// Native voice of a destination created by the audio device.
        /// </summary>
        /// <exception cref="ArgumentException">The destination was not created by the audio device.</exception>
        private static IXAudio2Voice NativeVoiceOf(IGameAudioDestinationVoice destination)
        {
            return destination is INativeAudioVoice native
                ? native.NativeVoice
                : throw new ArgumentException(
                    $"Destination '{destination.GetType().Name}' must be a voice created by the audio device.",
                    nameof(destination));
        }
    }
}