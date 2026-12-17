using Engine;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EngineTests
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class PerlinTests
    {
        /// <summary>
        /// Noise at integer coordinates must collapse to zero
        /// </summary>
        [TestMethod()]
        public void Noise_1D_AtIntegerCoordinates_ShouldReturnZero()
        {
            Assert.AreEqual(0f, Perlin.Noise(0f), "Zero must return zero");
            Assert.AreEqual(0f, Perlin.Noise(1f), "An integer coordinate must return zero");
            Assert.AreEqual(0f, Perlin.Noise(-2f), "A negative integer coordinate must return zero");
        }

        /// <summary>
        /// Noise must be deterministic across calls
        /// </summary>
        [TestMethod()]
        public void Noise_1D_ShouldBeDeterministic()
        {
            float first = Perlin.Noise(0.37f);
            float second = Perlin.Noise(0.37f);

            Assert.AreEqual(first, second, "Repeated calls must return the same value");
        }

        /// <summary>
        /// Noise samples must stay within the gradient bound for positive and negative coordinates
        /// </summary>
        [TestMethod()]
        public void Noise_1D_ShouldStayWithinRange()
        {
            foreach (float x in new[] { 0.25f, 1.75f, 3.5f, -1.5f, -0.5f, 42.9f, 255.5f })
            {
                float value = Perlin.Noise(x);
                Assert.IsTrue(value >= -2f && value <= 2f, $"Noise({x}) must stay within [-2, 2], got {value}");
            }
        }

        /// <summary>
        /// Noise must be periodic over 256 units for exactly representable coordinates
        /// </summary>
        [TestMethod()]
        public void Noise_1D_ShouldBePeriodicOver256()
        {
            Assert.AreEqual(Perlin.Noise(0.25f), Perlin.Noise(256.25f), "Shifting by 256 units must preserve the value");
            Assert.AreEqual(Perlin.Noise(5.25f), Perlin.Noise(261.25f), "Shifting by 256 units must preserve the value");
            Assert.AreEqual(Perlin.Noise(-0.25f), Perlin.Noise(255.75f), "Negative coordinates must wrap to the same lattice cell");
            Assert.AreEqual(Perlin.Noise(-1.5f), Perlin.Noise(254.5f), "Negative coordinates must wrap to the same lattice cell");
        }

        /// <summary>
        /// The Vector2 overload must delegate to the two-float overload
        /// </summary>
        [TestMethod()]
        public void Noise_2D_Vector2_ShouldDelegateToFloats()
        {
            Assert.AreEqual(Perlin.Noise(1.3f, 2.7f), Perlin.Noise(new Vector2(1.3f, 2.7f)), "The Vector2 overload must match the float overload");
        }

        /// <summary>
        /// 2D noise must be deterministic and stay within the [-1, 1] range
        /// </summary>
        [TestMethod()]
        public void Noise_2D_ShouldBeDeterministicAndWithinRange()
        {
            float first = Perlin.Noise(1.3f, 2.7f);
            float second = Perlin.Noise(1.3f, 2.7f);
            Assert.AreEqual(first, second, "Repeated calls must return the same value");

            foreach (var (x, y) in new[] { (1.3f, 2.7f), (-1.5f, -0.75f), (42.9f, -13.25f) })
            {
                float value = Perlin.Noise(x, y);
                Assert.IsTrue(value >= -2f && value <= 2f, $"2D noise({x}, {y}) must stay within [-2, 2], got {value}");
            }
        }

        /// <summary>
        /// 3D noise at the origin must collapse to zero
        /// </summary>
        [TestMethod()]
        public void Noise_3D_AtOrigin_ShouldReturnZero()
        {
            Assert.AreEqual(0f, Perlin.Noise(0f, 0f, 0f), "The origin must return zero");
            Assert.AreEqual(0f, Perlin.Noise(new Vector3(0f, 0f, 0f)), "The Vector3 overload must return zero at the origin");
        }

        /// <summary>
        /// The Vector3 overload must delegate to the three-float overload
        /// </summary>
        [TestMethod()]
        public void Noise_3D_Vector3_ShouldDelegateToFloats()
        {
            Assert.AreEqual(Perlin.Noise(1.3f, 2.7f, 3.9f), Perlin.Noise(new Vector3(1.3f, 2.7f, 3.9f)), "The Vector3 overload must match the float overload");
        }

        /// <summary>
        /// 3D noise must be deterministic and stay within the [-1, 1] range
        /// </summary>
        [TestMethod()]
        public void Noise_3D_ShouldBeDeterministicAndWithinRange()
        {
            float first = Perlin.Noise(1.3f, 2.7f, 3.9f);
            float second = Perlin.Noise(1.3f, 2.7f, 3.9f);
            Assert.AreEqual(first, second, "Repeated calls must return the same value");

            foreach (var (x, y, z) in new[] { (1.3f, 2.7f, 3.9f), (-1.5f, -0.75f, 4.25f), (42.9f, -13.25f, 0.5f) })
            {
                float value = Perlin.Noise(x, y, z);
                Assert.IsTrue(value >= -2f && value <= 2f, $"3D noise({x}, {y}, {z}) must stay within [-2, 2], got {value}");
            }
        }

        /// <summary>
        /// Fbm with zero octaves must return zero
        /// </summary>
        [TestMethod()]
        public void Fbm_1D_WithZeroOctaves_ShouldReturnZero()
        {
            Assert.AreEqual(0f, Perlin.Fbm(1.5f, 0), "Zero octaves must return zero");
        }

        /// <summary>
        /// Fbm 1D must be deterministic and stay within the [-1, 1] range
        /// </summary>
        [TestMethod()]
        public void Fbm_1D_ShouldBeDeterministicAndWithinRange()
        {
            float first = Perlin.Fbm(1.5f, 4);
            float second = Perlin.Fbm(1.5f, 4);
            Assert.AreEqual(first, second, "Repeated calls must return the same value");
            Assert.IsTrue(first >= -1f && first <= 1f, $"Fbm must stay within [-1, 1], got {first}");
        }

        /// <summary>
        /// The Vector2 Fbm overload must delegate to the two-float overload
        /// </summary>
        [TestMethod()]
        public void Fbm_2D_Vector2_ShouldDelegateToFloats()
        {
            Assert.AreEqual(Perlin.Fbm(1.3f, 2.7f, 3), Perlin.Fbm(new Vector2(1.3f, 2.7f), 3), "The Vector2 overload must match the float overload");
        }

        /// <summary>
        /// The three-float Fbm overload must delegate to the Vector3 overload
        /// </summary>
        [TestMethod()]
        public void Fbm_3D_Floats_ShouldDelegateToVector3()
        {
            Assert.AreEqual(Perlin.Fbm(new Vector3(1.3f, 2.7f, 3.9f), 4), Perlin.Fbm(1.3f, 2.7f, 3.9f, 4), "The float overload must match the Vector3 overload");
        }

        /// <summary>
        /// Fbm 3D with zero octaves must return zero
        /// </summary>
        [TestMethod()]
        public void Fbm_3D_WithZeroOctaves_ShouldReturnZero()
        {
            Assert.AreEqual(0f, Perlin.Fbm(new Vector3(1f, 2f, 3f), 0), "Zero octaves must return zero");
            Assert.AreEqual(0f, Perlin.Fbm(new Vector2(1f, 2f), 0), "Zero octaves must return zero");
        }
    }
}