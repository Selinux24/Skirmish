using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;

namespace Engine.WindowsTests
{
    /// <summary>
    /// Tests for the WindowsImagesFactory service factory
    /// </summary>
    /// <remarks>
    /// The factory is internal, so it is exercised through reflection: its Instance member
    /// must produce an images helper satisfying IImages and the concrete WindowsImages type,
    /// wired as a generic IGameServiceFactory.
    /// </remarks>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class WindowsImagesFactoryTests
    {
        public TestContext TestContext { get; set; }

        static Type FactoryType()
        {
            var type = typeof(WindowsImages).Assembly.GetType("Engine.Windows.WindowsImagesFactory");

            Assert.IsNotNull(type, "WindowsImagesFactory type not found");

            return type;
        }

        [TestMethod]
        public void Factory_ShouldImplementGenericGameServiceFactory()
        {
            Assert.IsTrue(typeof(IGameServiceFactory<IImages>).IsAssignableFrom(FactoryType()));
        }

        [TestMethod]
        public void Instance_ShouldReturnWindowsImages()
        {
            var factory = Activator.CreateInstance(FactoryType(), nonPublic: true);

            IImages images = ((IGameServiceFactory<IImages>)factory).Instance();

            Assert.IsNotNull(images);
            Assert.IsInstanceOfType<IImages>(images);
            Assert.IsInstanceOfType<WindowsImages>(images);
        }
    }
}