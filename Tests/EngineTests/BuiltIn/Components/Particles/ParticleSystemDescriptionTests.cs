using Engine;
using Engine.BuiltIn.Components.Particles;
using Engine.Content.Persistence;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EngineTests.BuiltIn.Components.Particles
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class ParticleSystemDescriptionTests
    {
        const float Tolerance = 1e-3f;

        /// <summary>
        /// A default description must expose the documented defaults
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldExposeDefaults()
        {
            // Act
            var desc = new ParticleSystemDescription();

            // Assert
            Assert.AreEqual(ParticleTypes.None, desc.ParticleType, "The type must default to none");
            Assert.AreEqual(1, desc.MaxDurationRandomness, Tolerance, "Duration randomness must default to one");
            Assert.AreEqual(ParticleSystemDescription.DefaultGravity, desc.Gravity, "Gravity must default to down");
            Assert.AreEqual(ParticleSystemDescription.DefaultMinColor, desc.MinColor, "Min color must default to black");
            Assert.AreEqual(ParticleSystemDescription.DefaultMaxColor, desc.MaxColor, "Max color must default to white");
            Assert.AreEqual(BlendModes.Alpha, desc.BlendMode, "Blend mode must default to alpha");
        }

        /// <summary>
        /// Each known type must map to its dedicated initializer
        /// </summary>
        [TestMethod()]
        public void Initialize_ByType_ShouldDispatch()
        {
            // Act && Assert
            Assert.AreEqual("Dust", ParticleSystemDescription.Initialize(ParticleTypes.Dust, "p", "t")?.Name, "Dust must initialize");
            Assert.AreEqual("Fire", ParticleSystemDescription.Initialize(ParticleTypes.Fire, "p", "t")?.Name, "Fire must initialize");
            Assert.AreEqual("SmokePlume", ParticleSystemDescription.Initialize(ParticleTypes.SmokePlume, "p", "t")?.Name, "Smoke plume must initialize");
            Assert.AreEqual("ProjectileTrail", ParticleSystemDescription.Initialize(ParticleTypes.ProjectileTrail, "p", "t")?.Name, "Projectile trail must initialize");
            Assert.AreEqual("Explosion", ParticleSystemDescription.Initialize(ParticleTypes.Explosion, "p", "t")?.Name, "Explosion must initialize");
            Assert.AreEqual("SmokeExplosion", ParticleSystemDescription.Initialize(ParticleTypes.ExplosionSmoke, "p", "t")?.Name, "Smoke explosion must initialize");
        }

        /// <summary>
        /// An unknown type must yield no description
        /// </summary>
        [TestMethod()]
        public void Initialize_UnknownType_ShouldReturnNull()
        {
            // Act && Assert
            Assert.IsNull(ParticleSystemDescription.Initialize(ParticleTypes.None, "p", "t"), "An unknown type must return null");
        }

        /// <summary>
        /// A file description must dispatch through its stored type
        /// </summary>
        [TestMethod()]
        public void Initialize_FromFile_ShouldDispatchByType()
        {
            // Arrange
            var file = new ParticleSystemFile { ParticleType = (int)ParticleTypes.Fire, TextureName = "tex" };

            // Act
            var desc = ParticleSystemDescription.Initialize(file, "path");

            // Assert
            Assert.AreEqual("Fire", desc.Name, "The file must dispatch to fire");
            Assert.AreEqual("path", desc.ContentPath, "The content path must carry through");
            Assert.AreEqual("tex", desc.TextureName, "The texture name must carry through");
        }

        /// <summary>
        /// The dust initializer must set its documented values
        /// </summary>
        [TestMethod()]
        public void InitializeDust_ShouldSetValues()
        {
            // Act
            var desc = ParticleSystemDescription.InitializeDust("path", "tex");

            // Assert
            Assert.AreEqual(1, desc.MaxDuration, Tolerance, "Dust duration must be one");
            Assert.AreEqual(new Vector3(0f, -0.35f, 0f), desc.Gravity, "Dust gravity must be set");
            Assert.AreEqual(Color.SandyBrown, desc.MaxColor, "Dust max color must be sandy brown");
            Assert.AreEqual(0.25f, desc.MinStartSize, Tolerance, "Dust min start size must be set");
        }

        /// <summary>
        /// Scaling by one must leave every value untouched
        /// </summary>
        [TestMethod()]
        public void Scale_One_ShouldBeNoOp()
        {
            // Arrange
            var desc = ParticleSystemDescription.InitializeDust("p", "t");

            // Act
            desc.Scale(1f);

            // Assert
            Assert.AreEqual(0.5f, desc.MaxHorizontalVelocity, Tolerance, "A unit scale must not change values");
        }

        /// <summary>
        /// Scaling must multiply velocity, gravity and size ranges
        /// </summary>
        [TestMethod()]
        public void Scale_ShouldMultiplyRanges()
        {
            // Arrange
            var desc = ParticleSystemDescription.InitializeDust("p", "t");
            float originalMax = desc.MaxHorizontalVelocity;
            float originalGravityY = desc.Gravity.Y;
            float originalMinStart = desc.MinStartSize;

            // Act
            desc.Scale(2f);

            // Assert
            Assert.AreEqual(originalMax * 2f, desc.MaxHorizontalVelocity, Tolerance, "Horizontal velocity must double");
            Assert.AreEqual(originalGravityY * 2f, desc.Gravity.Y, Tolerance, "Gravity must double");
            Assert.AreEqual(originalMinStart * 2f, desc.MinStartSize, Tolerance, "Min start size must double");
        }

        /// <summary>
        /// Updating must copy every field from the other description
        /// </summary>
        [TestMethod()]
        public void Update_ShouldCopyAllFields()
        {
            // Arrange
            var source = ParticleSystemDescription.InitializeExplosion("p", "t");
            var target = new ParticleSystemDescription { Name = "target" };

            // Act
            target.Update(source);

            // Assert
            Assert.AreEqual(source.MaxDuration, target.MaxDuration, Tolerance, "Duration must copy");
            Assert.AreEqual(source.Gravity, target.Gravity, "Gravity must copy");
            Assert.AreEqual(source.MaxColor, target.MaxColor, "Max color must copy");
            Assert.AreEqual(source.BlendMode, target.BlendMode, "Blend mode must copy");
            Assert.AreEqual(source.EmitterVelocitySensitivity, target.EmitterVelocitySensitivity, Tolerance, "Sensitivity must copy");
        }
    }
}