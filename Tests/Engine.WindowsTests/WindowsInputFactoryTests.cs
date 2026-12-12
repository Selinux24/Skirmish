using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;

namespace Engine.WindowsTests
{
    /// <summary>
    /// Tests for the WindowsInputFactory service factory
    /// </summary>
    /// <remarks>
    /// The factory is internal, so it is exercised through reflection: its Instance member
    /// must produce an input helper satisfying IInput and the concrete WindowsInput type,
    /// wired as a generic IGameServiceFactory.
    /// </remarks>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class WindowsInputFactoryTests
    {
        public TestContext TestContext { get; set; }

        static Type FactoryType()
        {
            var type = typeof(WindowsInput).Assembly.GetType("Engine.Windows.WindowsInputFactory");

            Assert.IsNotNull(type, "WindowsInputFactory type not found");

            return type;
        }

        [TestMethod]
        public void Factory_ShouldImplementGenericGameServiceFactory()
        {
            Assert.IsTrue(typeof(IGameServiceFactory<IInput>).IsAssignableFrom(FactoryType()));
        }

        [TestMethod]
        public void Instance_ShouldReturnWindowsInput()
        {
            var factory = Activator.CreateInstance(FactoryType(), nonPublic: true);

            IInput input = ((IGameServiceFactory<IInput>)factory).Instance();

            Assert.IsNotNull(input);
            Assert.IsInstanceOfType<IInput>(input);
            Assert.IsInstanceOfType<WindowsInput>(input);
        }
    }
}