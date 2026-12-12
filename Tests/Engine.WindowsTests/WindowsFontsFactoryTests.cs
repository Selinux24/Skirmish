using Engine.UI;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;

namespace Engine.WindowsTests
{
    /// <summary>
    /// Tests for the WindowsFontsFactory service factory
    /// </summary>
    /// <remarks>
    /// The factory is internal, so it is exercised through reflection: its Instance member
    /// must produce a font helper satisfying IFonts and the concrete WindowsFonts type,
    /// wired as a generic IGameServiceFactory.
    /// </remarks>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class WindowsFontsFactoryTests
    {
        public TestContext TestContext { get; set; }

        static Type FactoryType()
        {
            var type = typeof(WindowsFonts).Assembly.GetType("Engine.Windows.WindowsFontsFactory");

            Assert.IsNotNull(type, "WindowsFontsFactory type not found");

            return type;
        }

        [TestMethod]
        public void Factory_ShouldImplementGenericGameServiceFactory()
        {
            Assert.IsTrue(typeof(IGameServiceFactory<IFonts>).IsAssignableFrom(FactoryType()));
        }

        [TestMethod]
        public void Instance_ShouldReturnWindowsFonts()
        {
            var factory = Activator.CreateInstance(FactoryType(), nonPublic: true);

            IFonts fonts = ((IGameServiceFactory<IFonts>)factory).Instance();

            Assert.IsNotNull(fonts);
            Assert.IsInstanceOfType<IFonts>(fonts);
            Assert.IsInstanceOfType<WindowsFonts>(fonts);
        }
    }
}