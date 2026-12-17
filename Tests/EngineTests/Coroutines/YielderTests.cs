using Engine;
using Engine.Coroutines;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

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
        /// Starts a coroutine through the internal method
        /// </summary>
        private static Coroutine StartCoroutine(Yielder yielder, IEnumerator routine)
        {
            var method = typeof(Yielder).GetMethod("StartCoroutine", BindingFlags.Instance | BindingFlags.NonPublic, null, [typeof(IEnumerator)], null);
            return (Coroutine)method.Invoke(yielder, [routine]);
        }

        /// <summary>
        /// Starts a yield instruction through the internal method
        /// </summary>
        private static Coroutine StartCoroutine(Yielder yielder, YieldInstruction instruction)
        {
            var method = typeof(Yielder).GetMethod("StartCoroutine", BindingFlags.Instance | BindingFlags.NonPublic, null, [typeof(YieldInstruction)], null);
            return (Coroutine)method.Invoke(yielder, [instruction]);
        }

        /// <summary>
        /// Processes the coroutines through the internal method
        /// </summary>
        private static void ProcessCoroutines(Yielder yielder)
        {
            typeof(Yielder).GetMethod("ProcessCoroutines", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(yielder, null);
        }

        /// <summary>
        /// Gets the internal routine of a yield instruction
        /// </summary>
        private static IEnumerator GetRoutine(YieldInstruction instruction)
        {
            return (IEnumerator)typeof(YieldInstruction).GetProperty("Routine", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(instruction);
        }

        /// <summary>
        /// Gets the internal coroutine list of the yielder
        /// </summary>
        private static List<Coroutine> GetCoroutines(Yielder yielder)
        {
            return (List<Coroutine>)typeof(Yielder).GetField("coroutines", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(yielder);
        }

        /// <summary>
        /// Calls the internal MoveNext method
        /// </summary>
        private static bool MoveNext(YieldInstruction instruction)
        {
            return (bool)typeof(YieldInstruction).GetMethod("MoveNext", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(instruction, []);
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
            var coroutine = StartCoroutine(yielder, (YieldInstruction)null);

            // Assert
            Assert.IsNotNull(coroutine, "The empty coroutine must be returned");
            Assert.IsNotNull(GetRoutine(coroutine), "The empty coroutine must have a routine");
            Assert.IsEmpty(GetCoroutines(yielder), "A null instruction must not register any coroutine");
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
            var coroutine = StartCoroutine(yielder, instruction);

            // Assert
            Assert.AreSame(GetRoutine(instruction), GetRoutine(coroutine), "The coroutine must keep the instruction routine");
            Assert.IsTrue(MoveNext(coroutine), "The registered routine must yield");
            Assert.HasCount(1, GetCoroutines(yielder), "The coroutine must be registered");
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
            var coroutine = StartCoroutine(yielder, routine);

            // Assert
            Assert.AreSame(routine, GetRoutine(coroutine), "The coroutine must keep the given routine");
            Assert.IsTrue(GetRoutine(coroutine).Current is bool, "The routine must be started");
            Assert.HasCount(1, GetCoroutines(yielder), "The routine must be registered");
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

            var coroutine = StartCoroutine(yielder, Routine());

            // Act
            ProcessCoroutines(yielder);

            // Assert
            Assert.IsFalse(MoveNext(coroutine), "The coroutine must be completed after processing");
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

            StartCoroutine(yielder, SingleYield());
            StartCoroutine(yielder, SingleYield());

            // Act
            ProcessCoroutines(yielder);

            // Assert
            Assert.IsEmpty(GetCoroutines(yielder), "All the completed coroutines must be cleared");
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

            StartCoroutine(yielder, SingleYield());

            // Act
            yielder.EarlyUpdate(default);
            yielder.Update(default);
            yielder.LateUpdate(default);

            // Assert
            Assert.IsTrue(yielder.Active, "The yielder must stay active after the updates");
            Assert.IsEmpty(GetCoroutines(yielder), "EarlyUpdate must process and clear the completed coroutine");
        }
    }
}