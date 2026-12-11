using Engine.Mathematics;
using Engine.Physics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PhysicsTests
{
    /// <summary>
    /// Tests for the <see cref="Explosion"/> class.
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    public class ExplosionTests
    {
        private const float Tolerance = 1e-3f;

        /// <summary>
        /// Gets a valid description with known values used across the tests:
        /// implosion radii 1..3, duration 0.2, force 100; shockwave speed 50, thickness 2,
        /// overtaken attenuation 0.5, peak force 2000, concussion duration 0.5.
        /// </summary>
        private static ExplosionDescription ValidDescription() => ExplosionDescription.CreateExplosion();

        private static RigidBody CreateBodyAt(Vector3 position)
        {
            return new RigidBody(new RigidBodyState
            {
                Mass = 1f,
                InitialTransform = Matrix4x4.Translation(position),
            });
        }

        /// <summary>
        /// Applies the explosion force to the body and extracts the applied force.
        /// With unit mass, Integrate(0) leaves velocity untouched and sets
        /// LastFrameAcceleration = gravity + force, so the force is isolated by removing gravity.
        /// </summary>
        private static Vector3 MeasureForce(Explosion explosion, RigidBody body)
        {
            explosion.ApplyForce(body);
            body.Integrate(0f);
            return body.LastFrameAcceleration - Constants.GravityForce;
        }

        private static void AssertForce(Vector3 expected, Vector3 actual)
        {
            Assert.AreEqual(expected.X, actual.X, Tolerance, $"X component. Expected {expected}");
            Assert.AreEqual(expected.Y, actual.Y, Tolerance, $"Y component. Expected {actual}");
            Assert.AreEqual(expected.Z, actual.Z, Tolerance, $"Z component. Expected {expected}");
        }

        private static void AssertNoForce(Explosion explosion, RigidBody body)
        {
            AssertForce(Vector3.Zero, MeasureForce(explosion, body));
        }

        #region Description

        [TestMethod()]
        public void ExplosionDescription_CreateExplosion_HasExpectedDefaults()
        {
            var description = ExplosionDescription.CreateExplosion();

            Assert.AreEqual(1f, description.ImplosionMinRadius);
            Assert.AreEqual(3f, description.ImplosionMaxRadius);
            Assert.AreEqual(0.2f, description.ImplosionDuration);
            Assert.AreEqual(100f, description.ImplosionForce);
            Assert.AreEqual(50f, description.ShockwaveSpeed);
            Assert.AreEqual(2f, description.ShockwaveThickness);
            Assert.AreEqual(0.5f, description.ShockwaveOvertakenAttenuation);
            Assert.AreEqual(2000f, description.PeakConcussionForce);
            Assert.AreEqual(0.5f, description.ConcussionDuration);
        }

        [TestMethod()]
        public void ExplosionDescription_CreateBigExplosion_HasExpectedValues()
        {
            var big = ExplosionDescription.CreateBigExplosion();

            Assert.AreEqual(5f, big.ImplosionMinRadius);
            Assert.AreEqual(300f, big.ImplosionMaxRadius);
            Assert.AreEqual(2f, big.ImplosionDuration);
            Assert.AreEqual(10000f, big.ImplosionForce);
            Assert.AreEqual(50f, big.ShockwaveSpeed);
            Assert.AreEqual(5f, big.ShockwaveThickness);
            Assert.AreEqual(0.5f, big.ShockwaveOvertakenAttenuation);
            Assert.AreEqual(100000f, big.PeakConcussionForce);
            Assert.AreEqual(1f, big.ConcussionDuration);
        }

        [TestMethod()]
        public void ExplosionDescription_CreateBigExplosion_IsConstructible()
        {
            // The constructor validates the description: if it doesn't throw, the factory values are valid
            var explosion = new Explosion(Vector3.Zero, ExplosionDescription.CreateBigExplosion());

            Assert.IsTrue(explosion.IsActive);
        }

        #endregion

        #region Constructor

        [TestMethod()]
        public void Explosion_Constructor_ValidDescription_SetsPropertiesFromDescription()
        {
            var position = new Vector3(1f, 2f, 3f);
            var explosion = new Explosion(position, ValidDescription());

            Assert.AreEqual(position, explosion.Position);
            Assert.AreEqual(1f, explosion.ImplosionMinRadius);
            Assert.AreEqual(3f, explosion.ImplosionMaxRadius);
            Assert.AreEqual(0.2f, explosion.ImplosionDuration);
            Assert.AreEqual(100f, explosion.ImplosionForce);
            Assert.AreEqual(50f, explosion.ShockwaveSpeed);
            Assert.AreEqual(2f, explosion.ShockwaveThickness);
            Assert.AreEqual(0.5f, explosion.ShockwaveOvertakenAttenuation);
            Assert.AreEqual(2000f, explosion.PeakConcussionForce);
            Assert.AreEqual(0.5f, explosion.ConcussionDuration);
        }

        [TestMethod()]
        public void Explosion_Constructor_InitializesInactiveState()
        {
            var explosion = new Explosion(Vector3.Zero, ValidDescription());

            Assert.AreEqual(0f, explosion.TotalElapsedTime);
            Assert.AreEqual(ExplosionPhases.None, explosion.CurrentPhase);
            Assert.IsTrue(explosion.IsActive);
        }

        [TestMethod()]
        public void Explosion_ComputedProperties_AreDerivedFromDescription()
        {
            var explosion = new Explosion(Vector3.Zero, ValidDescription());

            // MaximumDistance = (Speed * ConcussionDuration) + Thickness = (50 * 0.5) + 2
            Assert.AreEqual(27f, explosion.MaximumDistance);
            // TotalDuration = ImplosionDuration + ConcussionDuration = 0.2 + 0.5
            Assert.AreEqual(0.7f, explosion.TotalDuration);
            // ImplosionArea = MaxRadius - MinRadius = 3 - 1
            Assert.AreEqual(2f, explosion.ImplosionArea);
        }

        [TestMethod()]
        public void Explosion_Constructor_RadiiNotPositive_Throws()
        {
            var zeroArea = ValidDescription();
            zeroArea.ImplosionMinRadius = 2f;
            zeroArea.ImplosionMaxRadius = 2f;
            Assert.Throws<ArgumentOutOfRangeException>(() => new Explosion(Vector3.Zero, zeroArea));

            var invertedRadii = ValidDescription();
            invertedRadii.ImplosionMinRadius = 3f;
            invertedRadii.ImplosionMaxRadius = 1f;
            Assert.Throws<ArgumentOutOfRangeException>(() => new Explosion(Vector3.Zero, invertedRadii));
        }

        [TestMethod()]
        public void Explosion_Constructor_NonPositiveImplosionDuration_Throws()
        {
            var description = ValidDescription();
            description.ImplosionDuration = 0f;

            Assert.Throws<ArgumentOutOfRangeException>(() => new Explosion(Vector3.Zero, description));
        }

        [TestMethod()]
        public void Explosion_Constructor_NonPositiveImplosionForce_Throws()
        {
            var description = ValidDescription();
            description.ImplosionForce = 0f;

            Assert.Throws<ArgumentOutOfRangeException>(() => new Explosion(Vector3.Zero, description));
        }

        [TestMethod()]
        public void Explosion_Constructor_NonPositiveMaximumDistance_Throws()
        {
            var description = ValidDescription();
            description.ShockwaveSpeed = 0f;
            description.ConcussionDuration = 0f;
            description.ShockwaveThickness = 0f;

            Assert.Throws<ArgumentOutOfRangeException>(() => new Explosion(Vector3.Zero, description));
        }

        [TestMethod()]
        public void Explosion_Constructor_NonPositivePeakConcussionForce_Throws()
        {
            var description = ValidDescription();
            description.PeakConcussionForce = 0f;

            Assert.Throws<ArgumentOutOfRangeException>(() => new Explosion(Vector3.Zero, description));
        }

        [TestMethod()]
        public void Explosion_Constructor_NonPositiveOvertakenAttenuation_Throws()
        {
            var description = ValidDescription();
            description.ShockwaveOvertakenAttenuation = 0f;

            Assert.Throws<ArgumentOutOfRangeException>(() => new Explosion(Vector3.Zero, description));
        }

        #endregion

        #region UpdateForce

        [TestMethod()]
        public void Explosion_UpdateForce_ZeroTime_DoesNotAdvanceElapsedTime()
        {
            var explosion = new Explosion(Vector3.Zero, ValidDescription());

            explosion.UpdateForce(0f);

            Assert.AreEqual(0f, explosion.TotalElapsedTime);
        }

        [TestMethod()]
        public void Explosion_UpdateForce_NonZeroTime_AccumulatesElapsedTime()
        {
            var explosion = new Explosion(Vector3.Zero, ValidDescription());

            explosion.UpdateForce(0.1f);
            explosion.UpdateForce(0.05f);

            Assert.AreEqual(0.15f, explosion.TotalElapsedTime);
        }

        #endregion

        #region ApplyForce guards

        [TestMethod()]
        public void Explosion_ApplyForce_NullBody_DoesNotThrow()
        {
            var explosion = new Explosion(Vector3.Zero, ValidDescription());

            explosion.ApplyForce(null);

            Assert.IsTrue(explosion.IsActive);
        }

        [TestMethod()]
        public void Explosion_ApplyForce_InactiveExplosion_DoesNotApplyForce()
        {
            var explosion = new Explosion(Vector3.Zero, ValidDescription());

            // Advance past the total duration and detect the None phase
            explosion.UpdateForce(0.8f);
            var body = CreateBodyAt(new Vector3(2f, 0f, 0f));
            explosion.ApplyForce(body);
            Assert.IsFalse(explosion.IsActive);

            // Further calls are no-ops even with a valid body
            explosion.ApplyForce(body);
            Assert.AreEqual(0f, body.LastFrameAcceleration.Y, Tolerance, "No force should be applied");
        }

        #endregion

        #region Implosion phase

        [TestMethod()]
        public void Explosion_ApplyForce_ImplosionPhase_PullsBodyTowardEpicenter()
        {
            var explosion = new Explosion(Vector3.Zero, ValidDescription());
            explosion.UpdateForce(0.1f);

            // Body at distance 2 from the epicenter: mid-point of the implosion area
            var body = CreateBodyAt(new Vector3(2f, 0f, 0f));

            // Magnitude = (distance - MinRadius) / Area * ImplosionForce = (2-1)/2*100 = 50, toward (0,0,0)
            AssertForce(new Vector3(-50f, 0f, 0f), MeasureForce(explosion, body));
            Assert.AreEqual(ExplosionPhases.Implosion, explosion.CurrentPhase);
        }

        [TestMethod()]
        public void Explosion_ApplyForce_BodyInsideMinRadius_AppliesNoForce()
        {
            var explosion = new Explosion(Vector3.Zero, ValidDescription());
            explosion.UpdateForce(0.1f);

            var body = CreateBodyAt(new Vector3(0.5f, 0f, 0f));

            explosion.ApplyForce(body);
            Assert.AreEqual(ExplosionPhases.Implosion, explosion.CurrentPhase);
            AssertNoForce(explosion, body);
        }

        [TestMethod()]
        public void Explosion_ApplyForce_BodyAtMinRadius_AppliesNoForce()
        {
            var explosion = new Explosion(Vector3.Zero, ValidDescription());
            explosion.UpdateForce(0.1f);

            // distance == MinRadius is outside the (MinRadius, MaxRadius] range
            var body = CreateBodyAt(new Vector3(1f, 0f, 0f));

            explosion.ApplyForce(body);
            AssertNoForce(explosion, body);
        }

        [TestMethod()]
        public void Explosion_ApplyForce_BodyAtMaxRadius_AppliesFullImplosionForce()
        {
            var explosion = new Explosion(Vector3.Zero, ValidDescription());
            explosion.UpdateForce(0.1f);

            var body = CreateBodyAt(new Vector3(3f, 0f, 0f));

            // distance == MaxRadius: (3-1)/2*100 = 100 (full implosion force)
            AssertForce(new Vector3(-100f, 0f, 0f), MeasureForce(explosion, body));
        }

        [TestMethod()]
        public void Explosion_ApplyForce_BodyBeyondMaxRadius_AppliesNoForce()
        {
            var explosion = new Explosion(Vector3.Zero, ValidDescription());
            explosion.UpdateForce(0.1f);

            var body = CreateBodyAt(new Vector3(5f, 0f, 0f));

            explosion.ApplyForce(body);
            AssertNoForce(explosion, body);
        }

        #endregion

        #region Expansive wave phase

        [TestMethod()]
        public void Explosion_ApplyForce_BodyAheadOfWave_AppliesDistanceAttenuatedOutwardForce()
        {
            var explosion = new Explosion(Vector3.Zero, ValidDescription());
            explosion.UpdateForce(0.3f);

            // Wave front: min = 50*0.3 = 15, max = 17. Body at distance 20 (< MaximumDistance 27)
            var body = CreateBodyAt(new Vector3(20f, 0f, 0f));

            // concussion = 1 - 0.3/0.7 = 4/7; distance = 1 - 20/27 = 7/27
            // force = 2000 * 4/7 * 7/27 = 8000/27 ~= 296.296, outward (+X)
            AssertForce(new Vector3(8000f / 27f, 0f, 0f), MeasureForce(explosion, body));
            Assert.AreEqual(ExplosionPhases.ExpansiveWave, explosion.CurrentPhase);
        }

        [TestMethod()]
        public void Explosion_ApplyForce_BodyInsideWave_AppliesFullPeakForce()
        {
            var explosion = new Explosion(Vector3.Zero, ValidDescription());
            explosion.UpdateForce(0.3f);

            // Wave spans [15, 17): body at distance 16 is inside the wave
            var body = CreateBodyAt(new Vector3(16f, 0f, 0f));

            // force = Peak * concussion = 2000 * (1 - 0.3/0.7) = 2000 * 4/7
            AssertForce(new Vector3(2000f * 4f / 7f, 0f, 0f), MeasureForce(explosion, body));
        }

        [TestMethod()]
        public void Explosion_ApplyForce_BodyOvertakenByWave_AppliesAttenuatedForce()
        {
            var explosion = new Explosion(Vector3.Zero, ValidDescription());
            explosion.UpdateForce(0.3f);

            // Wave front at 15: body at distance 2 has been overtaken
            var body = CreateBodyAt(new Vector3(2f, 0f, 0f));

            // force = Peak * concussion * overtakenAttenuation = 2000 * 4/7 * 0.5
            AssertForce(new Vector3(2000f * 4f / 7f * 0.5f, 0f, 0f), MeasureForce(explosion, body));
        }

        [TestMethod()]
        public void Explosion_ApplyForce_BodyBeyondMaximumDistance_AppliesNoForce()
        {
            var explosion = new Explosion(Vector3.Zero, ValidDescription());
            explosion.UpdateForce(0.3f);

            // MaximumDistance is 27: body at 30 is out of reach
            var body = CreateBodyAt(new Vector3(30f, 0f, 0f));

            explosion.ApplyForce(body);
            Assert.AreEqual(ExplosionPhases.ExpansiveWave, explosion.CurrentPhase);
            AssertNoForce(explosion, body);
        }

        #endregion

        #region Phase transitions

        [TestMethod()]
        public void Explosion_ApplyForce_PhaseChangesOverTime_AndDeactivatesAtTheEnd()
        {
            var explosion = new Explosion(Vector3.Zero, ValidDescription());
            var body = CreateBodyAt(new Vector3(100f, 0f, 0f));

            // t = ImplosionDuration: still implosion
            explosion.UpdateForce(0.2f);
            explosion.ApplyForce(body);
            Assert.AreEqual(ExplosionPhases.Implosion, explosion.CurrentPhase);
            Assert.IsTrue(explosion.IsActive);

            // t = TotalDuration: expansive wave
            explosion.UpdateForce(0.5f);
            explosion.ApplyForce(body);
            Assert.AreEqual(ExplosionPhases.ExpansiveWave, explosion.CurrentPhase);
            Assert.IsTrue(explosion.IsActive);

            // t > TotalDuration: None phase deactivates the explosion
            explosion.UpdateForce(0.1f);
            explosion.ApplyForce(body);
            Assert.AreEqual(ExplosionPhases.None, explosion.CurrentPhase);
            Assert.IsFalse(explosion.IsActive);

            // The body was always out of reach: gravity is the only acceleration
            body.Integrate(0f);
            Assert.AreEqual(Constants.GravityForce.Y, body.LastFrameAcceleration.Y, Tolerance);
        }

        #endregion
    }
}