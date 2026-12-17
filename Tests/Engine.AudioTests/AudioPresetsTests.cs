using Engine.Audio;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace Engine.AudioTests
{
    [ExcludeFromCodeCoverage]
    [TestClass]
    [OSCondition(OperatingSystems.Windows)]
    public class AudioPresetsTests
    {
        [TestMethod]
        public void ExposesCountNamesAndConversion()
        {
            Assert.AreEqual(30, AudioPresets.NumPresets);

            var names = AudioPresets.GetPresetNames().ToArray();
            Assert.IsNotEmpty(names);

            // ReverbParameters is a value type, so distinct presets must convert to distinct values.
            Assert.AreNotEqual(
                AudioPresets.Convert(GameAudioReverbPresets.Cave),
                AudioPresets.Convert(GameAudioReverbPresets.Room));
        }
    }
}