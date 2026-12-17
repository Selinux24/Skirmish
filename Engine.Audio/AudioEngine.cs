using Engine.Mathematics;
using System;
using System.Collections.Generic;
using Vortice.Multimedia;
using Vortice.XAPO;
using Vortice.XAudio2;

namespace Engine.Audio
{
    /// <summary>
    /// Audio engine
    /// </summary>
    class AudioEngine : IGameAudio, IGameAudioEngine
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
        private readonly IGameAudioDevice device;
        /// <summary>
        /// 3D audio instance
        /// </summary>
        private X3DAudio x3DInstance = null;
        /// <summary>
        /// Tracks the previous position of each agent so the velocity can be derived per call
        /// </summary>
        private readonly Dictionary<IGameAudioAgent, Vector3> previousPositions = [];
        /// <summary>
        /// Mastering limiter flag
        /// </summary>
        private bool useMasteringLimiter = false;
        /// <summary>
        /// Audio speakers
        /// </summary>
        private readonly AudioSpeakers speakers;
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
        private IGameAudioMasteringVoice masteringVoice;
        /// <inheritdoc/>
        public IGameAudioDestinationVoice MasteringDestination => masteringVoice;

        /// <inheritdoc/>
        public bool Running { get; private set; } = false;
        /// <inheritdoc/>
        public uint InputSampleRate { get; private set; }
        /// <inheritdoc/>
        public uint InputChannelCount { get; private set; }
        /// <inheritdoc/>
        public bool UseRedirectToLFE => speakers.HasFlag(AudioSpeakers.LowFrequency);
        /// <inheritdoc/>
        public uint SpeakerMask => (uint)speakers;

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
        public AudioEngine() : this(48000)
        {

        }
        /// <summary>
        /// Constructor
        /// </summary>
        public AudioEngine(uint sampleRate)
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

