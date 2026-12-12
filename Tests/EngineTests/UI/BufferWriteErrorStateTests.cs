using Engine;
using Engine.BuiltIn.Components.Foliage;
using Engine.BuiltIn.Components.Geometry;
using Engine.BuiltIn.Components.Models;
using Engine.BuiltIn.Components.Particles;
using Engine.BuiltIn.Format;
using Engine.BuiltIn.UI;
using Engine.Common;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace EngineTests.UI
{
    /// <summary>
    /// Tests for the component-level buffer write error state (IBufferWriteError)
    /// </summary>
    /// <remarks>
    /// Every final component that requests buffer writes must expose a dirty state with a
    /// descriptive text when a write cannot be produced, so the application can observe
    /// the problem and react (retry, log, or exit the execution)
    /// </remarks>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class BufferWriteErrorStateTests
    {
        public TestContext TestContext { get; set; }

        static Game game;
        static Scene scene;

        [TestInitialize]
        public void SetupTest()
        {
            WindowsExtensions.Startup();

            game = new Game("Unit testing game");

            scene = new Scene(game);
        }

        /// <summary>
        /// A newly created component must start with a clean write state
        /// </summary>
        [TestMethod()]
        public void NewDrawableComponent_ShouldStartWithCleanWriteState()
        {
            var component = new WriteStateTestComponent(scene);

            Assert.IsFalse(component.IsWriteError, "A new component should not be dirty");
            Assert.IsNull(component.WriteError, "A new component should not have a write error description");
            Assert.IsInstanceOfType(component, typeof(IBufferWriteError), "Drawable components must expose the buffer write error state");
        }

        /// <summary>
        /// When a buffer write cannot be produced, the component must be flagged as dirty
        /// with the descriptive text of the problem
        /// </summary>
        [TestMethod()]
        public void FailedWrite_ShouldFlagComponentAsDirtyWithDescriptiveText()
        {
            var component = new WriteStateTestComponent(scene);

            component.SimulateFailedWrite("Vertex buffer write failed: data could not be uploaded");

            Assert.IsTrue(component.IsWriteError, "Component must be flagged as dirty after a failed write");
            Assert.AreEqual("Vertex buffer write failed: data could not be uploaded", component.WriteError, "The write error description must be propagated");
        }

        /// <summary>
        /// Repeated identical failures must keep the same dirty state (no state churn)
        /// </summary>
        [TestMethod()]
        public void RepeatedIdenticalFailedWrites_ShouldKeepDirtyState()
        {
            var component = new WriteStateTestComponent(scene);

            component.SimulateFailedWrite("Descriptor not ready");
            component.SimulateFailedWrite("Descriptor not ready");

            Assert.IsTrue(component.IsWriteError, "Component must remain dirty");
            Assert.AreEqual("Descriptor not ready", component.WriteError, "Repeated identical failures must keep the same description");
        }

        /// <summary>
        /// A different problem must replace the previous description (latest state wins)
        /// </summary>
        [TestMethod()]
        public void DifferentFailedWrite_ShouldReplacePreviousDescription()
        {
            var component = new WriteStateTestComponent(scene);

            component.SimulateFailedWrite("First problem");
            component.SimulateFailedWrite("Second problem");

            Assert.IsTrue(component.IsWriteError, "Component must remain dirty");
            Assert.AreEqual("Second problem", component.WriteError, "The latest write problem must be the observable one");
        }

        /// <summary>
        /// After a successful write, the component must return to a clean state
        /// </summary>
        [TestMethod()]
        public void SuccessfulWrite_ShouldRestoreCleanState()
        {
            var component = new WriteStateTestComponent(scene);

            component.SimulateFailedWrite("Buffer not allocated");
            component.SimulateSuccessfulWrite();

            Assert.IsFalse(component.IsWriteError, "Component must be clean after a successful write");
            Assert.IsNull(component.WriteError, "The write error description must be cleared after a successful write");
        }

        /// <summary>
        /// All the final components that request buffer writes must expose the state
        /// </summary>
        [TestMethod()]
        public void FinalComponents_ShouldExposeBufferWriteErrorState()
        {
            Assert.IsTrue(typeof(IBufferWriteError).IsAssignableFrom(typeof(GeometryDrawer<VertexFont>)), "GeometryDrawer must expose the buffer write error state");
            Assert.IsTrue(typeof(IBufferWriteError).IsAssignableFrom(typeof(GeometryColorDrawer<Line3D>)), "GeometryColorDrawer must expose the buffer write error state");
            Assert.IsTrue(typeof(IBufferWriteError).IsAssignableFrom(typeof(ModelInstanced)), "ModelInstanced must expose the buffer write error state");
            Assert.IsTrue(typeof(IBufferWriteError).IsAssignableFrom(typeof(Foliage)), "Foliage must expose the buffer write error state");
            Assert.IsTrue(typeof(IBufferWriteError).IsAssignableFrom(typeof(ParticleManager)), "ParticleManager must expose the buffer write error state");
            Assert.IsTrue(typeof(IBufferWriteError).IsAssignableFrom(typeof(ParticleSystemCpu)), "ParticleSystemCpu must expose the buffer write error state");
            Assert.IsTrue(typeof(IBufferWriteError).IsAssignableFrom(typeof(UITextArea)), "UITextArea must expose the buffer write error state");
        }
    }

    /// <summary>
    /// Minimal drawable component used to exercise the write error state mechanism
    /// </summary>
    class WriteStateTestComponent(Scene scene) : Drawable<SceneObjectDescription>(scene, "WriteStateTest", "WriteStateTest")
    {
        /// <summary>
        /// Simulates a buffer write that cannot be produced
        /// </summary>
        /// <param name="details">Descriptive text of the write problem</param>
        public void SimulateFailedWrite(string details)
        {
            MarkWriteError(details);
        }
        /// <summary>
        /// Simulates a successful buffer write
        /// </summary>
        public void SimulateSuccessfulWrite()
        {
            ClearWriteError();
        }
    }
}