using Engine;
using Engine.Coroutines;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace EngineTests.Coroutines
{
    /// <summary>
    /// Tests for the coroutine base classes
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class CoroutinesTests
    {
        public TestContext TestContext { get; set; }

        /// <summary>
        /// Concrete yield instruction to test the protected base behavior
        /// </summary>
        private class TestInstruction : YieldInstruction
        {
        }

        private static Game game;

        [ClassInitialize()]
        public static void SetupClass(TestContext context)
        {
            WindowsExtensions.Startup();
            game = new Game("Unit testing game");
        }

        /// <summary>
        /// A yield instruction without routine must not move
        /// </summary>
        [TestMethod()]
        public void YieldInstruction_WithoutRoutine_ShouldNotMove()
        {
            // Arrange
            var instruction = new TestInstruction();

            // Act
            instruction.Start();
            bool moved = instruction.MoveNext();

            // Assert
            Assert.IsFalse(moved, "A null routine must not move");
        }

        /// <summary>
        /// The empty coroutine routine must yield once and end
        /// </summary>
        [TestMethod()]
        public void EmptyCoroutine_ShouldYieldOnce()
        {
            // Arrange
            var coroutine = new EmptyCoroutine();

            // Act
            coroutine.Start();
            bool second = coroutine.MoveNext();

            // Assert
            Assert.IsTrue(coroutine.Routine.Current is bool, "The empty routine must yield a boolean");
            Assert.IsFalse(second, "The empty routine must end after one yield");
        }

        /// <summary>
        /// The wait for count routine must yield the given number of times
        /// </summary>
        [TestMethod()]
        public void WaitForCount_ShouldYieldGivenCount()
        {
            // Arrange
            var instruction = new WaitForCount(3);

            // Act
            instruction.Start();
            bool first = instruction.MoveNext();
            bool second = instruction.MoveNext();
            bool third = instruction.MoveNext();

            // Assert
            Assert.IsTrue(first, "The first yield must happen");
            Assert.IsTrue(second, "The second yield must happen");
            Assert.IsFalse(third, "The routine must end after the given count");
        }

        /// <summary>
        /// A zero count routine must not yield
        /// </summary>
        [TestMethod()]
        public void WaitForCount_Zero_ShouldNotYield()
        {
            // Arrange
            var instruction = new WaitForCount(0);
            instruction.Start();

            // Act
            bool moved = instruction.MoveNext();

            // Assert
            Assert.IsFalse(moved, "A zero count must not yield");
        }

        /// <summary>
        /// A yielded yield instruction must be processed before the outer routine
        /// </summary>
        [TestMethod()]
        public void MoveNext_NestedYieldInstruction_ShouldProcessInnerFirst()
        {
            // Arrange
            var inner = new WaitForCount(2);

            IEnumerator Outer()
            {
                yield return inner;
            }

            var outer = new Coroutine(Outer());
            outer.Start();

            // Act
            bool first = outer.MoveNext();
            bool second = outer.MoveNext();
            bool third = outer.MoveNext();

            // Assert
            Assert.IsTrue(first, "The inner yield must make the outer move true");
            Assert.IsTrue(second, "The inner yield must continue while the inner has yields");
            Assert.IsFalse(third, "Both routines must be completed");
        }

        /// <summary>
        /// The empty coroutine factory must create a started coroutine
        /// </summary>
        [TestMethod()]
        public void Coroutine_Empty_ShouldCreateCoroutine()
        {
            // Act
            var coroutine = Coroutine.Empty();

            // Assert
            Assert.IsNotNull(coroutine, "The empty factory must return a coroutine");
            Assert.IsNotNull(coroutine.Routine, "The empty coroutine must have a routine");
        }

        /// <summary>
        /// The coroutine constructor must keep the given routine
        /// </summary>
        [TestMethod()]
        public void Coroutine_Constructor_ShouldKeepRoutine()
        {
            // Arrange
            static IEnumerator Routine()
            {
                yield return true;
            }

            IEnumerator routine = Routine();

            // Act
            var coroutine = new Coroutine(routine);

            // Assert
            Assert.AreSame(routine, coroutine.Routine, "The constructor must keep the given routine");
        }
    }
}