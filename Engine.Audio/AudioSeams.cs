using SharpGen.Runtime;
using System;
using System.Collections.Generic;
using Vortice.Multimedia;
using Vortice.XAPO;
using Vortice.XAudio2;
using Vortice.XAudio2.Fx;

namespace Engine.Audio
{
    /// <summary>
    /// Managed seam over the XAudio2 device. Production wraps the native device; tests can mock it
    /// without an audio endpoint.
    /// </summary>
    internal interface IAudioDevice : IDisposable
    {
        void StartEngine();
        void StopEngine();
        void CommitChanges(uint operationSet);
        IAudioSourceVoice CreateSourceVoice(WaveFormat waveFormat, bool useFilter);
        IAudioSubmixVoice CreateSubmixVoice(uint inputChannelCount, uint inputSampleRate);
    }

    /// <summary>
    /// Managed seam over the XAudio2 mastering voice.
    /// </summary>
    internal interface IAudioMasteringVoice : IAudioDestinationVoice
    {
        float Volume { get; set; }
        uint InputSampleRate { get; }
        int ChannelMask { get; }
        Result SetVolume(float volume);
        Result SetEffectParameters(uint index, Vortice.XAPO.MasteringLimiterParameters parameters, uint operationSet);
        Result SetEffectChain(EffectDescriptor descriptor);
        Result DisableEffect(uint index, uint operationSet);
        void DestroyVoice();
        void Dispose();
    }

    /// <summary>
    /// A voice that can receive output sends (mastering or reverb submix voice).
    /// </summary>
    internal interface IAudioDestinationVoice
    {
        uint InputChannels { get; }
        IXAudio2Voice NativeVoice { get; }
    }

    /// <summary>
    /// Managed seam over the XAudio2 source voice used to play a wave file.
    /// </summary>
    internal interface IAudioSourceVoice
    {
        float Volume { get; }
        uint InputChannels { get; }
        uint BuffersQueued { get; }
        IXAudio2SourceVoice NativeSourceVoice { get; }
        event Action BufferEnd;
        Result Start(uint flags);
        Result Start();
        Result Stop(uint flags);
        Result Stop();
        Result SetVolume(float volume, uint operationSet);
        Result SetFrequencyRatio(float frequencyRatio, uint operationSet);
        Result SubmitSourceBuffer(AudioBuffer audioBuffer, uint[] buffers);
        Result SetOutputVoices(IAudioDestinationVoice[] destinations);
        Result SetOutputMatrix(IAudioDestinationVoice destination, uint sourceChannels, uint destinationChannels, float[] matrix);
        Result SetOutputFilterParameters(IAudioDestinationVoice destination, FilterParameters parameters, uint operationSet);
        void DestroyVoice();
        void Dispose();
    }

    /// <summary>
    /// Managed seam over the XAudio2 reverb submix voice.
    /// </summary>
    internal interface IAudioSubmixVoice : IAudioDestinationVoice
    {
        IXAudio2SubmixVoice NativeSubmixVoice { get; }
        Result SetEffectChain(EffectDescriptor descriptor);
        Result SetEffectParameters(uint index, Vortice.XAudio2.Fx.ReverbParameters parameters, uint operationSet);
        Result EnableEffect(uint index, uint operationSet);
        Result DisableEffect(uint index, uint operationSet);
        void DestroyVoice();
        void Dispose();
    }

    /// <summary>
    /// Engine surface consumed by <see cref="GameAudioEffect" /> so playback logic can be exercised
    /// with mocks and no audio device.
    /// </summary>
    internal interface IAudioEngine
    {
        uint OperationSet { get; }
        uint InputChannelCount { get; }
        bool UseRedirectToLFE { get; }
        GameAudioSpeakers GetAudioSpeakers();
        void Calculate3D(Listener listener, Emitter emitter, CalculateFlags flags, DspSettings dspSettings);
        IAudioDestinationVoice MasteringDestination { get; }
        IAudioSourceVoice CreateEffectSourceVoice(WaveFormat waveFormat, bool useFilter);
        IAudioSubmixVoice CreateEffectReverbVoice();
    }

    /// <summary>
    /// Wraps the native XAudio2 device.
    /// </summary>
    internal sealed class AudioDeviceAdapter : IAudioDevice
    {
        private readonly IXAudio2 device;

        internal AudioDeviceAdapter(IXAudio2 device)
        {
            this.device = device;
        }

        public void StartEngine() => device.StartEngine();
        public void StopEngine() => device.StopEngine();
        public void CommitChanges(uint operationSet) => device.CommitChanges(operationSet);

        public IAudioSourceVoice CreateSourceVoice(WaveFormat waveFormat, bool useFilter)
        {
            var voice = useFilter
                ? device.CreateSourceVoice(waveFormat, VoiceFlags.UseFilter, XAudio2.MaximumFilterFrequency)
                : device.CreateSourceVoice(waveFormat);

            return new AudioSourceVoiceAdapter(voice);
        }

        public IAudioSubmixVoice CreateSubmixVoice(uint inputChannelCount, uint inputSampleRate)
            => new SubmixVoiceAdapter(device.CreateSubmixVoice(inputChannelCount, inputSampleRate));

