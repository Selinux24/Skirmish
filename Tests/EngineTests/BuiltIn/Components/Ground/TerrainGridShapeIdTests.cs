using Engine;
using Engine.BuiltIn.Components.Ground;
using Engine.Common;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;

namespace EngineTests.BuiltIn.Components.Ground
{
    /// <summary>
    /// Tests for the terrain grid shape identifier
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class TerrainGridShapeIdTests
    {
        /// <summary>
        /// Builds a shape identifier with the given level of detail and shape
        /// </summary>
        static TerrainGridShapeId CreateId(LevelOfDetail lod, IndexBufferShapes shape)
        {
            return new TerrainGridShapeId() { LevelOfDetail = lod, Shape = shape };
        }

        /// <summary>
        /// Two identifiers with the same level of detail and shape must be equal
        /// </summary>
        [TestMethod()]
        public void EqualityOperators_ShouldCompareLevelOfDetailAndShape()
        {
            // Arrange
            var first = CreateId(LevelOfDetail.High, IndexBufferShapes.Full);
            var second = CreateId(LevelOfDetail.High, IndexBufferShapes.Full);
            var otherLevel = CreateId(LevelOfDetail.Medium, IndexBufferShapes.Full);
            var otherShape = CreateId(LevelOfDetail.High, IndexBufferShapes.SideTop);

            // Assert
            Assert.IsTrue(first == second, "Identifiers with the same content must be equal");
            Assert.IsFalse(first != second, "Identifiers with the same content must not report inequality");
            Assert.IsTrue(first != otherLevel, "Identifiers with different level of detail must be different");
            Assert.IsTrue(first != otherShape, "Identifiers with different shape must be different");
            Assert.IsFalse(first == otherLevel, "Identifiers with different level of detail must not be equal");
            Assert.IsFalse(first == otherShape, "Identifiers with different shape must not be equal");
        }

        /// <summary>
        /// The typed equality must compare both the level of detail and the shape
        /// </summary>
        [TestMethod()]
        public void Equals_ShouldCompareTypedValue()
        {
            // Arrange
            var value = CreateId(LevelOfDetail.Low, IndexBufferShapes.CornerBottomRight);

            // Assert
            Assert.IsTrue(value.Equals(CreateId(LevelOfDetail.Low, IndexBufferShapes.CornerBottomRight)),
                "An identifier with the same content must be equal");
            Assert.IsFalse(value.Equals(CreateId(LevelOfDetail.Minimum, IndexBufferShapes.CornerBottomRight)),
                "An identifier with a different level of detail must not be equal");
            Assert.IsFalse(value.Equals(CreateId(LevelOfDetail.Low, IndexBufferShapes.SideLeft)),
                "An identifier with a different shape must not be equal");
        }

        /// <summary>
        /// The object equality must handle null values and foreign types
        /// </summary>
        [TestMethod()]
        public void EqualsObject_ShouldHandleNullAndForeignTypes()
        {
            // Arrange
            var value = CreateId(LevelOfDetail.High, IndexBufferShapes.Full);

            // Assert
            Assert.IsFalse(value.Equals(null), "A null object must never be equal");
            Assert.IsTrue(value.Equals((object)CreateId(LevelOfDetail.High, IndexBufferShapes.Full)),
                "A boxed identifier with the same content must be equal");
            Assert.IsFalse(value.Equals((object)CreateId(LevelOfDetail.High, IndexBufferShapes.SideTop)),
                "A boxed identifier with different content must not be equal");
            Assert.IsFalse(value.Equals("High.Full"), "A string must not be equal to an identifier");
        }

        /// <summary>
        /// Equal identifiers must share the same hash code
        /// </summary>
        [TestMethod()]
        public void GetHashCode_ShouldBeStableForEqualValues()
        {
            // Arrange
            var first = CreateId(LevelOfDetail.Medium, IndexBufferShapes.SideRight);
            var second = CreateId(LevelOfDetail.Medium, IndexBufferShapes.SideRight);

            // Act
            var firstHash = first.GetHashCode();
            var secondHash = second.GetHashCode();

            // Assert
            Assert.AreEqual(secondHash, firstHash, "Equal identifiers must produce the same hash code");
        }

        /// <summary>
        /// Identifiers must work as unique dictionary keys
        /// </summary>
        [TestMethod()]
        public void Dictionary_ShouldUseIdentifierAsUniqueKey()
        {
            // Arrange
            var map = new Dictionary<TerrainGridShapeId, string>
            {
                [CreateId(LevelOfDetail.High, IndexBufferShapes.Full)] = "high-full",
                [CreateId(LevelOfDetail.High, IndexBufferShapes.SideTop)] = "high-side-top",
                [CreateId(LevelOfDetail.Medium, IndexBufferShapes.Full)] = "medium-full"
            };

            // Assert
            Assert.HasCount(3, map, "Each distinct identifier must be stored once");

            // Retrieving with an equivalent but distinct instance must resolve the stored value
            Assert.AreEqual("high-full", map[CreateId(LevelOfDetail.High, IndexBufferShapes.Full)],
                "An equivalent identifier must retrieve the stored value");
            Assert.AreEqual("high-side-top", map[CreateId(LevelOfDetail.High, IndexBufferShapes.SideTop)],
                "A different shape must retrieve its own value");
            Assert.AreEqual("medium-full", map[CreateId(LevelOfDetail.Medium, IndexBufferShapes.Full)],
                "A different level of detail must retrieve its own value");

            map[CreateId(LevelOfDetail.High, IndexBufferShapes.Full)] = "high-full-updated";
            Assert.HasCount(3, map, "Updating an existing key must not add entries");
            Assert.AreEqual("high-full-updated", map[CreateId(LevelOfDetail.High, IndexBufferShapes.Full)],
                "Updating an existing key must overwrite the stored value");
        }
    }
}