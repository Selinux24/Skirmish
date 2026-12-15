using Logger;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;

namespace LoggerTests
{
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class LogTests
    {
        private static Log NewLog(LogLevel level = LogLevel.Information)
        {
            var log = new Log
            {
                LogLevel = level,
                ConsoleLogLevel = LogLevel.Error
            };
            return log;
        }

        private static string CaptureConsole(Action action)
        {
            var original = Console.Out;
            var writer = new StringWriter();
            try
            {
                Console.SetOut(writer);
                action();
                return writer.ToString();
            }
            finally
            {
                Console.SetOut(original);
            }
        }

        private sealed class SampleCaller { }

        [TestMethod]
        public void Constructor_DefaultLevelMatchesBuildConfiguration()
        {
            var log = new Log();
#if DEBUG
            Assert.AreEqual(LogLevel.Debug, log.LogLevel);
#else
        Assert.AreEqual(LogLevel.Information, log.LogLevel);
#endif
        }

        [TestMethod]
        public void Write_BelowLogLevel_IsDiscarded()
        {
            var log = NewLog(LogLevel.Warning);
            log.Write(LogLevel.Debug, "caller", "dropped");
            Assert.IsEmpty(log.Read());
        }

        [TestMethod]
        public void Write_AtOrAboveLogLevel_IsStored()
        {
            var log = NewLog(LogLevel.Warning);
            log.Write(LogLevel.Warning, "caller", "kept");
            var entries = log.Read();
            Assert.HasCount(1, entries);
            Assert.AreEqual("kept", entries[0].Text);
            Assert.AreEqual("caller", entries[0].CallerTypeName);
            Assert.AreEqual(LogLevel.Warning, entries[0].LogLevel);
        }

        [TestMethod]
        public void Write_ObjectCaller_UsesTypeName()
        {
            var log = NewLog(LogLevel.Trace);
            log.Write(LogLevel.Information, new SampleCaller(), "msg");
            var entry = log.Read().Single();
            Assert.AreEqual("SampleCaller", entry.CallerTypeName);
        }

        [TestMethod]
        public void Write_NullObjectCaller_NullTypeName()
        {
            var log = NewLog(LogLevel.Trace);
            log.Write(LogLevel.Information, (object)null, "msg");
            var entry = log.Read().Single();
            Assert.IsNull(entry.CallerTypeName);
        }

        [TestMethod]
        public void ConvenienceWriters_StringOverloads()
        {
            var log = NewLog(LogLevel.Trace);
            log.WriteTrace("c", "trace");
            log.WriteDebug("c", "debug");
            log.WriteInformation("c", "info");
            log.WriteWarning("c", "warn");
            Assert.HasCount(4, log.Read());
        }

        [TestMethod]
        public void ConvenienceWriters_ObjectOverloads()
        {
            var log = NewLog(LogLevel.Trace);
            object caller = new SampleCaller();
            log.WriteTrace(caller, "trace");
            log.WriteDebug(caller, "debug");
            log.WriteInformation(caller, "info");
            log.WriteWarning(caller, "warn");
            Assert.HasCount(4, log.Read());
        }

        [TestMethod]
        public void WriteError_StoresExceptionAndMessage()
        {
            var log = NewLog(LogLevel.Trace);
            var ex = new InvalidOperationException("boom");
            CaptureConsole(() => log.WriteError("caller", "failed", ex));
            var entry = log.Read().Single();
            Assert.AreEqual(LogLevel.Error, entry.LogLevel);
            Assert.AreEqual("failed", entry.Text);
            Assert.AreSame(ex, entry.Exception);
        }

        [TestMethod]
        public void WriteError_ExceptionOnly_UsesMessage()
        {
            var log = NewLog(LogLevel.Trace);
            var ex = new InvalidOperationException("boom");
            CaptureConsole(() => log.WriteError("caller", ex));
            var entry = log.Read().Single();
            Assert.AreEqual("boom", entry.Text);
            Assert.AreEqual(LogLevel.Error, entry.LogLevel);
        }

        [TestMethod]
        public void WriteError_StringOverloads()
        {
            var log = NewLog(LogLevel.Trace);
            CaptureConsole(() =>
            {
                log.WriteError("caller", "msg", new Exception("e"));
                log.WriteError("caller", new Exception("e2"));
            });
            Assert.HasCount(2, log.Read());
        }

        [TestMethod]
        public void HasErrors_TrueWhenErrorPresent()
        {
            var log = NewLog(LogLevel.Trace);
            CaptureConsole(() => log.WriteError("c", "err"));
            Assert.IsTrue(log.HasErrors());
        }

        [TestMethod]
        public void HasErrors_FalseWithoutError()
        {
            var log = NewLog(LogLevel.Trace);
            log.WriteInformation("c", "ok");
            Assert.IsFalse(log.HasErrors());
        }

        [TestMethod]
        public void Console_WritesWhenLevelAtOrAboveConsoleLevel()
        {
            var log = NewLog(LogLevel.Trace);
            log.ConsoleLogLevel = LogLevel.Warning;
            string output = CaptureConsole(() =>
            {
                log.Write(LogLevel.Warning, "c", "warned");
                log.Write(LogLevel.Information, "c", "info");
            });
            Assert.Contains("warned", output);
            Assert.DoesNotContain("info", output);
        }

        [TestMethod]
        public void SetStackSize_ShrinksAndWraps()
        {
            var log = NewLog(LogLevel.Trace);
            log.SetStackSize(3);
            log.WriteTrace("c", "a");
            log.WriteTrace("c", "b");
            log.WriteTrace("c", "c");
            log.WriteTrace("c", "d");
            var entries = log.Read();
            Assert.HasCount(3, entries);
            Assert.DoesNotContain(e => e.Text == "a", entries);
        }

        [TestMethod]
        public void SetStackSize_NonPositive_IsNoOp()
        {
            var log = NewLog(LogLevel.Trace);
            log.SetStackSize(0);
            log.SetStackSize(-5);
            log.WriteTrace("c", "x");
            Assert.HasCount(1, log.Read());
        }

        [TestMethod]
        public void SetStackSize_SameSize_IsNoOp()
        {
            var log = NewLog(LogLevel.Trace);
            log.SetStackSize(100);
            log.WriteTrace("c", "x");
            Assert.HasCount(1, log.Read());
        }

        [TestMethod]
        public void Read_Count_TakesLastEntries()
        {
            var log = NewLog(LogLevel.Trace);
            log.WriteTrace("c", "one");
            log.WriteTrace("c", "two");
            log.WriteTrace("c", "three");
            var last = log.Read(2);
            Assert.HasCount(2, last);
            Assert.AreEqual("two", last[0].Text);
            Assert.AreEqual("three", last[1].Text);
        }

        [TestMethod]
        public void Read_CountLargerThanLog_ReturnsAll()
        {
            var log = NewLog(LogLevel.Trace);
            log.WriteTrace("c", "one");
            log.WriteTrace("c", "two");
            Assert.HasCount(2, log.Read(100));
        }

        [TestMethod]
        public void Read_ByLogLevel_Filters()
        {
            var log = NewLog(LogLevel.Trace);
            CaptureConsole(() =>
            {
                log.Write(LogLevel.Debug, "c", "d");
                log.Write(LogLevel.Warning, "c", "w");
                log.Write(LogLevel.Error, "c", "e");
            });
            var warned = log.Read(LogLevel.Warning);
            Assert.HasCount(2, warned);
        }

        [TestMethod]
        public void Read_ByPredicate_Filters()
        {
            var log = NewLog(LogLevel.Trace);
            log.WriteTrace("c", "keep");
            log.WriteTrace("c", "drop");
            var kept = log.Read(e => e.Text == "keep");
            Assert.HasCount(1, kept);
        }

        [TestMethod]
        public void Read_NullPredicate_ReturnsAll()
        {
            var log = NewLog(LogLevel.Trace);
            log.WriteTrace("c", "a");
            log.WriteTrace("c", "b");
            Assert.HasCount(2, log.Read((Func<LogEntry, bool>)null));
        }

        [TestMethod]
        public void ReadText_EmptyLog_ReturnsEmpty()
        {
            var log = NewLog(LogLevel.Trace);
            Assert.AreEqual(string.Empty, log.ReadText());
        }

        [TestMethod]
        public void ReadText_DefaultFormatter_IncludesLevelAndText()
        {
            var log = NewLog(LogLevel.Trace);
            log.Write(LogLevel.Warning, "c", "hello");
            string text = log.ReadText();
            Assert.Contains("hello", text);
            Assert.Contains("Warning", text);
        }

        [TestMethod]
        public void ReadText_Reverse_Reorders()
        {
            var log = NewLog(LogLevel.Trace);
            log.WriteTrace("c", "first");
            log.WriteTrace("c", "second");
            string text = log.ReadText(reverse: true);
            Assert.IsLessThan(text.IndexOf("first"), text.IndexOf("second"));
        }

        [TestMethod]
        public void ReadText_MaxLines_Limits()
        {
            var log = NewLog(LogLevel.Trace);
            log.WriteTrace("c", "a");
            log.WriteTrace("c", "b");
            log.WriteTrace("c", "c");
            string text = log.ReadText(maxLines: 2);
            var lines = text.Split([Environment.NewLine], StringSplitOptions.RemoveEmptyEntries);
            Assert.HasCount(2, lines);
        }

        [TestMethod]
        public void ReadText_CustomFormatter_Used()
        {
            var log = NewLog(LogLevel.Trace);
            log.WriteTrace("c", "x");
            string text = log.ReadText(e => "CUSTOM:" + e.Text);
            Assert.AreEqual("CUSTOM:x", text);
        }

        [TestMethod]
        public void ReadText_NullFormatter_FallsBackToDefault()
        {
            var log = NewLog(LogLevel.Trace);
            log.WriteTrace("c", "x");
            string text = log.ReadText((Func<LogEntry, string>)null);
            Assert.Contains("x", text);
        }

        [TestMethod]
        public void ReadText_PredicateAndFormat()
        {
            var log = NewLog(LogLevel.Trace);
            log.WriteTrace("c", "keep");
            log.WriteTrace("c", "drop");
            string text = log.ReadText(e => e.Text == "keep", e => "F:" + e.Text);
            Assert.AreEqual("F:keep", text);
        }

        [TestMethod]
        public void CustomFilter_AffectsRead()
        {
            var log = NewLog(LogLevel.Trace);
            log.SetCustomFilter(e => e.Text == "yes");
            log.WriteTrace("c", "yes");
            log.WriteTrace("c", "no");
            Assert.HasCount(1, log.Read());
            log.SetDefaultFilter();
            Assert.HasCount(2, log.Read());
        }

        [TestMethod]
        public void CustomFormatter_AffectsReadText()
        {
            var log = NewLog(LogLevel.Trace);
            log.SetCustomFormatter(e => "Z" + e.Text + Environment.NewLine);
            log.WriteTrace("c", "q");
            Assert.Contains("Zq", log.ReadText());
            log.SetDefaultFormatter();
            Assert.Contains("q", log.ReadText());
        }

        [TestMethod]
        public void Clear_ResetsLog()
        {
            var log = NewLog(LogLevel.Trace);
            log.WriteTrace("c", "a");
            CaptureConsole(() => log.WriteError("c", "err"));
            log.Clear();
            Assert.IsEmpty(log.Read());
            Assert.IsFalse(log.HasErrors());
        }

        [TestMethod]
        public void Dump_WritesFile()
        {
            var log = NewLog(LogLevel.Trace);
            log.Write(LogLevel.Warning, "c", "dumped");
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".log");
            try
            {
                log.Dump(path);
                Assert.Contains("dumped", File.ReadAllText(path));
            }
            finally
            {
                File.Delete(path);
            }
        }

