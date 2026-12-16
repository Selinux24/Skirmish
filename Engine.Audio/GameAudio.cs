using System;
using Vortice.Multimedia;
using Vortice.XAPO;
using Vortice.XAudio2;
using Vortice.XAudio2.Fx;

namespace Engine.Audio
{
    /// <summary>
    /// Game audio
    /// </summary>
    class GameAudio : IGameAudio, IAudioEngine
    {
        /// <summary>
        /// Gets or sets the distance scaling ratio. Default is 1f.
        /// </summary>
        public static float DistanceScale { get; set; } = 1f;
        /// <summary>
        /// Gets or sets the Doppler effect scale ratio. Default is 1f.
        /// </summary>
        public static float DopplerScale { get; set; } = 1f;

        /// <summary>
        /// Device
        /// </summary>
        private readonly IAudioDevice device;
        /// <summary>
        /// 3D audio instance
        /// </summary>
        private X3DAudio x3DInstance = null;
        /// <summary>
        /// Mastering limiter flag
        /// </summary>
        private bool useMasteringLimiter = false;
        /// <summary>
        /// Audio speakers
        /// </summary>
        private readonly GameAudioSpeakers speakers;
        /// <summary>
        /// Current operation set id
        /// </summary>
        private uint operationSet = 0;
        /// <summary>
        /// Operation set active flag
        /// </summary>
        private bool operationSetActive = false;

        /// <summary>
        /// Mastering voice
        /// </summary>
        private IAudioMasteringVoice masteringVoice;
        /// <inheritdoc/>
        public IAudioDestinationVoice MasteringDestination => masteringVoice;

        /// <inheritdoc/>
        public bool Running { get; private set; } = false;
        /// <inheritdoc/>
        public uint InputSampleRate { get; private set; }
        /// <inheritdoc/>
        public uint InputChannelCount { get; private set; }
        /// <inheritdoc/>
        public bool UseRedirectToLFE => speakers.HasFlag(GameAudioSpeakers.LowFrequency);

        /// <inheritdoc/>
        public float MasterVolume
        {
            get => masteringVoice.Volume; set => masteringVoice.Volume = Math.Clamp(value, 0.0f, 1.0f);
        }
        /// <inheritdoc/>
        public bool UseMasteringLimiter => useMasteringLimiter;
        /// <inheritdoc/>
        public uint ReleaseLimit { get; private set; }
        /// <inheritdoc/>
        public uint LoudnessLimit { get; private set; }

        /// <inheritdoc/>
        public uint OperationSet => operationSetActive ? operationSet : XAudio2.CommitNow;

        /// <summary>
        /// Constructor
        /// </summary>
        public GameAudio() : this(48000)
        {

        }
        /// <summary>
        /// Constructor
        /// </summary>
        public GameAudio(uint sampleRate)
        {
            XAudio2.XAudio2Create(ProcessorSpecifier.DefaultProcessor, out var audioDevice).CheckError();
            audioDevice.StopEngine();
#if DEBUG
            DebugConfiguration debugConfiguration = new()
            {
                TraceMask = LogType.Errors | LogType.Warnings,
                BreakMask = LogType.Errors,
            };
            audioDevice.SetDebugConfiguration(debugConfiguration);
#endif

            device = new AudioDeviceAdapter(audioDevice);

            var mastering = new MasteringVoiceAdapter(audioDevice.CreateMasteringVoice(2, sampleRate));
            masteringVoice = mastering;
            speakers = Initialize(mastering);
        }
        /// <summary>
        /// Constructor used by tests. It uses injected audio device and mastering voice seams instead
        /// of creating native ones, so no audio endpoint is required.
        /// </summary>
        /// <param name="device">Audio device seam</param>
        /// <param name="masteringVoice">Mastering voice seam</param>
        internal GameAudio(IAudioDevice device, IAudioMasteringVoice masteringVoice)
        {
            this.device = device;
            this.masteringVoice = masteringVoice;

            speakers = Initialize(masteringVoice);
        }
        /// <summary>
        /// Applies the mastering voice configuration
        /// </summary>
        /// <param name="mastering">Mastering voice</param>
        /// <returns>Returns the configured speakers layout</returns>
        private GameAudioSpeakers Initialize(IAudioMasteringVoice mastering)
        {
            InputSampleRate = mastering.InputSampleRate;
            InputChannelCount = mastering.InputChannels;

            var configured = (GameAudioSpeakers)mastering.ChannelMask;
            if (configured == GameAudioSpeakers.None)
            {
                configured = GameAudioSpeakers.Stereo;
            }

            mastering.SetVolume(1f).CheckError();

            return configured;
        }
        /// <summary>
        /// Destructor
        /// </summary>
        ~GameAudio()
        {
            // Finalizer calls Dispose(false)  
            Dispose(false);
        }
        /// <summary>
        /// Dispose resources
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }
        /// <summary>
        /// Dispose resources
        /// </summary>
        /// <param name="disposing">Free managed resources</param>
        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                x3DInstance = null;

                masteringVoice?.DestroyVoice();
                masteringVoice?.Dispose();
                masteringVoice = null;