        public void Dispose() => device.Dispose();
    }

    /// <summary>
    /// Wraps the native mastering voice.
    /// </summary>
    internal sealed class MasteringVoiceAdapter : IAudioMasteringVoice, IAudioDestinationVoice
    {
        private readonly IXAudio2MasteringVoice voice;

        internal MasteringVoiceAdapter(IXAudio2MasteringVoice voice)
        {
            this.voice = voice;
        }

        public float Volume { get => voice.Volume; set => voice.Volume = value; }
        public uint InputChannels => voice.VoiceDetails.InputChannels;
        public uint InputSampleRate => voice.VoiceDetails.InputSampleRate;
        public int ChannelMask => voice.ChannelMask;
        public IXAudio2Voice NativeVoice => voice;

        public Result SetVolume(float volume) => voice.SetVolume(volume);
        public Result SetEffectParameters(uint index, Vortice.XAPO.MasteringLimiterParameters parameters, uint operationSet)
            => voice.SetEffectParameters(index, parameters, operationSet);
        public Result SetEffectChain(EffectDescriptor descriptor) => voice.SetEffectChain(descriptor);
        public Result DisableEffect(uint index, uint operationSet) => voice.DisableEffect(index, operationSet);
        public void DestroyVoice() => voice.DestroyVoice();
        public void Dispose() => voice.Dispose();
    }

    /// <summary>
    /// Wraps the native source voice.
    /// </summary>
    internal sealed class AudioSourceVoiceAdapter : IAudioSourceVoice
    {
        private readonly IXAudio2SourceVoice voice;
        private readonly List<Action> bufferEndHandlers = new();
        private bool bufferEndAttached = false;

        internal AudioSourceVoiceAdapter(IXAudio2SourceVoice voice)
        {
            this.voice = voice;
        }

        public float Volume => voice.Volume;
        public uint InputChannels => voice.VoiceDetails.InputChannels;
        public uint BuffersQueued => voice.State.BuffersQueued;
        public IXAudio2SourceVoice NativeSourceVoice => voice;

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

        public Result Start(uint flags) => voice.Start(flags);
        public Result Start() => voice.Start();
        public Result Stop(uint flags) => voice.Stop(flags);
        public Result Stop() => voice.Stop();
        public Result SetVolume(float volume, uint operationSet) => voice.SetVolume(volume, operationSet);
        public Result SetFrequencyRatio(float frequencyRatio, uint operationSet) => voice.SetFrequencyRatio(frequencyRatio, operationSet);
        public Result SubmitSourceBuffer(AudioBuffer audioBuffer, uint[] buffers) => voice.SubmitSourceBuffer(audioBuffer, buffers);

        public Result SetOutputVoices(IAudioDestinationVoice[] destinations)
        {
            var descriptors = new VoiceSendDescriptor[destinations.Length];
            for (var i = 0; i < destinations.Length; i++)
            {
                descriptors[i] = new VoiceSendDescriptor { Flags = VoiceSendFlags.UseFilter, OutputVoice = destinations[i].NativeVoice };
            }

            return voice.SetOutputVoices(descriptors);
        }

        public Result SetOutputMatrix(IAudioDestinationVoice destination, uint sourceChannels, uint destinationChannels, float[] matrix)
            => voice.SetOutputMatrix(destination.NativeVoice, sourceChannels, destinationChannels, matrix);

        public Result SetOutputFilterParameters(IAudioDestinationVoice destination, FilterParameters parameters, uint operationSet)
            => voice.SetOutputFilterParameters(destination.NativeVoice, parameters, operationSet);

        public void DestroyVoice() => voice.DestroyVoice();
        public void Dispose() => voice.Dispose();

        private void OnBufferEnd(IntPtr obj)
        {
            foreach (var handler in bufferEndHandlers.ToArray())
            {
                handler?.Invoke();
            }
        }
    }

    /// <summary>
    /// Wraps the native reverb submix voice.
    /// </summary>
    internal sealed class SubmixVoiceAdapter : IAudioSubmixVoice
    {
        private readonly IXAudio2SubmixVoice voice;

        internal SubmixVoiceAdapter(IXAudio2SubmixVoice voice)
        {
            this.voice = voice;
        }

        public uint InputChannels => voice.VoiceDetails.InputChannels;
        public IXAudio2Voice NativeVoice => voice;
        public IXAudio2SubmixVoice NativeSubmixVoice => voice;

        public Result SetEffectChain(EffectDescriptor descriptor) => voice.SetEffectChain(descriptor);
        public Result SetEffectParameters(uint index, Vortice.XAudio2.Fx.ReverbParameters parameters, uint operationSet)
            => voice.SetEffectParameters(index, parameters, operationSet);
        public Result EnableEffect(uint index, uint operationSet) => voice.EnableEffect(index, operationSet);
        public Result DisableEffect(uint index, uint operationSet) => voice.DisableEffect(index, operationSet);
        public void DestroyVoice() => voice.DestroyVoice();
        public void Dispose() => voice.Dispose();
    }
}