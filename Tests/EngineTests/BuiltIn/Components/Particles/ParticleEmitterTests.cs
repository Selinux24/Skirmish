using Engine;
using Engine.BuiltIn.Components.Particles;
using Engine.Content.Persistence;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;

namespace EngineTests.BuiltIn.Components.Particles
{
    /// <summary>
    /// Tests for the particle emitter
    /// </summary>
    /// <remarks>
    /// The emitter is pure logic, so the tests cover the constructor mappings, the
    /// activity and drawable flags, the update accumulation, the bounding box
    /// translation and merging, the culling contract, the velocity calculation and
    /// the concurrent particle math.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class ParticleEmitterTests
    {
        static Mock<IGameTime> GameTime(float elapsedSeconds)
        {
            var mock = new Mock<IGameTime>();
            mock.SetupGet(t => t.ElapsedSeconds).Returns(elapsedSeconds);
            return mock;
        }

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

        /// <summary>
        /// The default constructor must expose the documented defaults
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldExposeDefaults()
        {
            // Act
            var emitter = new ParticleEmitter();

            // Assert
            Assert.IsNull(emitter.Name, "The name must default to null");
            Assert.AreEqual(Vector3.Zero, emitter.Position, "The position must default to zero");
            Assert.AreEqual(Vector3.Up, emitter.Velocity, "The velocity must default to up");
            Assert.AreEqual(1f, emitter.Scale, "The scale must default to one");
            Assert.AreEqual(1f, emitter.EmissionRate, "The emission rate must default to one");
            Assert.AreEqual(0f, emitter.Duration, "The duration must default to zero");
            Assert.IsFalse(emitter.InfiniteDuration, "The duration must not be infinite by default");
            Assert.AreEqual(100f, emitter.MaximumDistance, "The maximum distance must default to one hundred");
            Assert.AreEqual(0f, emitter.Distance, "The distance must default to zero");
            Assert.IsTrue(emitter.Visible, "The emitter must start visible");
            Assert.IsFalse(emitter.Culled, "The emitter must start unculled");
            Assert.AreEqual(0f, emitter.TotalTime, "The total time must start at zero");
            Assert.AreEqual(0f, emitter.ElapsedTime, "The elapsed time must start at zero");
        }

        /// <summary>
        /// The description constructor must copy every value
        /// </summary>
        [TestMethod()]
        public void DescriptionConstructor_ShouldCopyTheDescriptionValues()
        {
            // Arrange
            var description = new ParticleEmitterDescription
            {
                Name = "smoke",
                Position = new Vector3(1f, 2f, 3f),
                Velocity = new Vector3(4f, 5f, 6f),
                Scale = 2.5f,
                EmissionRate = 3.5f,
                Duration = 4.5f,
                InfiniteDuration = true,
                MaximumDistance = 50f,
                Distance = 10f,
            };

            // Act
            var emitter = new ParticleEmitter(description);

            // Assert
            Assert.IsNull(emitter.Name, "The name is not copied by the constructor");
            Assert.AreEqual(description.Position, emitter.Position, "The position must round trip");
            Assert.AreEqual(description.Velocity, emitter.Velocity, "The velocity must round trip");
            Assert.AreEqual(2.5f, emitter.Scale, "The scale must round trip");
            Assert.AreEqual(3.5f, emitter.EmissionRate, "The emission rate must round trip");
            Assert.AreEqual(4.5f, emitter.Duration, "The duration must round trip");
            Assert.IsTrue(emitter.InfiniteDuration, "The infinite duration flag must round trip");
            Assert.AreEqual(50f, emitter.MaximumDistance, "The maximum distance must round trip");
            Assert.AreEqual(10f, emitter.Distance, "The distance must round trip");
        }

        /// <summary>
        /// The file constructor must copy every value
        /// </summary>
        [TestMethod()]
        public void FileConstructor_ShouldCopyTheFileValues()
        {
            // Arrange
            var file = new ParticleEmitterFile
            {
                Name = "fire",
                Position = new Vector3(7f, 8f, 9f),
                Velocity = new Vector3(10f, 11f, 12f),
                Scale = 1.5f,
                EmissionRate = 2.5f,
                Duration = 3.5f,
                InfiniteDuration = true,
                MaximumDistance = 40f,
                Distance = 5f,
            };

            // Act
            var emitter = new ParticleEmitter(file);

            // Assert
            Assert.IsNull(emitter.Name, "The name is not copied by the constructor");
            Assert.AreEqual(file.Position, emitter.Position, "The position must round trip");
            Assert.AreEqual(file.Velocity, emitter.Velocity, "The velocity must round trip");
            Assert.AreEqual(1.5f, emitter.Scale, "The scale must round trip");
            Assert.AreEqual(2.5f, emitter.EmissionRate, "The emission rate must round trip");
            Assert.AreEqual(3.5f, emitter.Duration, "The duration must round trip");
            Assert.IsTrue(emitter.InfiniteDuration, "The infinite duration flag must round trip");
            Assert.AreEqual(40f, emitter.MaximumDistance, "The maximum distance must round trip");
            Assert.AreEqual(5f, emitter.Distance, "The distance must round trip");
        }

        /// <summary>
        /// The active flag must depend on the duration and the infinite flag
        /// </summary>
        [TestMethod()]
        public void Active_ShouldDependOnDurationAndInfiniteFlag()
        {
            // Arrange
            var emitter = new ParticleEmitter { Duration = 0f, InfiniteDuration = false };

            // Act && Assert
            Assert.IsFalse(emitter.Active, "A zero finite duration must be inactive");

            emitter.Duration = 1f;
            Assert.IsTrue(emitter.Active, "A positive finite duration must be active");

            emitter = new ParticleEmitter { Duration = 0f, InfiniteDuration = true };
            Assert.IsTrue(emitter.Active, "An infinite duration must stay active");
        }

        /// <summary>
        /// The drawable flag must combine visibility, culling and distance
        /// </summary>
        [TestMethod()]
        public void IsDrawable_ShouldCombineVisibilityCullingAndDistance()
        {
            // Arrange
            var emitter = new ParticleEmitter { Visible = true, Culled = false, Distance = 50f, MaximumDistance = 100f };

            // Act && Assert
            Assert.IsTrue(emitter.IsDrawable, "A close visible emitter must be drawable");

            emitter.Culled = true;
            Assert.IsFalse(emitter.IsDrawable, "A culled emitter must not be drawable");

            emitter = new ParticleEmitter { Visible = false, Culled = false, Distance = 0f, MaximumDistance = 100f };
            Assert.IsFalse(emitter.IsDrawable, "An invisible emitter must not be drawable");

            emitter = new ParticleEmitter { Visible = true, Culled = false, Distance = 150f, MaximumDistance = 100f };
            Assert.IsFalse(emitter.IsDrawable, "A too far emitter must not be drawable");
        }

        /// <summary>
        /// The update must accumulate time, decrease the duration and track the distance
        /// </summary>
        [TestMethod()]
        public void Update_ShouldAccumulateTimeAndDistance()
        {
            // Arrange
            var emitter = new ParticleEmitter
            {
                Position = new Vector3(0f, 0f, 0f),
                Duration = 2f,
                InfiniteDuration = false,
            };

            // Act
            emitter.Update(GameTime(0.5f).Object, new Vector3(0f, 0f, 3f));

            // Assert
            Assert.AreEqual(0.5f, emitter.ElapsedTime, "The elapsed time must hold the last frame");
            Assert.AreEqual(0.5f, emitter.TotalTime, "The total time must accumulate the elapsed time");
            Assert.AreEqual(1.5f, emitter.Duration, "A finite duration must decrease with the elapsed time");
            Assert.AreEqual(3f, emitter.Distance, "The distance must follow the point of view");
        }

        /// <summary>
        /// An infinite duration must not decrease on update
        /// </summary>
        [TestMethod()]
        public void Update_ShouldKeepTheDurationInfinite()
        {
            // Arrange
            var emitter = new ParticleEmitter
            {
                Position = Vector3.Zero,
                Duration = 5f,
                InfiniteDuration = true,
            };

            // Act
            emitter.Update(GameTime(1f).Object, Vector3.Zero);

            // Assert
            Assert.AreEqual(5f, emitter.Duration, "An infinite duration must stay untouched");
            Assert.AreEqual(1f, emitter.TotalTime, "The total time must still accumulate");
        }

        /// <summary>
        /// The bounding box getter must translate the original box by the position
        /// </summary>
        [TestMethod()]
        public void GetBoundingBox_ShouldTranslateByPosition()
        {
            // Arrange
            var emitter = new ParticleEmitter();
            emitter.SetBoundingBox(new BoundingBox(new Vector3(-1f, -1f, -1f), new Vector3(1f, 1f, 1f)));
            emitter.Position = new Vector3(5f, 0f, 0f);

            // Act
            var bbox = emitter.GetBoundingBox();

            // Assert
            Assert.AreEqual(new Vector3(4f, -1f, -1f), bbox.Minimum, "The minimum must translate by the position");
            Assert.AreEqual(new Vector3(6f, 1f, 1f), bbox.Maximum, "The maximum must translate by the position");
        }

        /// <summary>
        /// Setting a new bounding box must reset the merged box
        /// </summary>
        [TestMethod()]
        public void SetBoundingBox_ShouldResetTheMergedBox()
        {
            // Arrange
            var emitter = new ParticleEmitter();
            emitter.SetBoundingBox(new BoundingBox(new Vector3(-1f, -1f, -1f), new Vector3(1f, 1f, 1f)));
            emitter.Position = new Vector3(5f, 0f, 0f);
            emitter.Update(GameTime(0.1f).Object, Vector3.Zero);

            // Act
            emitter.SetBoundingBox(new BoundingBox(new Vector3(-2f, -2f, -2f), new Vector3(0f, 0f, 0f)));

            // Assert
            Assert.AreEqual(new Vector3(3f, -2f, -2f), emitter.GetBoundingBox().Minimum, "The reset must drop the previous translation");
            Assert.AreEqual(new Vector3(5f, 0f, 0f), emitter.GetBoundingBox().Maximum, "The reset must drop the previous translation");
        }

        /// <summary>
        /// The update must merge the bounding boxes grown by position changes
        /// </summary>
        [TestMethod()]
        public void UpdateBoundingBox_ShouldMergeAcrossPositionChanges()
        {
            // Arrange
            var emitter = new ParticleEmitter();
            emitter.SetBoundingBox(new BoundingBox(new Vector3(-1f, -1f, -1f), new Vector3(1f, 1f, 1f)));
            emitter.Position = new Vector3(-5f, 0f, 0f);

            // Act
            emitter.Update(GameTime(0.1f).Object, Vector3.Zero);
            emitter.Position = new Vector3(5f, 0f, 0f);
            emitter.Update(GameTime(0.1f).Object, Vector3.Zero);

            // Assert
            Assert.AreEqual(new Vector3(-6f, -1f, -1f), emitter.GetBoundingBox().Minimum, "The merged box must keep the first translation");
            Assert.AreEqual(new Vector3(6f, 1f, 1f), emitter.GetBoundingBox().Maximum, "The merged box must keep the second translation");
        }

        /// <summary>
        /// The culling contract must report the containment and the squared distance
        /// </summary>
        [TestMethod()]
        public void Cull_ShouldReportContainmentAndDistance()
        {
            // Arrange
            var emitter = new ParticleEmitter { Position = Vector3.Zero };
            emitter.SetBoundingBox(new BoundingBox(new Vector3(-1f, -1f, -1f), new Vector3(1f, 1f, 1f)));

            // Act
            bool inside = emitter.Cull(0, new BoxVolume(ContainmentType.Contains) { Position = new Vector3(0f, 0f, 5f) }, out float distanceInside);
            bool outside = emitter.Cull(0, new BoxVolume(ContainmentType.Disjoint), out float distanceOutside);

            // Assert
            Assert.IsFalse(inside, "A contained emitter must not be culled");
            Assert.AreEqual(25f, distanceInside, "The distance must be the squared distance to the volume");
            Assert.IsTrue(outside, "A disjoint emitter must be culled");
            Assert.AreEqual(float.MaxValue, distanceOutside, "A culled emitter must report the max distance");
            Assert.IsTrue(emitter.Culled, "The culled flag must reflect the last culling");
        }

        /// <summary>
        /// The initial velocity must combine the emitter velocity with the system parameters
        /// </summary>
        [TestMethod()]
        public void CalcInitialVelocity_ShouldCombineEmitterAndParameters()
        {
            // Arrange
            var emitter = new ParticleEmitter
            {
                Velocity = new Vector3(0f, 1f, 0f),
            };
            var parameters = new ParticleSystemParams(Description());

            // Act
            var velocity = emitter.CalcInitialVelocity(parameters, 1f, 1f, 0f);

            // Assert
            //Horizontal variance one picks the maximum horizontal velocity along the zero angle and
            //the vertical variance one picks the maximum vertical velocity on top of the scaled base
            Assert.AreEqual(new Vector3(2f, 3.5f, 0f), velocity, "The velocity must combine the base with the parameter extremes");
        }

        /// <summary>
        /// The maximum concurrent particles must scale with the duration and the emission rate
        /// </summary>
        [TestMethod()]
        public void GetMaximumConcurrentParticles_ShouldScaleWithDurationAndRate()
        {
            // Arrange
            var emitter = new ParticleEmitter { EmissionRate = 1f };

            // Act && Assert
            Assert.AreEqual(2u, emitter.GetMaximumConcurrentParticles(2f), "An exact duration must return the exact count");
            Assert.AreEqual(3u, emitter.GetMaximumConcurrentParticles(2.5f), "A fractional count must round up to the next particle");

            emitter.EmissionRate = 2f;
            Assert.AreEqual(1u, emitter.GetMaximumConcurrentParticles(1f), "A doubled rate must halve the count");
        }

        /// <summary>
        /// The bounds update must grow the box around the emitter trajectory
        /// </summary>
        [TestMethod()]
        public void UpdateBounds_ShouldGrowTheBoxAroundTheTrajectory()
        {
            // Arrange
            var emitter = new ParticleEmitter
            {
                Position = Vector3.Zero,
                Velocity = new Vector3(0f, 1f, 0f),
            };

            // Act
            emitter.UpdateBounds(new ParticleSystemParams(Description()));

            // Assert
            var bbox = emitter.GetBoundingBox();
            Assert.IsGreaterThan(0f, bbox.Maximum.Y, "The box must reach the initial particle sphere");
            Assert.IsLessThan(0f, bbox.Minimum.Y, "The box must reach the gravity pulled particles");
        }
    }