        [TestMethod]
        public void Dump_WithPredicate_Filters()
        {
            var log = NewLog(LogLevel.Trace);
            log.WriteTrace("c", "keep");
            log.WriteTrace("c", "drop");
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".log");
            try
            {
                log.Dump(path, e => e.Text == "keep");
                string content = File.ReadAllText(path);
                Assert.Contains("keep", content);
                Assert.DoesNotContain("drop", content);
            }
            finally
            {
                File.Delete(path);
            }
        }

        [TestMethod]
        public void EvaluateTime_Boundaries()
        {
            Assert.AreEqual(LogLevel.Warning, Log.EvaluateTime(501));
            Assert.AreEqual(LogLevel.Information, Log.EvaluateTime(500));
            Assert.AreEqual(LogLevel.Information, Log.EvaluateTime(31));
            Assert.AreEqual(LogLevel.Debug, Log.EvaluateTime(30));
            Assert.AreEqual(LogLevel.Debug, Log.EvaluateTime(0));
            Assert.AreEqual(LogLevel.Debug, Log.EvaluateTime(-100));
        }

        [TestMethod]
        public void LogEntry_PropertiesEqualityAndFormatting()
        {
            var a = new LogEntry { EventDate = new DateTime(2020, 1, 2), CallerTypeName = "X", Text = "t", LogLevel = LogLevel.Warning };
            var b = new LogEntry { EventDate = new DateTime(2020, 1, 2), CallerTypeName = "X", Text = "t", LogLevel = LogLevel.Warning };
            Assert.AreEqual(a, b);
            Assert.AreEqual(a.GetHashCode(), b.GetHashCode());
            Assert.IsNotNull(a.ToString());
            Assert.AreEqual(new DateTime(2020, 1, 2), a.EventDate);
            Assert.AreEqual("X", a.CallerTypeName);
            Assert.AreEqual("t", a.Text);
            Assert.AreEqual(LogLevel.Warning, a.LogLevel);
            Assert.IsNull(a.Exception);
        }
    }
}