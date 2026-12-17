using Engine;
using Engine.Coroutines;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace EngineTests.Coroutines
{
    /// <summary>
    /// Tests for the coroutine yielder
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class YielderTests
    {
        public TestContext TestContext { get; set; }

        private static Game game;
        private static Scene scene;

        [ClassInitialize()]
        public static void SetupClass(TestContext context)
        {
            WindowsExtensions.Startup();
            game = new Game("Unit testing game");
            scene = new Scene(game);
        }

        /// <summary>
        /// The yielder must expose the default scene object values
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldSetDefaults()
        {
            // Act
            var yielder = new Yielder(scene);

            // Assert
            Assert.AreEqual("Yielder", yielder.Name, "The name must be the type name");
            Assert.AreEqual("Yielder", yielder.Id, "The id must be the type name");
            Assert.IsTrue(yielder.Active, "The yielder must be active by default");
            Assert.AreEqual(1, yielder.Layer, "The layer must be one by default");
            Assert.IsFalse(yielder.HasOwner, "The yielder must have no owner by default");
            Assert.IsNull(yielder.Owner, "The owner must be null by default");
            Assert.AreSame(scene, yielder.Scene, "The scene must be the given one");
        }

        /// <summary>
        /// Assigning an owner must set the owner flag
        /// </summary>
        [TestMethod()]
        public void HasOwner_ShouldBeTrueWithOwner()
        {
            // Arrange
            var yielder = new Yielder(scene);
            var owner = new Mock<ISceneObject>().Object;

            // Act
            yielder.Owner = owner;

            // Assert
            Assert.IsTrue(yielder.HasOwner, "An assigned owner must set the flag");
            Assert.AreSame(owner, yielder.Owner, "The owner must be kept");
        }

        /// <summary>
        /// A null yield instruction must return the empty coroutine
        /// </summary>
        [TestMethod()]
        public void StartCoroutine_NullInstruction_ShouldReturnEmpty()
        {
            // Arrange
            var yielder = new Yielder(scene);

            // Act
            var coroutine = yielder.StartCoroutine((YieldInstruction)null);

            // Assert
            Assert.IsNotNull(coroutine, "The empty coroutine must be returned");
            Assert.IsNotNull(coroutine.Routine, "The empty coroutine must have a routine");
        }

        /// <summary>
        /// A yield instruction with routine must be registered and started
        /// </summary>
        [TestMethod()]
        public void StartCoroutine_InstructionWithRoutine_ShouldRegister()
        {
            // Arrange
            var yielder = new Yielder(scene);
            var instruction = new WaitForCount(2);

            // Act
            var coroutine = yielder.StartCoroutine(instruction);

            // Assert
            Assert.AreSame(instruction.Routine, coroutine.Routine, "The coroutine must keep the instruction routine");
            Assert.IsTrue(coroutine.MoveNext(), "The started routine must yield");

            // Act
            yielder.ProcessCoroutines();

            // Assert
            Assert.IsFalse(coroutine.MoveNext(), "The registered coroutine must be processed to completion");
        }

        /// <summary>
        /// A non-null enumerator must be registered and started
        /// </summary>
        [TestMethod()]
        public void StartCoroutine_Routine_ShouldRegisterAndStart()
        {
            // Arrange
            var yielder = new Yielder(scene);

            static IEnumerator Routine()
            {
                yield return true;
            }

            IEnumerator routine = Routine();

            // Act
            var coroutine = yielder.StartCoroutine(routine);

            // Assert
            Assert.AreSame(routine, coroutine.Routine, "The coroutine must keep the given routine");
            Assert.IsTrue(coroutine.Routine.Current is bool, "The routine must be started");

            // Act
            yielder.ProcessCoroutines();

            // Assert
            Assert.IsFalse(coroutine.MoveNext(), "The registered routine must be processed to completion");
        }

        /// <summary>
        /// A registered coroutine must be processed until completion
        /// </summary>
        [TestMethod()]
        public void ProcessCoroutines_RunningCoroutine_ShouldProcessUntilEnd()
        {
            // Arrange
            var yielder = new Yielder(scene);

            static IEnumerator Routine()
            {
                yield return true;
                yield return true;
            }

            var coroutine = yielder.StartCoroutine(Routine());

            // Act
            yielder.ProcessCoroutines();

            // Assert
            Assert.IsFalse(coroutine.MoveNext(), "The coroutine must be completed after processing");
        }

        /// <summary>
        /// Several pending coroutines must be swapped and cleared while processing
        /// </summary>
        [TestMethod()]
        public void ProcessCoroutines_Multiple_ShouldSwapAndClear()
        {
            // Arrange
            var yielder = new Yielder(scene);

            static IEnumerator SingleYield()
            {
                yield return true;
            }

            var first = yielder.StartCoroutine(SingleYield());
            var second = yielder.StartCoroutine(SingleYield());

            // Act
            yielder.ProcessCoroutines();

            // Assert
            Assert.IsFalse(first.MoveNext(), "The first coroutine must be processed and cleared");
            Assert.IsFalse(second.MoveNext(), "The second coroutine must be processed and cleared");
        }

        /// <summary>
        /// The update methods must process the pending coroutines and keep the yielder ready
        /// </summary>
        [TestMethod()]
        public void UpdateMethods_ShouldProcessCoroutines()
        {
            // Arrange
            var yielder = new Yielder(scene);

            static IEnumerator SingleYield()
            {
                yield return true;
            }

            var coroutine = yielder.StartCoroutine(SingleYield());

            // Act
            yielder.EarlyUpdate(default);
            yielder.Update(default);
            yielder.LateUpdate(default);

            // Assert
            Assert.IsTrue(yielder.Active, "The yielder must stay active after the updates");
            Assert.IsFalse(coroutine.MoveNext(), "EarlyUpdate must process and clear the completed coroutine");
        }
    }
}