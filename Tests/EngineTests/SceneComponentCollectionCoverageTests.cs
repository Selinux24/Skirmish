using Engine;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;

namespace EngineTests
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class SceneComponentCollectionCoverageTests
    {
        public TestContext TestContext { get; set; }

        private static Mock<ISceneObject> Setup(string id, SceneObjectUsages usage = SceneObjectUsages.None, int layer = 0)
        {
            var obj = new Mock<ISceneObject>();
            obj.SetupAllProperties();

            obj.Setup(o => o.Id).Returns(id);
            obj.Setup(o => o.Name).Returns(id);

            obj.Object.Usage = usage;
            obj.Object.ProcessingLayer = layer;

            return obj;
        }

        private static Mock<IMockDisposable> SetupDisposable(string id)
        {
            var obj = new Mock<IMockDisposable>();
            obj.SetupAllProperties();

            obj.Setup(o => o.Id).Returns(id);
            obj.Setup(o => o.Name).Returns(id);

            return obj;
        }

        [TestMethod()]
        public void Dispose_DisposesDisposableComponentsAndClearsCollection()
        {
            var coll = new SceneComponentCollection();
            var disposable = SetupDisposable("disposable");
            var plain = Setup("plain");

            coll.AddComponent(disposable.Object, SceneObjectUsages.Object, 0);
            coll.AddComponent(plain.Object, SceneObjectUsages.Object, 0);

            Assert.AreEqual(2, coll.Count);

            coll.Dispose();

            Assert.AreEqual(0, coll.Count);
            disposable.Verify(d => d.Dispose(), Times.Once);
        }

        [TestMethod()]
        public void Dispose_KeepsCollectionQueryable()
        {
            var coll = new SceneComponentCollection();
            coll.AddComponent(Setup("component").Object, SceneObjectUsages.Object, 0);

            coll.Dispose();

            Assert.IsTrue(coll.Disposed);
            Assert.AreEqual(0, coll.Count);
            Assert.IsEmpty(coll.Get());
        }

        [TestMethod()]
        public void AddComponent_WhenDisposed_IsIgnored()
        {
            var coll = new SceneComponentCollection();
            var added = false;

            coll.Dispose();
            coll.AddComponent(Setup("component").Object, SceneObjectUsages.Object, 0, components => added = true);

            Assert.AreEqual(0, coll.Count);
            Assert.IsFalse(added, "The callback must not run when the component is dropped");
        }

        [TestMethod()]
        public void Dispose_EmptyCollection_DoesNotThrow()
        {
            var coll = new SceneComponentCollection();
            coll.Dispose();

            Assert.AreEqual(0, coll.Count);
        }

        [TestMethod()]
        public void AddComponent_CallbackIsInvoked()
        {
            var coll = new SceneComponentCollection();
            var component = Setup("component");
            ISceneObject[] received = null;

            coll.AddComponent(component.Object, SceneObjectUsages.Object, 0, components => received = components);

            Assert.IsNotNull(received);
            Assert.HasCount(1, received);
            Assert.AreEqual(component.Object, received[0]);
            Assert.AreEqual(1, coll.Count);
        }

        [TestMethod()]
        public void RemoveComponent_Null_DoesNothing()
        {
            var coll = new SceneComponentCollection();
            var component = Setup("component");
            coll.AddComponent(component.Object, SceneObjectUsages.Object, 0);

            coll.RemoveComponent(null);

            Assert.AreEqual(1, coll.Count);
        }

        [TestMethod()]
        public void RemoveComponent_DisposesDisposableComponent()
        {
            var coll = new SceneComponentCollection();
            var disposable = SetupDisposable("disposable");
            coll.AddComponent(disposable.Object, SceneObjectUsages.Object, 0);

            coll.RemoveComponent(disposable.Object);

            Assert.AreEqual(0, coll.Count);
            disposable.Verify(d => d.Dispose(), Times.Once);
        }

        [TestMethod()]
        public void RemoveComponents_Null_Throws()
        {
            var coll = new SceneComponentCollection();

            Assert.Throws<ArgumentNullException>(() => coll.RemoveComponents(null));
        }

        [TestMethod()]
        public void RemoveComponents_EmptyArray_DoesNothing()
        {
            var coll = new SceneComponentCollection();
            var component = Setup("component");
            coll.AddComponent(component.Object, SceneObjectUsages.Object, 0);

            coll.RemoveComponents([]);

            Assert.AreEqual(1, coll.Count);
            Assert.AreEqual(component.Object, coll.Get()[0]);
        }

        [TestMethod()]
        public void RemoveComponents_InvokesCallbackAndDisposesComponents()
        {
            var coll = new SceneComponentCollection();
            var disposable1 = SetupDisposable("disposable1");
            var disposable2 = SetupDisposable("disposable2");
            var plain = Setup("plain");

            coll.AddComponent(disposable1.Object, SceneObjectUsages.Object, 0);
            coll.AddComponent(disposable2.Object, SceneObjectUsages.Object, 0);
            coll.AddComponent(plain.Object, SceneObjectUsages.Object, 0);

            ISceneObject[] removed = null;
            coll.RemoveComponents([disposable1.Object, disposable2.Object], components => removed = components);

            Assert.IsNotNull(removed);
            Assert.HasCount(2, removed);
            Assert.AreEqual(1, coll.Count);
            Assert.AreEqual(plain.Object, coll.Get()[0]);
            disposable1.Verify(d => d.Dispose(), Times.Once);
            disposable2.Verify(d => d.Dispose(), Times.Once);
        }

        [TestMethod()]
        public void Get_IndexedPredicate_FiltersAndThrowsOnNull()
        {
            var coll = new SceneComponentCollection();
            coll.AddComponent(Setup("object", SceneObjectUsages.Object, 0).Object, SceneObjectUsages.Object, 0);
            coll.AddComponent(Setup("none", SceneObjectUsages.None, 0).Object, SceneObjectUsages.None, 0);

            Assert.Throws<ArgumentNullException>(() => coll.Get((Func<ISceneObject, int, bool>)null));

            var result = coll.Get((c, i) => c.Usage == SceneObjectUsages.Object);

            Assert.HasCount(1, result);
            Assert.AreEqual(SceneObjectUsages.Object, result[0].Usage);
        }

        [TestMethod()]
        public void Get_UsageAndIndexedPredicate_CoversAllPaths()
        {
            var coll = new SceneComponentCollection();
            var objectLayer0 = Setup("objectLayer0", SceneObjectUsages.Object, 0);
            var objectLayer1 = Setup("objectLayer1", SceneObjectUsages.Object, 1);
            var none = Setup("none", SceneObjectUsages.None, 0);

            coll.AddComponent(objectLayer0.Object, SceneObjectUsages.Object, 0);
            coll.AddComponent(objectLayer1.Object, SceneObjectUsages.Object, 1);
            coll.AddComponent(none.Object, SceneObjectUsages.None, 0);

            Assert.Throws<ArgumentNullException>(() => coll.Get(SceneObjectUsages.Object, (Func<ISceneObject, int, bool>)null));

            var allMatching = coll.Get(SceneObjectUsages.None, (c, i) => true);
            Assert.HasCount(3, allMatching);

            var layer0 = coll.Get(SceneObjectUsages.Object, (c, i) => c.ProcessingLayer == 0);
            Assert.HasCount(1, layer0);
            Assert.AreEqual(objectLayer0.Object, layer0[0]);
        }

        [TestMethod()]
        public void ByIdAndByName_NullOrEmpty_ReturnNull()
        {
            var coll = new SceneComponentCollection();
            var component = Setup("component", SceneObjectUsages.Object, 0);
            coll.AddComponent(component.Object, SceneObjectUsages.Object, 0);

            Assert.IsNull(coll.ById(null));
            Assert.IsNull(coll.ById(string.Empty));
            Assert.IsNull(coll.ByName(null));
            Assert.IsNull(coll.ByName(string.Empty));

            Assert.IsNotNull(coll.ById("component"));
            Assert.IsNotNull(coll.ByName("component"));
        }
    }

    public interface IMockDisposable : ISceneObject, IDisposable
    {
    }
}