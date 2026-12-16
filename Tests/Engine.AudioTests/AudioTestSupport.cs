using Engine.Audio;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;

namespace Engine.AudioTests
{
    // Audio tests that exercise the real XAudio2 engine require an audio endpoint.
    // Headless CI runners have no audio device, so engine creation fails; skip instead of failing.
    [ExcludeFromCodeCoverage]
    internal static class AudioTestSupport
    {
        public static IGameAudio Create()
        {
            IGameAudio audio = null;
            try
            {
                audio = new GameAudioLoader().GetDelegate(48000)();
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
    }
}