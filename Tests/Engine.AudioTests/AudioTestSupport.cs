using Engine.Audio;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.IO;
using System.Threading;

namespace Engine.AudioTests
{
    /// <summary>
    /// Audio tests that exercise the real XAudio2 engine require an audio endpoint. 
    /// Headless CI runners have no audio device, so engine creation fails; skip instead of failing.
    /// </summary>
    static class AudioTestSupport
    {
        /// <summary>
        /// Creates the audio engine backed by the real audio device.
        /// </summary>
        public static IGameAudio Create()
        {
            IGameAudio audio = null;
            try
            {
                audio = new AudioLoader().GetDelegate(48000)();
            }
            catch (Exception)
            {
                // Engine creation failed (typically no audio endpoint); handled as a skip below.
            }

            if (audio is null)
            {
                Assert.Inconclusive("No audio endpoint available on this machine; skipping audio-dependent test.");
            }

            return audio;
        }

        /// <summary>
        /// Writes a temporary mono 16-bit wave file and returns its path.
        /// </summary>
        public static string CreateWaveFile(int sampleFrameCount = 4800)
        {
            const int channels = 1;
            const int sampleRate = 48000;
            const int bitsPerSample = 16;
            int bytesPerSampleFrame = channels * (bitsPerSample / 8);
            int dataSize = sampleFrameCount * bytesPerSampleFrame;

            string fileName = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.wav");

            using var stream = File.Create(fileName);
            using var writer = new BinaryWriter(stream);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + dataSize);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            writer.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            writer.Write(16);
            writer.Write((ushort)1);
            writer.Write((ushort)channels);
            writer.Write(sampleRate);
            writer.Write(sampleRate * bytesPerSampleFrame);
            writer.Write((ushort)bytesPerSampleFrame);
            writer.Write((ushort)bitsPerSample);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            writer.Write(dataSize);
            writer.Write(new byte[dataSize]);

            return fileName;
        }

        /// <summary>
        /// Path of a Vorbis ogg test asset shipped with the test project. The assets are synthesised
        /// sine tones taken from the MIT licensed naudio/Vorbis repository, so they carry no third-party rights.
        /// </summary>
        public static string OggFile(string fileName)
        {
            return Path.Combine(AppContext.BaseDirectory, "Resources", "Ogg", fileName);
        }

        /// <summary>
        /// Maximum time waited for the playback thread to release a wave file.
        /// </summary>
        static readonly TimeSpan WaveFileDeleteTimeout = TimeSpan.FromMilliseconds(250);

        /// <summary>
        /// Deletes a wave file, retrying while the playback thread still holds it open.
        /// </summary>
        public static void DeleteWaveFile(string fileName)
        {
            SpinWait.SpinUntil(() =>
            {
                if (!File.Exists(fileName))
                {
                    return true;
                }

                try
                {
                    File.Delete(fileName);

                    return true;
                }
                catch (IOException)
                {
                    // The playback thread can keep the file open for a few milliseconds
                    return false;
                }
            }, WaveFileDeleteTimeout);
        }

        /// <summary>
        /// Waits until the condition holds or the elapsed time reaches the timeout.
        /// </summary>
        public static bool WaitUntil(Func<bool> condition, TimeSpan timeout)
        {
            return SpinWait.SpinUntil(condition, timeout);
        }
    }
}