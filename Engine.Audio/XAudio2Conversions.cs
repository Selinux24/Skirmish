using System;
using Vortice.Multimedia;
using Vortice.XAPO;
using Vortice.XAudio2;
using Vortice.XAudio2.Fx;

namespace Engine.Audio
{
    using BufferFlags = Vortice.XAudio2.BufferFlags;

    /// <summary>
    /// Translates managed audio parameters to their native XAudio2 equivalents so the public
    /// interfaces never expose native types.
    /// </summary>
    static class XAudio2Conversions
    {
        /// <summary>
        /// Converts a managed wave format to the native Vortice wave format
        /// </summary>
        /// <param name="format">Managed wave format</param>
        /// <returns>Returns the native wave format</returns>
        public static WaveFormat ToWaveFormat(GameAudioWaveFormat format)
        {
            return WaveFormat.CreateCustomFormat(
                (WaveFormatEncoding)format.Encoding,
                (int)format.SampleRate,
                (int)format.Channels,
                (int)format.AverageBytesPerSecond,
                (int)format.BlockAlign,
                (int)format.BitsPerSample);
        }
        /// <summary>
        /// Converts a managed audio buffer to the native Vortice audio buffer
        /// </summary>
        /// <param name="buffer">Managed audio buffer</param>
        /// <returns>Returns the native audio buffer</returns>
        public static AudioBuffer ToAudioBuffer(GameAudioAudioBuffer buffer)
        {
            var audioBuffer = new AudioBuffer(buffer.Data)
            {
                AudioBytes = buffer.AudioBytes,
            };

            if (buffer.EndOfStream)
            {
                audioBuffer.Flags |= BufferFlags.EndOfStream;
            }

            if (buffer.LoopCount > 0)
            {
                audioBuffer.LoopCount = buffer.LoopCount;
            }

            return audioBuffer;
        }
        /// <summary>
        /// Converts managed calculate flags to the native Vortice calculate flags
        /// </summary>
        /// <param name="flags">Managed flags</param>
        /// <returns>Returns the native flags</returns>
        public static CalculateFlags ToCalculateFlags(GameAudioCalculateFlags flags)
        {
            var result = CalculateFlags.None;

            if (flags.HasFlag(GameAudioCalculateFlags.Matrix)) result |= CalculateFlags.Matrix;
            if (flags.HasFlag(GameAudioCalculateFlags.Doppler)) result |= CalculateFlags.Doppler;
            if (flags.HasFlag(GameAudioCalculateFlags.LpfDirect)) result |= CalculateFlags.LpfDirect;
            if (flags.HasFlag(GameAudioCalculateFlags.RedirectToLfe)) result |= CalculateFlags.RedirectToLfe;
            if (flags.HasFlag(GameAudioCalculateFlags.Reverb)) result |= CalculateFlags.Reverb;
            if (flags.HasFlag(GameAudioCalculateFlags.LpfReverb)) result |= CalculateFlags.LpfReverb;

            return result;
        }
        /// <summary>
        /// Converts managed filter parameters to the native Vortice filter parameters
        /// </summary>
        /// <param name="parameters">Managed filter parameters</param>
        /// <returns>Returns the native filter parameters</returns>
        public static FilterParameters ToFilterParameters(GameAudioFilterParameters parameters)
        {
            return new FilterParameters
            {
                Type = parameters.Type switch
                {
                    GameAudioFilterType.LowPassFilter => FilterType.LowPassFilter,
                    GameAudioFilterType.HighPassFilter => FilterType.HighPassFilter,
                    GameAudioFilterType.BandPassFilter => FilterType.BandPassFilter,
                    GameAudioFilterType.NotchFilter => FilterType.NotchFilter,
                    _ => FilterType.LowPassFilter,
                },
                Frequency = parameters.Frequency,
                OneOverQ = parameters.OneOverQ,
            };
        }
        /// <summary>
        /// Converts managed mastering limiter parameters to the native Vortice parameters
        /// </summary>
        /// <param name="parameters">Managed limiter parameters</param>
        /// <returns>Returns the native limiter parameters</returns>
        public static MasteringLimiterParameters ToMasteringLimiterParameters(GameAudioMasteringLimiterParameters parameters)
            => new()
            {
                Release = parameters.Release,
                Loudness = parameters.Loudness,
            };
        /// <summary>
        /// Applies a managed effect chain descriptor to a native voice, creating and disposing the
        /// underlying native effect around the call
        /// </summary>
        /// <param name="voice">Native voice</param>
        /// <param name="descriptor">Managed effect descriptor</param>
        public static void SetEffectChain(IXAudio2Voice voice, GameAudioEffectDescriptor descriptor)
        {
            var effect = descriptor.Kind switch
            {
                GameAudioEffectKind.MasteringLimiter => XAPO.CreateFX(XAPO.CLSID_FXMasteringLimiter),
                GameAudioEffectKind.Reverb => Fx.XAudio2CreateReverb(),
                _ => throw new ArgumentOutOfRangeException(nameof(descriptor), descriptor.Kind, $"Unsupported effect kind {descriptor.Kind}"),
            };

            using (effect)
            {
                var nativeDescriptor = new EffectDescriptor(effect)
                {
                    InitialState = descriptor.InitialState,
                    OutputChannelCount = descriptor.OutputChannelCount,
                };

                voice.SetEffectChain(nativeDescriptor).CheckError();
            }
        }
    }
}