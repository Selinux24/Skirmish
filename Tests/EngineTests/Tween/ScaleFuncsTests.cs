using Engine.Tween;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace EngineTests.Tween
{
    /// <summary>
    /// Tests for the premade scale functions that shape the tween progress
    /// </summary>
    /// <remarks>
    /// Every scale function must map the whole progress range onto [0, 1] and the eased ones must
    /// lag behind (ease in), lead (ease out) or balance (ease in out) the linear progress
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class ScaleFuncsTests
    {
        const float Tolerance = 1e-5f;

        static readonly float SineOfQuarterPi = MathF.Sqrt(0.5f);

        /// <summary>
        /// Every premade scale function, including the linear one
        /// </summary>
        static (string Name, ScaleFunc Func)[] AllScaleFuncs() =>
        [
            ("Linear", ScaleFuncs.Linear),
            ("QuadraticEaseIn", ScaleFuncs.QuadraticEaseIn),
            ("QuadraticEaseOut", ScaleFuncs.QuadraticEaseOut),
            ("QuadraticEaseInOut", ScaleFuncs.QuadraticEaseInOut),
            ("CubicEaseIn", ScaleFuncs.CubicEaseIn),
            ("CubicEaseOut", ScaleFuncs.CubicEaseOut),
            ("CubicEaseInOut", ScaleFuncs.CubicEaseInOut),
            ("QuarticEaseIn", ScaleFuncs.QuarticEaseIn),
            ("QuarticEaseOut", ScaleFuncs.QuarticEaseOut),
            ("QuarticEaseInOut", ScaleFuncs.QuarticEaseInOut),
            ("QuinticEaseIn", ScaleFuncs.QuinticEaseIn),
            ("QuinticEaseOut", ScaleFuncs.QuinticEaseOut),
            ("QuinticEaseInOut", ScaleFuncs.QuinticEaseInOut),
            ("SineEaseIn", ScaleFuncs.SineEaseIn),
            ("SineEaseOut", ScaleFuncs.SineEaseOut),
            ("SineEaseInOut", ScaleFuncs.SineEaseInOut),
        ];

        /// <summary>
        /// Only the power based scale functions, grouped by their easing
        /// </summary>
        static (string Name, ScaleFunc Func, int Power)[] PowerScaleFuncs(string easing) => easing switch
        {
            "In" =>
            [
                ("QuadraticEaseIn", ScaleFuncs.QuadraticEaseIn, 2),
                ("CubicEaseIn", ScaleFuncs.CubicEaseIn, 3),
                ("QuarticEaseIn", ScaleFuncs.QuarticEaseIn, 4),
                ("QuinticEaseIn", ScaleFuncs.QuinticEaseIn, 5),
            ],
            "Out" =>
            [
                ("QuadraticEaseOut", ScaleFuncs.QuadraticEaseOut, 2),
                ("CubicEaseOut", ScaleFuncs.CubicEaseOut, 3),
                ("QuarticEaseOut", ScaleFuncs.QuarticEaseOut, 4),
                ("QuinticEaseOut", ScaleFuncs.QuinticEaseOut, 5),
            ],
            _ =>
            [
                ("QuadraticEaseInOut", ScaleFuncs.QuadraticEaseInOut, 2),
                ("CubicEaseInOut", ScaleFuncs.CubicEaseInOut, 3),
                ("QuarticEaseInOut", ScaleFuncs.QuarticEaseInOut, 4),
                ("QuinticEaseInOut", ScaleFuncs.QuinticEaseInOut, 5),
            ],
        };

        /// <summary>
        /// The linear scale function must return the progress it receives
        /// </summary>
        [TestMethod()]
        public void Linear_ShouldReturnTheProgress()
        {
            foreach (float progress in new[] { 0f, 0.25f, 0.5f, 1f })
            {
                Assert.AreEqual(progress, ScaleFuncs.Linear(progress), Tolerance,
                    $"The linear scale function must return the progress {progress}");
            }
        }

        /// <summary>
        /// Every scale function must map the extremes of the progress onto 0 and 1
        /// </summary>
        [TestMethod()]
        public void EveryScaleFunc_ShouldMapTheRangeOntoZeroToOne()
        {
            foreach (var (name, func) in AllScaleFuncs())
            {
                Assert.AreEqual(0f, func(0f), Tolerance, $"{name} must start at zero");
                Assert.AreEqual(1f, func(1f), Tolerance, $"{name} must end at one");
            }
        }

        /// <summary>
        /// The power ease in functions must raise the power of the progress and lag behind it
        /// </summary>
        [TestMethod()]
        public void PowerEaseIn_ShouldRaiseThePowerOfTheProgress()
        {
            foreach (var (name, func, power) in PowerScaleFuncs("In"))
            {
                float progress = 0.5f;
                float expected = MathF.Pow(progress, power);

                Assert.AreEqual(expected, func(progress), Tolerance, $"{name} must raise the progress to {power}");
                Assert.IsLessThan(progress, func(progress), $"{name} must lag behind the linear progress");
            }
        }

        /// <summary>
        /// The power ease out functions must lead the linear progress and ease towards the end
        /// </summary>
        [TestMethod()]
        public void PowerEaseOut_ShouldLeadTheLinearProgress()
        {
            float progress = 0.5f;

            foreach (var (name, func, power) in PowerScaleFuncs("Out"))
            {
                float expected = 1f - MathF.Pow(1f - progress, power);

                Assert.AreEqual(expected, func(progress), Tolerance, $"{name} must ease towards the end value");
                Assert.IsGreaterThan(progress, func(progress), $"{name} must lead the linear progress");
            }
        }

        /// <summary>
        /// The power ease in out functions must be symmetric around the middle of the tween
        /// </summary>
        [TestMethod()]
        public void PowerEaseInOut_ShouldBeSymmetricAroundTheMiddle()
        {
            foreach (var (name, func, _) in PowerScaleFuncs("InOut"))
            {
                Assert.AreEqual(0.5f, func(0.5f), Tolerance, $"{name} must cross the middle of the range");
                Assert.AreEqual(1f - func(0.75f), func(0.25f), Tolerance, $"{name} must be symmetric around the middle");
            }
        }

        /// <summary>
        /// The sine ease in function must sink below the linear progress
        /// </summary>
        [TestMethod()]
        public void SineEaseIn_ShouldLagBehindTheLinearProgress()
        {
            float progress = 0.5f;

            Assert.AreEqual(1f - SineOfQuarterPi, ScaleFuncs.SineEaseIn(progress), Tolerance,
                "The sine ease in must follow a sine shifted by a quarter of pi");
            Assert.IsLessThan(progress, ScaleFuncs.SineEaseIn(progress), "The sine ease in must lag behind the linear progress");
        }

        /// <summary>
        /// The sine ease out function must rise above the linear progress
        /// </summary>
        [TestMethod()]
        public void SineEaseOut_ShouldLeadTheLinearProgress()
        {
            float progress = 0.5f;

            Assert.AreEqual(SineOfQuarterPi, ScaleFuncs.SineEaseOut(progress), Tolerance,
                "The sine ease out must follow a sine of a quarter of pi");
            Assert.IsGreaterThan(progress, ScaleFuncs.SineEaseOut(progress), "The sine ease out must lead the linear progress");
        }

        /// <summary>
        /// The sine ease in out function must cross the middle and be symmetric around it
        /// </summary>
        [TestMethod()]
        public void SineEaseInOut_ShouldBeSymmetricAroundTheMiddle()
        {
            Assert.AreEqual(0.5f, ScaleFuncs.SineEaseInOut(0.5f), Tolerance,
                "The sine ease in out must cross the middle of the range");
            Assert.AreEqual(1f - ScaleFuncs.SineEaseInOut(0.75f), ScaleFuncs.SineEaseInOut(0.25f), Tolerance,
                "The sine ease in out must be symmetric around the middle");
        }
    }
}