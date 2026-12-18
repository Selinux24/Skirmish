using Engine;
using Engine.BuiltIn.Format;
using Engine.Common;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace EngineTests.Common
{
    /// <summary>
    /// Tests for EngineVertexBuffer write methods
    /// </summary>
    /// <remarks>
    /// Write must delegate into the underlying device context write and TryWrite must report
    /// whether the data was completely written into the buffer
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class EngineVertexBufferWriteTests
    {
        public TestContext TestContext { get; set; }

        static Game game;

        [TestInitialize]
        public void SetupTest()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused
            game ??= new Game("Unit testing game");
        }
        /// <summary>
        /// TryWrite must report true when the device context accepts the data
        /// </summary>
        [TestMethod()]
        public void TryWriteWithSuccessfulDeviceContext_ShouldReturnTrue()
        {
            using var buffer = new EngineVertexBuffer<VertexFont>(game.Graphics, "TryWriteSuccess", new VertexFont[4], VertexBufferParams.Dynamic);

            var dc = new Mock<IEngineDeviceContext>();
            dc.Setup(d => d.WriteDiscardBuffer<VertexFont>(It.IsAny<EngineBuffer>(), It.IsAny<VertexFont[]>())).Returns(true);

            Assert.IsTrue(buffer.TryWrite(dc.Object, new VertexFont[4]));
        }
        /// <summary>
        /// TryWrite must report false when the device context cannot write the data
        /// </summary>
        [TestMethod()]
        public void TryWriteWithFailedDeviceContext_ShouldReturnFalse()
        {
            using var buffer = new EngineVertexBuffer<VertexFont>(game.Graphics, "TryWriteFailure", new VertexFont[4], VertexBufferParams.Dynamic);

            //The mocked device context cannot write: its writes fail by default
            var dc = new Mock<IEngineDeviceContext>();

            Assert.IsFalse(buffer.TryWrite(dc.Object, new VertexFont[4]));
        }
        /// <summary>
        /// Write must delegate into TryWrite, reaching the device context
        /// </summary>
        [TestMethod()]
        public void Write_ShouldDelegateIntoDeviceContext()
        {
            using var buffer = new EngineVertexBuffer<VertexFont>(game.Graphics, "WriteDelegation", new VertexFont[4], VertexBufferParams.Dynamic);

            var dc = new Mock<IEngineDeviceContext>();
            dc.Setup(d => d.WriteDiscardBuffer<VertexFont>(It.IsAny<EngineBuffer>(), It.IsAny<VertexFont[]>())).Returns(true);

            buffer.Write(dc.Object, new VertexFont[4]);

            dc.Verify(d => d.WriteDiscardBuffer<VertexFont>(It.IsAny<EngineBuffer>(), It.IsAny<VertexFont[]>()), Times.Once);
        }
        /// <summary>
        /// A successful write into the real immediate context must not throw
        /// </summary>
        [TestMethod()]
        public void TryWriteWithRealImmediateContext_ShouldReturnTrue()
        {
            using var buffer = new EngineVertexBuffer<VertexFont>(game.Graphics, "TryWriteRealContext", new VertexFont[4], VertexBufferParams.Dynamic);

            Assert.IsTrue(buffer.TryWrite(game.Graphics.ImmediateContext, new VertexFont[4]));
        }
    }
}