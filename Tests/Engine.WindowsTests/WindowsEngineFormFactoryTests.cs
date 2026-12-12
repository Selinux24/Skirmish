using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;

namespace Engine.WindowsTests
{
    /// <summary>
    /// Tests for the WindowsEngineFormFactory service factory
    /// </summary>
    /// <remarks>
    /// The factory is internal, so it is exercised through reflection: its Instance member
    /// must produce a render form that satisfies both IEngineForm and the concrete
    /// WindowsEngineForm type, wired as a generic IGameServiceFactory.
    /// </remarks>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class WindowsEngineFormFactoryTests
    {
        public TestContext TestContext { get; set; }

        static Type FactoryType()
        {
            var type = typeof(WindowsEngineForm).Assembly.GetType("Engine.Windows.WindowsEngineFormFactory");

            Assert.IsNotNull(type, "WindowsEngineFormFactory type not found");

            return type;
        }

        static IGameServiceFactory<IEngineForm> CreateFactory()
        {
            var factory = Activator.CreateInstance(FactoryType(), nonPublic: true);

            Assert.IsNotNull(factory);

            return (IGameServiceFactory<IEngineForm>)factory;
        }

        [TestMethod]
        public void Factory_ShouldImplementGenericGameServiceFactory()
        {
            Assert.IsTrue(typeof(IGameServiceFactory<IEngineForm>).IsAssignableFrom(FactoryType()));
        }

        [TestMethod]
        public void Instance_ShouldReturnConcreteEngineForm()
        {
            IEngineForm form = CreateFactory().Instance();

            try
            {
                Assert.IsNotNull(form);
                Assert.IsInstanceOfType<IEngineForm>(form);
                Assert.IsInstanceOfType<WindowsEngineForm>(form);
                Assert.AreEqual("Engine", ((WindowsEngineForm)form).Name);
            }
            finally
            {
                (form as IDisposable)?.Dispose();
            }
        }
    }
}