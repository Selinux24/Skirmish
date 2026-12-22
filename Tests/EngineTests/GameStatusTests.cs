using Engine;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading;

namespace EngineTests
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public sealed class GameStatusTests
    {
        // Mirrors the production "{key}: {value:0.00}" format using the current culture
        static string Line(string key, double value)
        {
            return $"{key}: {value:0.00}";
        }

        [TestMethod]
        public void Add_NewKey_StoresFormattedValue()
        {
            var status = new GameStatus();
            status.Add("frames", 12.5);

            Assert.Contains(Line("frames", 12.5), [.. status.ReadStatus()]);
        }

        [TestMethod]
        public void Add_ExistingKey_AccumulatesValue()
        {
            var status = new GameStatus();
            status.Add("calls", 1.5);
            status.Add("calls", 2.25);

            var lines = status.ReadStatus();

            Assert.HasCount(1, lines);
            Assert.Contains(Line("calls", 3.75), [.. lines]);
        }

        [TestMethod]
        public void Add_RoundsValueToTwoDecimals()
        {
            var status = new GameStatus();
            status.Add("hp", 1.23456);

            Assert.Contains(Line("hp", 1.23456), [.. status.ReadStatus()]);
            Assert.IsTrue(status.ReadStatus().Single().Contains("1.23") || status.ReadStatus().Single().Contains("1,23"));
        }

        [TestMethod]
        public void Add_Stopwatch_AddsElapsedMilliseconds()
        {
            var stopwatch = Stopwatch.StartNew();
            Thread.Sleep(15);
            stopwatch.Stop();

            var status = new GameStatus();
            status.Add("tick", stopwatch);

            var line = status.ReadStatus().Single();
            Assert.StartsWith("tick: ", line);

            var value = double.Parse(line["tick: ".Length..], CultureInfo.CurrentCulture);
            Assert.IsGreaterThan(0, value);
        }

        [TestMethod]
        public void Add_Dictionary_AddsEveryEntry()
        {
            var status = new GameStatus();
            status.Add(new Dictionary<string, double> { ["draws"] = 4, ["tris"] = 900 });

            var lines = status.ReadStatus();

            Assert.HasCount(2, lines);
            Assert.Contains(Line("draws", 4), [.. lines]);
            Assert.Contains(Line("tris", 900), [.. lines]);
        }

        [TestMethod]
        public void Add_DictionaryWithExistingKey_AccumulatesValue()
        {
            var status = new GameStatus();
            status.Add("draws", 2);
            status.Add(new Dictionary<string, double> { ["draws"] = 3 });

            Assert.Contains(Line("draws", 5), [.. status.ReadStatus()]);
        }

        [TestMethod]
        public void Add_OtherStatus_MergesEntries()
        {
            var source = new GameStatus();
            source.Add("a", 1);
            source.Add("b", 2);

            var target = new GameStatus();
            target.Add("a", 10);
            target.Add(source);

            var lines = target.ReadStatus();

            Assert.HasCount(2, lines);
            Assert.Contains(Line("a", 11), [.. lines]);
            Assert.Contains(Line("b", 2), [.. lines]);
        }

        [TestMethod]
        public void Add_EmptyDictionary_AddsNothing()
        {
            var status = new GameStatus();
            status.Add(new Dictionary<string, double>());

            Assert.IsEmpty(status.ReadStatus());
        }

        [TestMethod]
        public void ReadStatus_NoEntries_ReturnsEmptyList()
        {
            Assert.IsEmpty(new GameStatus().ReadStatus());
        }

        [TestMethod]
        public void ReadStatus_CalledTwice_RefreshesBufferInsteadOfAppending()
        {
            var status = new GameStatus();
            status.Add("a", 1);

            status.ReadStatus();
            var lines = status.ReadStatus();

            Assert.HasCount(1, lines);
            Assert.Contains(Line("a", 1), [.. lines]);
        }

        [TestMethod]
        public void Copy_ReturnsSnapshotThatIsIndependent()
        {
            var status = new GameStatus();
            status.Add("a", 1);

            var copy = status.Copy();
            copy.Add("a", 5);
            copy.Add("b", 2);
            status.Add("c", 3);

            Assert.DoesNotContain(line => line.StartsWith("c:"), copy.ReadStatus());
            Assert.DoesNotContain(line => line.StartsWith("b:"), status.ReadStatus());
            Assert.Contains(Line("a", 1), [.. status.ReadStatus()]);
            Assert.Contains(Line("a", 6), [.. copy.ReadStatus()]);
        }

        [TestMethod]
        public void Clear_RemovesEveryEntry()
        {
            var status = new GameStatus();
            status.Add("a", 1);
            status.Add("b", 2);

            status.Clear();

            Assert.IsEmpty(status.ReadStatus());
        }

        [TestMethod]
        public void Clear_ThenAdd_StartsFromEmpty()
        {
            var status = new GameStatus();
            status.Add("a", 4);
            status.Clear();
            status.Add("a", 7);

            Assert.Contains(Line("a", 7), [.. status.ReadStatus()]);
        }
    }
}