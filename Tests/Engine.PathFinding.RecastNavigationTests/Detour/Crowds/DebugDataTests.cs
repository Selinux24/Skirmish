using Engine.PathFinding.RecastNavigation.Detour.Crowds;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFinding.RecastNavigationTests.Detour.Crowds
{
    [ExcludeFromCodeCoverage]
    [TestClass()]
    public class DebugDataTests
    {
        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
        }

        [TestMethod()]
        public void NormalizeArray_ScalesToZeroOneRange()
        {
            var arr = new DebugData[3];
            for (int i = 0; i < 3; i++)
            {
                arr[i] = new DebugData { Pen = i * 5f, Vpen = i * 5f, Vcpen = i * 5f, Spen = i * 5f, Tpen = i * 5f };
            }

            DebugData.NormalizeArray(arr, 3);

            Assert.AreEqual(0f, arr[0].Pen, 0.001f);
            Assert.AreEqual(0.5f, arr[1].Pen, 0.001f);
            Assert.AreEqual(1f, arr[2].Pen, 0.001f);
            Assert.AreEqual(0f, arr[0].Vpen, 0.001f);
            Assert.AreEqual(1f, arr[2].Vcpen, 0.001f);
            Assert.AreEqual(0f, arr[0].Spen, 0.001f);
            Assert.AreEqual(1f, arr[2].Tpen, 0.001f);
        }

        [TestMethod()]
        public void NormalizeArray_ZeroRange_ClampsToZero()
        {
            var arr = new DebugData[2];
            arr[0] = new DebugData { Pen = 3f, Vpen = 3f, Vcpen = 3f, Spen = 3f, Tpen = 3f };
            arr[1] = new DebugData { Pen = 3f, Vpen = 3f, Vcpen = 3f, Spen = 3f, Tpen = 3f };

            DebugData.NormalizeArray(arr, 2);

            Assert.AreEqual(0f, arr[0].Pen, 0.001f);
            Assert.AreEqual(0f, arr[1].Pen, 0.001f);
        }

        [TestMethod()]
        public void NormalizeArray_SingleElement()
        {
            var arr = new DebugData[1];
            arr[0] = new DebugData { Pen = 7f, Vpen = 7f, Vcpen = 7f, Spen = 7f, Tpen = 7f };

            DebugData.NormalizeArray(arr, 1);

            Assert.AreEqual(0f, arr[0].Pen, 0.001f);
        }
    }
}