    /// <summary>
    /// Deterministic culling volume for bounding box culling tests
    /// </summary>
    sealed class BoxVolume(ContainmentType containment) : ICullingVolume
    {
        public Vector3 Position { get; set; } = Vector3.Zero;
        public ContainmentType Containment { get; } = containment;

        public ContainmentType Contains(in BoundingBox bbox) => Containment;
        public ContainmentType Contains(BoundingBox bbox) => Containment;
        public ContainmentType Contains(in BoundingSphere sphere) => throw new NotSupportedException();
        public ContainmentType Contains(BoundingSphere sphere) => throw new NotSupportedException();
        public ContainmentType Contains(in BoundingFrustum frustum) => throw new NotSupportedException();
        public ContainmentType Contains(BoundingFrustum frustum) => throw new NotSupportedException();
        public ContainmentType Contains(Triangle[] mesh) => throw new NotSupportedException();
        public ContainmentType Contains(in IntersectionVolumeSphere sphere) => throw new NotSupportedException();
        public ContainmentType Contains(IntersectionVolumeSphere sphere) => throw new NotSupportedException();
        public ContainmentType Contains(in IntersectionVolumeAxisAlignedBox bbox) => throw new NotSupportedException();
        public ContainmentType Contains(IntersectionVolumeAxisAlignedBox bbox) => throw new NotSupportedException();
        public ContainmentType Contains(in IntersectionVolumeFrustum frustum) => throw new NotSupportedException();
        public ContainmentType Contains(IntersectionVolumeFrustum frustum) => throw new NotSupportedException();
        public ContainmentType Contains(in IntersectionVolumeMesh mesh) => throw new NotSupportedException();
        public ContainmentType Contains(IntersectionVolumeMesh mesh) => throw new NotSupportedException();
    }
}