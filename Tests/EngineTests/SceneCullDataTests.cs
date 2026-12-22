using Engine;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EngineTests
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public sealed class SceneCullDataTests
    {
        [TestMethod]
        public void Empty_IsNotCulledAndFarthest()
        {
            var data = SceneCullData.Empty;

            Assert.IsFalse(data.Culled);
            Assert.AreEqual(float.MaxValue, data.Distance);
        }

        [TestMethod]
        public void Default_ValueType_StartsUnculledAtZeroDistance()
        {
            var data = new SceneCullData();

            Assert.IsFalse(data.Culled);
            Assert.AreEqual(0f, data.Distance);
        }

        [TestMethod]
        public void Properties_AreMutable()
        {
            var data = new SceneCullData { Culled = true, Distance = 12.5f };

            Assert.IsTrue(data.Culled);
            Assert.AreEqual(12.5f, data.Distance);
        }
    }
}