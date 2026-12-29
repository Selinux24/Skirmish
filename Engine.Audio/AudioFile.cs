using System;
using System.Collections.Generic;
using System.IO;
using Vortice.Multimedia;
using Vortice.XAudio2;

namespace Engine.Audio
{
    using AudioFileReader = NAudio.Wave.AudioFileReader;
    using VorbisWaveReader = NAudio.Vorbis.VorbisWaveReader;
    using WaveStream = NAudio.Wave.WaveStream;

    /// <summary>
    /// Game audio file
    /// </summary>
    public class AudioFile : IDisposable
    {
        private const int DefaultBufferCount = 3;
        private const int DefaultBufferSize = 32 * 1024; //32Kb

        /// <summary>
        /// Container extensions decoded with the Vorbis decoder
        /// </summary>
        private static readonly HashSet<string> VorbisExtensions = new(StringComparer.OrdinalIgnoreCase) { ".ogg", ".oga" };

        /// <summary>
        /// Loads a file
        /// </summary>
        /// <param name="fileName">File name</param>
        public static AudioFile LoadFromFile(string fileName)
        {
            return new AudioFile(fileName);
        }

        private int currentSample = 0;
        private WaveStream audioDecoder;
        private readonly AudioBuffer[] audioBuffers;
        private readonly byte[][] memBuffers;
        private int nextBuffer = 0;

        /// <summary>
        /// File name
        /// </summary>
        public string FileName { get; private set; }
        /// <summary>
        /// Wave format
        /// </summary>
        public WaveFormat WaveFormat { get; private set; }
        /// <summary>
        /// Managed wave format description used across the audio seams
        /// </summary>
        public GameAudioWaveFormat WaveFormatInfo { get; private set; }
        /// <summary>
        /// Sound duration
        /// </summary>
        public TimeSpan Duration
        {
            get { return audioDecoder.TotalTime; }
        }
        /// <summary>
        /// Buffer count
        /// </summary>
        public int BufferCount { get; private set; } = DefaultBufferCount;

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="fileName">File name</param>
        public AudioFile(string fileName)
        {
            FileName = fileName;

            // Initialize the decoder for the file container (Vorbis for ogg containers)
            audioDecoder = CreateDecoder(fileName);

            // Convert and map the NAudio format to the native Vortice WaveFormat
            WaveFormat = WaveFormat.CreateCustomFormat(
                (WaveFormatEncoding)audioDecoder.WaveFormat.Encoding,
                audioDecoder.WaveFormat.SampleRate,
                audioDecoder.WaveFormat.Channels,
                audioDecoder.WaveFormat.AverageBytesPerSecond,
                audioDecoder.WaveFormat.BlockAlign,
                audioDecoder.WaveFormat.BitsPerSample
            );

            WaveFormatInfo = new GameAudioWaveFormat(
                (uint)audioDecoder.WaveFormat.Channels,
                (uint)audioDecoder.WaveFormat.SampleRate,
                (ushort)audioDecoder.WaveFormat.BitsPerSample,
                (uint)audioDecoder.WaveFormat.BlockAlign,
                (uint)audioDecoder.WaveFormat.AverageBytesPerSecond,
                (int)audioDecoder.WaveFormat.Encoding
            );

            // Initialize the circle buffer struct
            audioBuffers = new AudioBuffer[DefaultBufferCount];
            memBuffers = new byte[DefaultBufferCount][];

            for (int i = 0; i < DefaultBufferCount; i++)
            {
                memBuffers[i] = new byte[DefaultBufferSize];
                audioBuffers[i] = new AudioBuffer(memBuffers[i]);
            }
        }

        /// <summary>
        /// Creates the decoder for the file, selecting the Vorbis decoder for ogg containers
        /// </summary>
        /// <param name="fileName">File name</param>
        /// <returns>Returns the decoder for the file container</returns>
        private static WaveStream CreateDecoder(string fileName)
        {
            var extension = Path.GetExtension(fileName);

            return VorbisExtensions.Contains(extension)
                ? new VorbisWaveReader(fileName)
                : new AudioFileReader(fileName);
        }
        /// <summary>
        /// Destructor
        /// </summary>
        ~AudioFile()
        {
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
                audioDecoder?.Dispose();
            }
        }

        /// <summary>
        /// Set sound position
        /// </summary>
        /// <param name="start">Start time</param>
        public void SetPosition(TimeSpan start)
        {
            audioDecoder.CurrentTime = start;
            currentSample = 0;
        }

        /// <summary>
        /// Reads the buffer data from the decoder, and writes into the next audio buffer to submit to the Source Voice
        /// </summary>
        /// <param name="buffer">Returns the audio buffer prepared to submit</param>
        /// <returns>Returns true if there are more buffers to play</returns>
        public bool GetNextAudioBuffer(out GameAudioAudioBuffer buffer)
        {
            buffer = null;

            // Move to the next index in the circular buffer
            nextBuffer = (nextBuffer + 1) % BufferCount;

            // Read the bytes directly from NAudio using the specified size
            int bytesToRead = DefaultBufferSize;
            byte[] activeStorage = memBuffers[nextBuffer];

            uint bytesRead = (uint)audioDecoder.Read(activeStorage, 0, bytesToRead);

            // If no bytes were read, it means we have reached the end of the file.
            if (bytesRead <= 0)
            {
                return false;
            }

            Game.Logger.WriteTrace(this, $"Sample: {currentSample++}");

            // Build the managed buffer pointing to the segment of read bytes
            var targetBuffer = new GameAudioAudioBuffer(activeStorage, bytesRead);

            audioBuffers[nextBuffer] = null;
            buffer = targetBuffer;

            return true;
        }

        /// <summary>
        /// Gets the complete audio buffer
        /// </summary>
        /// <param name="isLooped">Looped buffer</param>
        /// <returns>Returns the audio buffer prepared to submit</returns>
        public AudioBuffer GetCompleteAudioBuffer(bool isLooped)
        {
            // The Vorbis decoder does not rewind reliably to the first sample, so a full read
            // always starts from a decoder positioned at the beginning of the file.
            if (audioDecoder.Position != 0)
            {
                var restarted = CreateDecoder(FileName);
                audioDecoder.Dispose();
                audioDecoder = restarted;
            }

            var bufferBytes = new List<byte>();
            byte[] tempBuffer = new byte[DefaultBufferSize];
            int bytesRead;

            // Read the entire multimedia file sequentially and accumulate it
            while ((bytesRead = audioDecoder.Read(tempBuffer, 0, tempBuffer.Length)) > 0)
            {
                if (bytesRead == tempBuffer.Length)
                {
                    bufferBytes.AddRange(tempBuffer);
                }
                else
                {
                    byte[] exactBuffer = new byte[bytesRead];
                    Buffer.BlockCopy(tempBuffer, 0, exactBuffer, 0, bytesRead);
                    bufferBytes.AddRange(exactBuffer);
                }
            }

            var finalArray = bufferBytes.ToArray();

            // Instantiate the Vortice buffer by passing it the total number of bytes.
            var result = new AudioBuffer(finalArray)
            {
                AudioBytes = (uint)finalArray.Length,
                Flags = BufferFlags.EndOfStream,
                LoopCount = isLooped ? (uint)XAudio2.LoopInfinite : 0,
            };

            return result;
        }
    }
}