            masteringVoice = new AudioMasteringVoiceAdapter(audioDevice.CreateMasteringVoice(2, sampleRate));
            speakers = Initialize(masteringVoice);
        }
        /// <summary>
        /// Constructor used by tests. It uses injected audio device and mastering voice seams instead
        /// of creating native ones, so no audio endpoint is required.
        /// </summary>
        /// <param name="device">Audio device seam</param>
        /// <param name="masteringVoice">Mastering voice seam</param>
        public AudioEngine(IGameAudioDevice device, IGameAudioMasteringVoice masteringVoice)
        {
            this.device = device;
            this.masteringVoice = masteringVoice;

            speakers = Initialize(masteringVoice);
        }
        /// <summary>
        /// Applies the mastering voice configuration
        /// </summary>
        /// <param name="masteringVoice">Mastering voice</param>
        /// <returns>Returns the configured speakers layout</returns>
        private AudioSpeakers Initialize(IGameAudioMasteringVoice masteringVoice)
        {
            InputSampleRate = masteringVoice.InputSampleRate;
            InputChannelCount = masteringVoice.InputChannels;

            var configured = (AudioSpeakers)masteringVoice.ChannelMask;
            if (configured == AudioSpeakers.None)
            {
                configured = AudioSpeakers.Stereo;
            }

            masteringVoice.SetVolume(1f);

            return configured;
        }
        /// <summary>
        /// Destructor
        /// </summary>
        ~AudioEngine()
        {
            // Finalizer calls Dispose(false)  
            Dispose(false);
        }
        /// <inheritdoc/>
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
            return new AudioEffect(this, fileName, effectParameters);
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

            var parameters = new GameAudioMasteringLimiterParameters(release, loudness);
            masteringVoice?.SetEffectParameters(0, parameters, operationSet);

            ReleaseLimit = release;
            LoudnessLimit = loudness;
        }
        /// <summary>
        /// Enables the mastering limiter
        /// </summary>
        private void EnableMasteringLimiter()
        {
            if (useMasteringLimiter) return;

            var descriptor = new GameAudioEffectDescriptor(GameAudioEffectKind.MasteringLimiter, true, InputChannelCount);
            masteringVoice?.SetEffectChain(descriptor);

            ReleaseLimit = 0;
            LoudnessLimit = 0;

            useMasteringLimiter = true;
        }
        /// <inheritdoc/>
        public void DisableMasteringLimiter()
        {
            if (!useMasteringLimiter) return;

            masteringVoice?.DisableEffect(0, operationSet);

            ReleaseLimit = 0;
            LoudnessLimit = 0;

            useMasteringLimiter = false;
        }

        /// <inheritdoc/>
        public IGameAudioSourceVoice CreateEffectSourceVoice(GameAudioWaveFormat waveFormat, bool useFilter = false)
            => device.CreateSourceVoice(waveFormat, useFilter);

        /// <inheritdoc/>
        public IGameAudioSubmixVoice CreateEffectReverbVoice()
        {
            // Performance tip: you need not run global FX with the sample number
            // of channels as the final mix.  For example, this sample runs
            // the reverb in mono mode, thus reducing CPU overhead.
            var descriptor = new GameAudioEffectDescriptor(GameAudioEffectKind.Reverb, true, InputChannelCount);

            // Create a submix voice
            var submixVoice = device.CreateSubmixVoice(InputChannelCount, InputSampleRate);
            submixVoice.SetEffectChain(descriptor);

            return submixVoice;
        }

        /// <summary>
        /// Gets the speakers configuration
        /// </summary>
        public AudioSpeakers GetAudioSpeakers()
        {
            return speakers;
        }
        /// <inheritdoc/>
        public GameAudioDspSettings Calculate3D(IGameAudioListener listener, IGameAudioEmitter emitter, GameAudioCalculateFlags flags, float elapsedSeconds, uint sourceChannels)
        {
            x3DInstance ??= new X3DAudio((Speakers)speakers, X3DAudio.SpeedOfSound);

            var nativeListener = BuildListener(listener, elapsedSeconds);
            var nativeEmitter = BuildEmitter(emitter, elapsedSeconds, sourceChannels);

            var dspSettings = new DspSettings(sourceChannels, InputChannelCount);
            x3DInstance.Calculate(nativeListener, nativeEmitter, XAudio2Conversions.ToCalculateFlags(flags), dspSettings);

            return new GameAudioDspSettings(dspSettings.DopplerFactor, dspSettings.LpfDirectCoefficient, dspSettings.MatrixCoefficients);
        }
        /// <summary>
        /// Builds the native listener from the managed listener, deriving the velocity
        /// </summary>
        private Listener BuildListener(IGameAudioListener listener, float elapsedSeconds)
        {
            var position = listener.Position;
            var velocity = GetVelocity(listener, position, elapsedSeconds);

            var native = new Listener
            {
                OrientFront = (System.Numerics.Vector3)listener.Forward,
                OrientTop = (System.Numerics.Vector3)listener.Up,
                Position = (System.Numerics.Vector3)position,
                Velocity = (System.Numerics.Vector3)velocity,
            };

            if (listener.Cone.HasValue)
            {
                native.Cone = ToCone(listener.Cone.Value);
            }

            return native;
        }
        /// <summary>
        /// Builds the native emitter from the managed emitter, deriving the velocity
        /// </summary>
        private Emitter BuildEmitter(IGameAudioEmitter emitter, float elapsedSeconds, uint sourceChannels)
        {
            var position = emitter.Position;
            var velocity = GetVelocity(emitter, position, elapsedSeconds);

            var native = new Emitter
            {
                OrientFront = (System.Numerics.Vector3)emitter.Forward,
                OrientTop = (System.Numerics.Vector3)emitter.Up,
                Position = (System.Numerics.Vector3)position,
                Velocity = (System.Numerics.Vector3)velocity,
                ChannelCount = sourceChannels,
                ChannelRadius = 1,
                InnerRadius = emitter.InnerRadius,
                InnerRadiusAngle = emitter.InnerRadiusAngle,
                VolumeCurve = XAudio2Extensions.ConvertCurve(emitter.VolumeCurve),
                LfeCurve = XAudio2Extensions.ConvertCurve(emitter.LfeCurve),
                ReverbCurve = XAudio2Extensions.ConvertCurve(emitter.ReverbCurve),
                CurveDistanceScaler = DistanceScale * emitter.Radius,
                DopplerScaler = DopplerScale,
            };

            if (sourceChannels > 1)
            {
                native.ChannelAzimuths = new float[(int)sourceChannels];
            }

            if (emitter.Cone.HasValue)
            {
                native.Cone = ToCone(emitter.Cone.Value);
            }

            return native;
        }
        /// <summary>
        /// Derives the agent velocity from its previous position
        /// </summary>
        private Vector3 GetVelocity(IGameAudioAgent agent, Vector3 position, float elapsedSeconds)
        {
            if (!previousPositions.TryGetValue(agent, out var previous))
            {
                previousPositions[agent] = position;
                return Vector3.Zero;
            }

            previousPositions[agent] = position;

            if (elapsedSeconds > 0)
            {
                return (position - previous) / elapsedSeconds;
            }

            return Vector3.Zero;
        }
        /// <summary>
        /// Converts a managed cone description to the native cone
        /// </summary>
        private static Cone ToCone(GameAudioConeDescription cone)
            => new()
            {
                InnerAngle = cone.InnerAngle,
                InnerVolume = cone.InnerVolume,
                InnerLpf = cone.InnerLpf,
                InnerReverb = cone.InnerReverb,
                OuterAngle = cone.OuterAngle,
                OuterVolume = cone.OuterVolume,
                OuterLpf = cone.OuterLpf,
                OuterReverb = cone.OuterReverb,
            };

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