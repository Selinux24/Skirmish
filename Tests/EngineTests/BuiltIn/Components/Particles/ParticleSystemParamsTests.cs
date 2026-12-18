using Engine;
using Engine.BuiltIn.Components.Particles;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EngineTests.BuiltIn.Components.Particles
{
    /// <summary>
    /// Tests for the particle system dynamic parameters
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class ParticleSystemParamsTests
    {
        /// <summary>
        /// Builds a description holding distinctive values for every parameter
        /// </summary>
        static ParticleSystemDescription Description() => new()
        {
            MaxDuration = 5f,
            MaxDurationRandomness = 0.5f,
            MinHorizontalVelocity = -2f,
            MaxHorizontalVelocity = 2f,
            MinVerticalVelocity = -3f,
            MaxVerticalVelocity = 3f,
            MinRotateSpeed = -1f,
            MaxRotateSpeed = 1f,
            MinStartSize = 0.25f,
            MaxStartSize = 0.75f,
            MinEndSize = 0.5f,
            MaxEndSize = 1.5f,
            Gravity = new Vector3(0f, -9.8f, 0f),
            EndVelocity = 4f,
            MinColor = new Color4(0f, 0f, 0f, 0f),
            MaxColor = new Color4(1f, 1f, 1f, 1f),
            BlendMode = BlendModes.Additive,
            EmitterVelocitySensitivity = 0.5f,
        };

        static void AssertVec(Vector2 expected, Vector2 actual, string message)
        {
            Assert.AreEqual(expected.X, actual.X, 0.0001f, message);
            Assert.AreEqual(expected.Y, actual.Y, 0.0001f, message);
        }

        /// <summary>
        /// A new set of parameters must copy every value from the description
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldCopyTheDescriptionValues()
        {
            // Arrange && Act
            var p = new ParticleSystemParams(Description());

            // Assert
            Assert.AreEqual(5f, p.MaxDuration, 0.0001f, "The max duration must be copied");
            Assert.AreEqual(0.5f, p.MaxDurationRandomness, 0.0001f, "The duration randomness must be copied");
            Assert.AreEqual(4f, p.EndVelocity, 0.0001f, "The end velocity must be copied");
            Assert.AreEqual(new Vector3(0f, -9.8f, 0f), p.Gravity, "The gravity must be copied");
            Assert.AreEqual(BlendModes.Additive, p.BlendMode, "The blend mode must be copied");
            Assert.AreEqual(0.5f, p.EmitterVelocitySensitivity, 0.0001f, "The emitter velocity sensitivity must be copied");
            Assert.AreEqual(new Color4(0f, 0f, 0f, 0f), p.MinColor, "The min color must be copied");
            Assert.AreEqual(new Color4(1f, 1f, 1f, 1f), p.MaxColor, "The max color must be copied");
        }

        /// <summary>
        /// Every range setter must keep its bound vector in sync
        /// </summary>
        [TestMethod()]
        public void RangeSetters_ShouldKeepTheBoundVectorsInSync()
        {
            // Arrange && Act
            var p = new ParticleSystemParams
            {
                MinHorizontalVelocity = -2f,
                MaxHorizontalVelocity = 2f,
                MinVerticalVelocity = -3f,
                MaxVerticalVelocity = 3f,
                MinRotateSpeed = -1f,
                MaxRotateSpeed = 1f,
                MinStartSize = 0.25f,
                MaxStartSize = 0.75f,
                MinEndSize = 0.5f,
                MaxEndSize = 1.5f
            };

            // Assert
            AssertVec(new Vector2(-2f, 2f), p.HorizontalVelocity, "The horizontal bounds must build the velocity vector");
            AssertVec(new Vector2(-3f, 3f), p.VerticalVelocity, "The vertical bounds must build the velocity vector");
            AssertVec(new Vector2(-1f, 1f), p.RotateSpeed, "The rotation bounds must build the rotation vector");
            AssertVec(new Vector2(0.25f, 0.75f), p.StartSize, "The start bounds must build the size vector");
            AssertVec(new Vector2(0.5f, 1.5f), p.EndSize, "The end bounds must build the size vector");
        }

        /// <summary>
        /// Setting a single bound of a range must update the vector with the other bound
        /// </summary>
        [TestMethod()]
        public void RangeSetters_ShouldCombineWithTheOtherBound()
        {
            // Arrange
            var p = new ParticleSystemParams
            {
                MaxStartSize = 2f,

                // Act
                MinStartSize = 0.5f
            };

            // Assert
            AssertVec(new Vector2(0.5f, 2f), p.StartSize, "The min bound must keep the max bound already set");
            Assert.AreEqual(0.5f, p.MinStartSize, 0.0001f, "The min bound must be readable");
        }

        /// <summary>
        /// Scaling by one must not change the parameters
        /// </summary>
        [TestMethod()]
        public void Multiply_ByOne_ShouldNotChangeTheParameters()
        {
            // Arrange
            var p = new ParticleSystemParams(Description());

            // Act
            var scaled = p * 1f;

            // Assert
            Assert.AreEqual(5f, scaled.MaxDuration, 0.0001f, "The max duration must be untouched");
            AssertVec(new Vector2(-2f, 2f), scaled.HorizontalVelocity, "The horizontal velocity must be untouched");
            AssertVec(new Vector2(-3f, 3f), scaled.VerticalVelocity, "The vertical velocity must be untouched");
            AssertVec(new Vector2(0.25f, 0.75f), scaled.StartSize, "The start size must be untouched");
            AssertVec(new Vector2(0.5f, 1.5f), scaled.EndSize, "The end size must be untouched");
            AssertVec(new Vector2(-1f, 1f), scaled.RotateSpeed, "The rotation speed must be untouched");
            Assert.AreEqual(4f, scaled.EndVelocity, 0.0001f, "The end velocity must be untouched");
            Assert.AreEqual(new Vector3(0f, -9.8f, 0f), scaled.Gravity, "The gravity must be untouched");
        }

        /// <summary>
        /// Scaling must apply to every scaled parameter, keeping the rest untouched
        /// </summary>
        [TestMethod()]
        public void Multiply_ShouldScaleOnlyTheScaledParameters()
        {
            // Arrange
            var p = new ParticleSystemParams(Description());

            // Act
            var scaled = p * 2f;

            // Assert
            AssertVec(new Vector2(-4f, 4f), scaled.HorizontalVelocity, "The horizontal velocity must be scaled");
            AssertVec(new Vector2(-6f, 6f), scaled.VerticalVelocity, "The vertical velocity must be scaled");
            AssertVec(new Vector2(-1f, 1f), scaled.RotateSpeed, "The rotation speed must not be scaled");
            AssertVec(new Vector2(0.5f, 1.5f), scaled.StartSize, "The start size must be scaled");
            AssertVec(new Vector2(1f, 3f), scaled.EndSize, "The end size must be scaled");
            Assert.AreEqual(8f, scaled.EndVelocity, 0.0001f, "The end velocity must be scaled");
            Assert.AreEqual(new Vector3(0f, -19.6f, 0f), scaled.Gravity, "The gravity must be scaled");
            Assert.AreEqual(5f, scaled.MaxDuration, 0.0001f, "The max duration must not be scaled");
            Assert.AreEqual(0.5f, scaled.EmitterVelocitySensitivity, 0.0001f, "The sensitivity must not be scaled");
            Assert.AreEqual(BlendModes.Additive, scaled.BlendMode, "The blend mode must not be scaled");
        }

        /// <summary>
        /// The scale method must apply the same scaling in place
        /// </summary>
        [TestMethod()]
        public void Scale_ShouldMatchTheOperator()
        {
            // Arrange
            var p = new ParticleSystemParams(Description());
            var expected = p * 3f;

            // Act
            p.Scale(3f);

            // Assert
            AssertVec(expected.HorizontalVelocity, p.HorizontalVelocity, "The horizontal velocity must match the operator");
            AssertVec(expected.StartSize, p.StartSize, "The start size must match the operator");
            Assert.AreEqual(expected.EndVelocity, p.EndVelocity, 0.0001f, "The end velocity must match the operator");
            Assert.AreEqual(expected.MaxDuration, p.MaxDuration, 0.0001f, "The max duration must match the operator");
        }
    }
}