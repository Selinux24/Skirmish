using Engine.Mathematics;
using Engine.Physics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PhysicsTests
{
    /// <summary>
    /// Tests for the <see cref="FixedEndPoint"/> class.
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    public class FixedEndPointTests
    {
        [TestMethod()]
        public void FixedEndPoint_Constructor_SetsPositionWorld()
        {
            var position = new Vector3(1f, 2f, 3f);

            var endPoint = new FixedEndPoint(position);

            Assert.AreEqual(position, endPoint.PositionWorld);
        }

        [TestMethod()]
        public void FixedEndPoint_Body_IsAlwaysNull()
        {
            var endPoint = new FixedEndPoint(Vector3.Zero);

            Assert.IsNull(endPoint.Body);
        }

        [TestMethod()]
        public void FixedEndPoint_BodyPosition_MirrorsPositionWorld()
        {
            var position = new Vector3(4f, 5f, 6f);

            var endPoint = new FixedEndPoint(position);

            // A fixed point has no body, so the body position is the world anchor position
            Assert.AreEqual(position, endPoint.BodyPosition);
        }

        [TestMethod()]
        public void FixedEndPoint_PositionLocal_MirrorsPositionWorld()
        {
            var position = new Vector3(-1f, 0f, 1f);

            var endPoint = new FixedEndPoint(position);

            // Without a body there is no local frame, so the local position is the world position
            Assert.AreEqual(position, endPoint.PositionLocal);
        }

        [TestMethod()]
        public void FixedEndPoint_PositionWorld_Setter_UpdatesMirroredProperties()
        {
            var endPoint = new FixedEndPoint(new Vector3(1f, 1f, 1f));

            var newPosition = new Vector3(7f, 8f, 9f);
            endPoint.PositionWorld = newPosition;

            Assert.AreEqual(newPosition, endPoint.PositionWorld);
            Assert.AreEqual(newPosition, endPoint.BodyPosition);
            Assert.AreEqual(newPosition, endPoint.PositionLocal);
        }

        [TestMethod()]
        public void FixedEndPoint_ImplementsIContactEndPoint_CanBeUsedAsContract()
        {
            var position = new Vector3(2f, 3f, 4f);

            var endPoint = new FixedEndPoint(position);

            Assert.IsNull(endPoint.Body);
            Assert.AreEqual(position, endPoint.PositionWorld);
            Assert.AreEqual(position, endPoint.BodyPosition);
            Assert.AreEqual(position, endPoint.PositionLocal);
        }
    }
}