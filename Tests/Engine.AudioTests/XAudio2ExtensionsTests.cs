using Engine.Audio;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Vortice.XAudio2;

namespace Engine.AudioTests
{
    [TestClass]
    [OSCondition(OperatingSystems.Windows)]
    public class XAudio2ExtensionsTests
    {
        [TestMethod]
        public void ConvertCurve_GameToNativePreservesPoints()
        {
            var points = new[]
            {
                new GameAudioCurvePoint { Distance = 0.0f, DspSetting = 1.0f },
                new GameAudioCurvePoint { Distance = 1.0f, DspSetting = 0.0f },
            };

            CurvePoint[] native = XAudio2Extensions.ConvertCurve(points);

            Assert.HasCount(2, native);
            Assert.AreEqual(points[0].Distance, native[0].Distance);
            Assert.AreEqual(points[0].DspSetting, native[0].DspSetting);
            Assert.AreEqual(points[1].Distance, native[1].Distance);
            Assert.AreEqual(points[1].DspSetting, native[1].DspSetting);
        }

        [TestMethod]
        public void ConvertCurve_NativeToGamePreservesPoints()
        {
            var native = new[]
            {
                new CurvePoint { Distance = 0.0f, DspSetting = 1.0f },
                new CurvePoint { Distance = 1.0f, DspSetting = 0.0f },
            };

            GameAudioCurvePoint[] game = XAudio2Extensions.ConvertCurve(native);

            Assert.HasCount(2, game);
            Assert.AreEqual(native[0].Distance, game[0].Distance);
            Assert.AreEqual(native[0].DspSetting, game[0].DspSetting);
            Assert.AreEqual(native[1].Distance, game[1].Distance);
            Assert.AreEqual(native[1].DspSetting, game[1].DspSetting);
        }

        [TestMethod]
        public void ConvertCurve_RoundTripsAndHandlesNull()
        {
            var points = GameAudioCurvePoint.DefaultLinearCurve;
            GameAudioCurvePoint[] roundTrip = XAudio2Extensions.ConvertCurve(XAudio2Extensions.ConvertCurve(points));

            Assert.HasCount(points.Length, roundTrip);
            for (int i = 0; i < points.Length; i++)
            {
                Assert.AreEqual(points[i].Distance, roundTrip[i].Distance);
                Assert.AreEqual(points[i].DspSetting, roundTrip[i].DspSetting);
            }

            Assert.IsNull(XAudio2Extensions.ConvertCurve((GameAudioCurvePoint[])null));
            Assert.IsNull(XAudio2Extensions.ConvertCurve((CurvePoint[])null));
        }
    }
}