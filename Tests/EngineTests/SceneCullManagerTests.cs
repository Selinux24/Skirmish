using Engine;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace EngineTests
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public sealed class SceneCullManagerTests
    {
        sealed class FakeCullable(bool cullResult, float cullDistance) : ICullable
        {
            public bool CullResult { get; set; } = cullResult;
            public int CallCount { get; private set; }
            public int LastCullIndex { get; private set; }
            public ICullingVolume LastVolume { get; private set; }

            public bool Cull(int cullIndex, ICullingVolume volume, out float distance)
            {
                CallCount++;
                LastCullIndex = cullIndex;
                LastVolume = volume;
                distance = cullDistance;
                return CullResult;
            }
        }

        static Mock<ICullingVolume> CreateVolume()
        {
            return new Mock<ICullingVolume>();
        }

        [TestMethod]
        public void Cull_NoObjects_ReturnsFalse()
        {
            var manager = new SceneCullManager();

            Assert.IsFalse(manager.Cull(0, CreateVolume().Object, []));
        }

        [TestMethod]
        public void Cull_VisibleObject_ReturnsTrue()
        {
            var manager = new SceneCullManager();
            var item = new FakeCullable(false, 3f);

            Assert.IsTrue(manager.Cull(0, CreateVolume().Object, [item]));
        }

        [TestMethod]
        public void Cull_AllObjectsCulled_ReturnsFalse()
        {
            var manager = new SceneCullManager();

            var result = manager.Cull(0, CreateVolume().Object, [new FakeCullable(true, 1f), new FakeCullable(true, 2f)]);

            Assert.IsFalse(result);
        }

        [TestMethod]
        public void Cull_MixedResults_ReturnsTrueWhenAnyObjectIsVisible()
        {
            var manager = new SceneCullManager();
            var culled = new FakeCullable(true, 1f);
            var visible = new FakeCullable(false, 8.5f);

            Assert.IsTrue(manager.Cull(0, CreateVolume().Object, [culled, visible]));
        }

        [TestMethod]
        public void Cull_VisibleObjectsOnly_ReturnsTrueAndTestsAllObjects()
        {
            var manager = new SceneCullManager();
            var first = new FakeCullable(false, 1f);
            var second = new FakeCullable(false, 2f);

            Assert.IsTrue(manager.Cull(0, CreateVolume().Object, [first, second]));
            Assert.AreEqual(1, first.CallCount);
            Assert.AreEqual(1, second.CallCount);
        }

        [TestMethod]
        public void Cull_ForwardsIndexAndVolumeToEachObject()
        {
            var manager = new SceneCullManager();
            var volume = CreateVolume().Object;
            var first = new FakeCullable(false, 1f);
            var second = new FakeCullable(true, 1f);

            manager.Cull(7, volume, [first, second]);

            Assert.AreEqual(1, first.CallCount);
            Assert.AreEqual(1, second.CallCount);
            Assert.AreEqual(7, first.LastCullIndex);
            Assert.AreEqual(7, second.LastCullIndex);
            Assert.AreSame(volume, first.LastVolume);
            Assert.AreSame(volume, second.LastVolume);
        }

        [TestMethod]
        public void Cull_TwoCullIndices_ReportsVisibilityForBothPasses()
        {
            var manager = new SceneCullManager();
            var volume = CreateVolume().Object;
            var item = new FakeCullable(false, 4f);

            Assert.IsTrue(manager.Cull(0, volume, [item]));
            Assert.AreEqual(0, item.LastCullIndex);

            item.CullResult = true;

            Assert.IsFalse(manager.Cull(1, volume, [item]));
            Assert.AreEqual(1, item.LastCullIndex);
            Assert.AreEqual(2, item.CallCount);
        }

        [TestMethod]
        public void GetCullValue_UnknownObject_ReturnsEmpty()
        {
            var manager = new SceneCullManager();

            var data = manager.GetCullValue(0, new FakeCullable(false, 1f));

            Assert.IsFalse(data.Culled);
            Assert.AreEqual(float.MaxValue, data.Distance);
        }

        [TestMethod]
        public void GetCullValue_IndexBeyondStoredData_ReturnsEmpty()
        {
            var manager = new SceneCullManager();
            var item = new FakeCullable(false, 2f);

            manager.Cull(0, CreateVolume().Object, [item]);

            var data = manager.GetCullValue(5, item);

            Assert.IsFalse(data.Culled);
            Assert.AreEqual(float.MaxValue, data.Distance);
        }

        [TestMethod]
        public void GetCullValue_AfterCull_ReturnsPersistedCullData()
        {
            var manager = new SceneCullManager();
            var item = new FakeCullable(false, 1.5f);

            Assert.IsTrue(manager.Cull(0, CreateVolume().Object, [item]));

            var data = manager.GetCullValue(0, item);

            Assert.IsFalse(data.Culled);
            Assert.AreEqual(1.5f, data.Distance);
        }

        [TestMethod]
        public void GetCullValue_AfterCull_ReturnsCulledFlag()
        {
            var manager = new SceneCullManager();
            var item = new FakeCullable(true, 4.5f);

            Assert.IsFalse(manager.Cull(0, CreateVolume().Object, [item]));

            var data = manager.GetCullValue(0, item);

            Assert.IsTrue(data.Culled);
            Assert.AreEqual(4.5f, data.Distance);
        }

        [TestMethod]
        public void GetCullValue_CulledThenVisible_OverwritesStoredData()
        {
            var manager = new SceneCullManager();
            var item = new FakeCullable(true, 9f);
            var volume = CreateVolume().Object;

            manager.Cull(0, volume, [item]);
            Assert.IsTrue(manager.GetCullValue(0, item).Culled);

            item.CullResult = false;

            manager.Cull(0, volume, [item]);

            Assert.IsFalse(manager.GetCullValue(0, item).Culled);
            Assert.AreEqual(9f, manager.GetCullValue(0, item).Distance);
        }

        [TestMethod]
        public void GetCullValue_EachObjectKeepsItsOwnCullData()
        {
            var manager = new SceneCullManager();
            var culled = new FakeCullable(true, 2f);
            var visible = new FakeCullable(false, 7f);

            manager.Cull(0, CreateVolume().Object, [culled, visible]);

            Assert.IsTrue(manager.GetCullValue(0, culled).Culled);
            Assert.IsFalse(manager.GetCullValue(0, visible).Culled);
            Assert.AreEqual(2f, manager.GetCullValue(0, culled).Distance);
            Assert.AreEqual(7f, manager.GetCullValue(0, visible).Distance);
        }

        [TestMethod]
        public void GetCullValue_CullIndicesAreStoredIndependently()
        {
            var manager = new SceneCullManager();
            var item = new FakeCullable(true, 3f);
            var volume = CreateVolume().Object;

            manager.Cull(0, volume, [item]);

            item.CullResult = false;

            manager.Cull(1, volume, [item]);

            Assert.IsTrue(manager.GetCullValue(0, item).Culled);
            Assert.AreEqual(3f, manager.GetCullValue(0, item).Distance);
            Assert.IsFalse(manager.GetCullValue(1, item).Culled);
            Assert.AreEqual(3f, manager.GetCullValue(1, item).Distance);
        }

        [TestMethod]
        public void GetCullValue_HigherIndex_PadsLowerIndicesWithEmptyData()
        {
            var manager = new SceneCullManager();
            var item = new FakeCullable(false, 6f);

            manager.Cull(2, CreateVolume().Object, [item]);

            // Padded indices match the data returned for unknown indices
            Assert.IsFalse(manager.GetCullValue(0, item).Culled);
            Assert.AreEqual(float.MaxValue, manager.GetCullValue(0, item).Distance);
            Assert.IsFalse(manager.GetCullValue(1, item).Culled);
            Assert.AreEqual(float.MaxValue, manager.GetCullValue(1, item).Distance);

            Assert.IsFalse(manager.GetCullValue(2, item).Culled);
            Assert.AreEqual(6f, manager.GetCullValue(2, item).Distance);
        }
    }
}