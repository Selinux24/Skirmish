using Engine.PathFinding;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;

namespace Engine.PathFindingTests
{
    /// <summary>
    /// Tests the backend parameter bag and its application by reflection.
    /// </summary>
    [TestClass()]
    public class PathFinderSettingsTests
    {
        enum BagMode
        {
            Low,
            High,
        }

        sealed class BagSettings : PathFinderSettings
        {
            public float CellSize { get; set; } = 1f;
            public BagMode Mode { get; set; } = BagMode.Low;
        }

        [TestMethod]
        public void Set_Has_Get_Roundtrip()
        {
            var settings = new BagSettings();

            settings.Set("CellSize", 0.5f);

            Assert.IsTrue(settings.Has("CellSize"));
            Assert.AreEqual(0.5f, settings.Get<float>("CellSize"));
        }

        [TestMethod]
        public void Get_MissingThrows()
        {
            var settings = new BagSettings();

            Assert.IsFalse(settings.Has("Nope"));
            Assert.Throws<KeyNotFoundException>(() => settings.Get<float>("Nope"));
        }

        [TestMethod]
        public void Get_WrongTypeThrows()
        {
            var settings = new BagSettings();
            settings.Set("CellSize", 0.5f);

            Assert.Throws<InvalidCastException>(() => settings.Get<string>("CellSize"));
        }

        [TestMethod]
        public void Remove_Works()
        {
            var settings = new BagSettings();
            settings.Set("CellSize", 2f);

            Assert.IsTrue(settings.Remove("CellSize"));
            Assert.IsFalse(settings.Has("CellSize"));
            Assert.IsFalse(settings.Remove("CellSize"));
        }

        [TestMethod]
        public void Set_InvalidArgumentsThrow()
        {
            var settings = new BagSettings();

            Assert.Throws<ArgumentNullException>(() => settings.Set("CellSize", null));
            Assert.Throws<ArgumentException>(() => settings.Set(" ", 1f));
        }

        [TestMethod]
        public void ApplyParameters_SetsProperties()
        {
            var settings = new BagSettings();
            settings.Set("CellSize", 0.5f);
            settings.Set("Mode", "High");

            settings.ApplyParameters();

            Assert.AreEqual(0.5f, settings.CellSize);
            Assert.AreEqual(BagMode.High, settings.Mode);
        }

        [TestMethod]
        public void ApplyParameters_ConvertsNumeric()
        {
            var settings = new BagSettings();
            settings.Set("CellSize", 2);

            settings.ApplyParameters();

            Assert.AreEqual(2f, settings.CellSize);
        }

        [TestMethod]
        public void ApplyParameters_UnknownKeyThrows()
        {
            var settings = new BagSettings();
            settings.Set("Nope", 1f);

            Assert.Throws<ArgumentException>(() => settings.ApplyParameters());
        }
    }
}