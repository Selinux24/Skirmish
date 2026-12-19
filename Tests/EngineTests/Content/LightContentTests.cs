using Engine.Content;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace EngineTests.Content
{
    /// <summary>
    /// Tests for <see cref="LightContent"/>.
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class LightContentTests
    {
        /// <summary>
        /// A new light content must expose neutral defaults
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldExposeDefaults()
        {
            // Arrange && Act
            var light = new LightContent();

            // Assert
            Assert.AreEqual(LightContentTypes.Unknown, light.LightType);
            Assert.AreEqual(Vector3.Zero, light.Position);
            Assert.AreEqual(Quaternion.Identity, light.Rotation);
            Assert.AreEqual(Vector3.One, light.Scale);
            Assert.AreEqual(Color3.White, light.Color);
        }

        /// <summary>
        /// Setting a transform must decompose into position, rotation and scale
        /// </summary>
        [TestMethod()]
        public void Transform_ShouldDecomposeIntoParts()
        {
            // Arrange
            var light = new LightContent();
            var rotation = Quaternion.RotationAxis(Vector3.Up, MathUtils.DegreesToRadians(90f));

            // Act
            light.Transform = Matrix4x4.Transformation(new Vector3(1f, 2f, 3f), rotation, Vector3.One * 2f);

            // Assert
            Assert.AreEqual(new Vector3(1f, 2f, 3f), light.Position);
            Assert.AreEqual(2f, light.Scale.X, 0.0001f);
            Assert.AreEqual(rotation, light.Rotation);
        }

        /// <summary>
        /// Getting the transform must rebuild it from the parts
        /// </summary>
        [TestMethod()]
        public void Transform_ShouldRebuildFromParts()
        {
            // Arrange
            var light = new LightContent
            {
                Transform = Matrix4x4.Transformation(new Vector3(4f, 5f, 6f), Quaternion.Identity, Vector3.One * 3f)
            };

            // Act
            var transform = light.Transform;

            // Assert
            Assert.AreEqual(new Vector3(4f, 5f, 6f), transform.TranslationVector);
            Assert.AreEqual(3f, transform.ScaleVector.X, 0.0001f);
        }

        /// <summary>
        /// A spot light must derive its radius and intensity from the attenuations
        /// </summary>
        [TestMethod()]
        public void CreateSpotLight_ShouldDeriveRadiusAndIntensity()
        {
            // Arrange
            var light = new LightContent
            {
                Name = "spot",
                Color = new Color3(0.2f, 0.4f, 0.6f),
                ConstantAttenuation = 2f,
                QuadraticAttenuation = 8f,
                FallOffAngle = 45f,
                Transform = Matrix4x4.Transformation(new Vector3(1f, 2f, 3f), Quaternion.Identity, Vector3.One)
            };

            // Act
            var spot = light.CreateSpotLight();

            // Assert
            float expectedRadius = MathF.Sqrt(1f / (8f * 0.5f));
            Assert.AreEqual(expectedRadius, spot.Radius);
            Assert.AreEqual(2f * expectedRadius, spot.Intensity);
            Assert.AreEqual(new Vector3(1f, 2f, 3f), spot.Position);
            Assert.AreEqual(45f, spot.FallOffAngle);
            Assert.AreEqual(Vector3.Up, spot.Direction, "Without rotation the spot must point up");
            Assert.AreEqual(light.Color, spot.DiffuseColor);
        }

        /// <summary>
        /// A rotated light content must rotate the spot direction
        /// </summary>
        [TestMethod()]
        public void CreateSpotLight_Rotated_ShouldRotateTheDirection()
        {
            // Arrange
            var light = new LightContent
            {
                QuadraticAttenuation = 2f,
                Transform = Matrix4x4.Transformation(Vector3.Zero, Quaternion.RotationAxis(Vector3.Right, MathUtils.DegreesToRadians(90f)), Vector3.One)
            };

            // Act
            var spot = light.CreateSpotLight();

            // Assert
            Assert.AreNotEqual(Vector3.Up, spot.Direction, "The rotation must change the direction");
        }

        /// <summary>
        /// A point light must derive its radius and intensity from the attenuations
        /// </summary>
        [TestMethod()]
        public void CreatePointLight_ShouldDeriveRadiusAndIntensity()
        {
            // Arrange
            var light = new LightContent
            {
                Name = "point",
                ConstantAttenuation = 3f,
                QuadraticAttenuation = 2f,
            };

            // Act
            var point = light.CreatePointLight();

            // Assert
            float expectedRadius = MathF.Sqrt(1f / (2f * 0.5f));
            Assert.AreEqual(expectedRadius, point.Radius);
            Assert.AreEqual(3f * expectedRadius, point.Intensity);
            Assert.AreEqual(light.Color, point.DiffuseColor);
        }
    }
}