                device?.StopEngine();
                device?.Dispose();
            }
        }

        /// <inheritdoc/>
        public void Start()
        {
            if (Running) return;
            device.StartEngine();
            Running = true;
        }
        /// <inheritdoc/>
        public void Stop()
        {
            if (!Running) return;
            device.StopEngine();
            Running = false;
        }

        /// <inheritdoc/>
        public IGameAudioEffect CreateEffect(string fileName, GameAudioEffectParameters effectParameters)
        {
            return new GameAudioEffect(this, fileName, effectParameters);
        }

        /// <inheritdoc/>
        public void EnableMasteringLimiter(uint release, uint loudness)
        {
            if (release < XAPO.MinRelease || release > XAPO.MaxRelease)
            {
                throw new ArgumentOutOfRangeException(nameof(release), $"Must be a value between {XAPO.MinRelease} and {XAPO.MaxRelease}");
            }

            if (loudness < XAPO.MinLoudness || loudness > XAPO.MaxLoudness)
            {
                throw new ArgumentOutOfRangeException(nameof(loudness), $"Must be a value between {XAPO.MinLoudness} and {XAPO.MaxLoudness}");
            }

            EnableMasteringLimiter();

            MasteringLimiterParameters parameters = new()
            {
                Release = release,
                Loudness = loudness,
            };

            masteringVoice?.SetEffectParameters(0, parameters, operationSet).CheckError();

            ReleaseLimit = release;
            LoudnessLimit = loudness;
        }
        /// <summary>
        /// Enables the mastering limiter
        /// </summary>
        private void EnableMasteringLimiter()
        {
            if (useMasteringLimiter) return;

            var limiterEffect = XAPO.CreateFX(XAPO.CLSID_FXMasteringLimiter);

            EffectDescriptor descriptor = new(limiterEffect)
            {
                InitialState = true,
                OutputChannelCount = InputChannelCount,
            };

            masteringVoice?.SetEffectChain(descriptor).CheckError();

            ReleaseLimit = 0;
            LoudnessLimit = 0;

            useMasteringLimiter = true;
        }
        /// <inheritdoc/>
        public void DisableMasteringLimiter()
        {
            if (!useMasteringLimiter) return;

            masteringVoice?.DisableEffect(0, operationSet).CheckError();

            ReleaseLimit = 0;
            LoudnessLimit = 0;

            useMasteringLimiter = false;
        }

        /// <summary>
        /// Creates a source voice
        /// </summary>
        /// <param name="waveFormat">Wave format</param>
        /// <param name="useFilter">Use filters</param>
        /// <returns>Returns the souce voice</returns>
        public IXAudio2SourceVoice CreateSourceVoice(WaveFormat waveFormat, bool useFilter = false)
        {
            return device.CreateSourceVoice(waveFormat, useFilter).NativeSourceVoice;
        }
        /// <summary>
        /// Creates the source voice used by an effect (managed seam)
        /// </summary>
        /// <param name="waveFormat">Wave format</param>
        /// <param name="useFilter">Use filters</param>
        /// <returns>Returns the source voice seam</returns>
        public IAudioSourceVoice CreateEffectSourceVoice(WaveFormat waveFormat, bool useFilter = false)
        {
            return device.CreateSourceVoice(waveFormat, useFilter);
        }
        /// <summary>
        /// Creates a submix voice
        /// </summary>
        /// <param name="inputChannelCount">Input channels</param>
        /// <param name="inputSampleRate">Input sample rate</param>
        /// <returns>Returns the submix voice</returns>
        /// <summary>
        /// Creates a new reverb voice
        /// </summary>
        public IXAudio2SubmixVoice CreateReverbVoice()
        {
            return CreateReverbVoiceCore().NativeSubmixVoice;
        }
        /// <summary>
        /// Creates the reverb voice used by an effect (managed seam)
        /// </summary>
        /// <returns>Returns the reverb voice seam</returns>
        public IAudioSubmixVoice CreateEffectReverbVoice()
        {
            return CreateReverbVoiceCore();
        }
        /// <summary>
        /// Creates the reverb voice
        /// </summary>
        /// <returns>Returns the reverb voice seam</returns>
        private IAudioSubmixVoice CreateReverbVoiceCore()
        {
            // Create reverb effect
            using var reverbEffect = Fx.XAudio2CreateReverb();

            // Performance tip: you need not run global FX with the sample number
            // of channels as the final mix.  For example, this sample runs
            // the reverb in mono mode, thus reducing CPU overhead.
            var desc = new EffectDescriptor(reverbEffect)
            {
                InitialState = true,
                OutputChannelCount = InputChannelCount,
            };

            // Create a submix voice
            var submixVoice = device.CreateSubmixVoice(InputChannelCount, InputSampleRate);
            submixVoice.SetEffectChain(desc).CheckError();

            return submixVoice;
        }

        /// <summary>
        /// Gets the speakers configuration
        /// </summary>
        public GameAudioSpeakers GetAudioSpeakers()
        {
            return speakers;
        }
        /// <summary>
        /// Calculates the 3D audio effect
        /// </summary>
        /// <param name="listener">Listener</param>
        /// <param name="emitter">Emitter</param>
        /// <param name="flags">Calculate flags</param>
        /// <param name="dspSettings">DSP settings</param>
        public void Calculate3D(Listener listener, Emitter emitter, CalculateFlags flags, DspSettings dspSettings)
        {
            x3DInstance ??= new X3DAudio((Speakers)speakers, X3DAudio.SpeedOfSound);

            x3DInstance.Calculate(listener, emitter, flags, dspSettings);
        }

        /// <inheritdoc/>
        public uint StartOperationSet()
        {
            if (operationSetActive) return operationSet;

            operationSet++;
            operationSetActive = true;

            return operationSet;
        }
        /// <inheritdoc/>
        public void CommitOperation(uint operationSet)
        {
            if (!operationSetActive) return;

            device.CommitChanges(operationSet);

            operationSetActive = false;
        }
    }
}
