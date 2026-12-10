using Engine;
using Engine.Content.FmtCollada.Fmt;
using Engine.Windows;
using Logger;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace PhysicsBench
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            try
            {
#if DEBUG
                Game.Logger.LogLevel = LogLevel.Debug;
                Game.Logger.EnableConsole = true;
#else
                Game.Logger.LogLevel = LogLevel.Error;
#endif

                WindowsExtensions.Startup();

#if DEBUG
                using Game cl = new("Physics Bench", WindowsEngineForm.ScreenSize * 0.8f);
#else
                using Game cl = new("Physics Bench");
#endif

                GameResourceManager.RegisterLoader<LoaderCollada>();
                cl.Dispose();

                // Resolve scene resource paths against the output folder (where terrain files are copied)
                Directory.SetCurrentDirectory(AppContext.BaseDirectory);

                // Five 10-second measurement runs averaged to smooth non-deterministic behaviour
                const int measurementRuns = 5;
                double fpsSum = 0;
                var phaseSums = new Dictionary<string, double>();
                double runTimeSum = 0;

                for (int run = 1; run <= measurementRuns; run++)
                {
                    using Game cl2 = new($"Physics Bench run {run}", WindowsEngineForm.ScreenSize * 0.8f);
                    var harness = new PerfHarness(cl2);

                    // Launch the physics scene directly (skip StartScene intro)
                    cl2.SetScene<PhysicsSamples.ScenePhysics.PhysicsScene>();

                    cl2.Run();

                    // Render loop auto-exits after ~10 s: collect this run's metrics
                    harness.Stop();

                    fpsSum += harness.AverageFps;
                    runTimeSum += harness.RunSeconds;
                    foreach (var kvp in harness.PhaseAverages())
                        phaseSums[kvp.Key] = phaseSums.GetValueOrDefault(kvp.Key, 0) + kvp.Value;
                }

                double fpsAvg = fpsSum / measurementRuns;

                var sb = new StringBuilder();
                sb.AppendLine("Physics Bench performance report (5 runs x ~10 s)");
                sb.AppendLine($"Total measured time: {runTimeSum:0.00} s | Average FPS: {fpsAvg:0.00}");
                sb.AppendLine("Averaged per-frame phase timings (milliseconds):");
                foreach (var kvp in phaseSums)
                    sb.AppendLine($"{kvp.Key}: avg {kvp.Value / measurementRuns:0.00} ms");

                string report = sb.ToString();

                Console.WriteLine(report);
                File.WriteAllText(PerfHarness.reportFile, report);
                // Game.Logger is a static member: qualify with the type name
                Game.Logger.WriteInformation(cl, $"Physics Bench averaged report written to {PerfHarness.reportFile}");
            }
            catch (Exception ex)
            {
                Game.Logger.WriteError(nameof(Program), ex);
            }
            finally
            {
#if DEBUG
                Game.Logger.Dump("dumpPhysicsBenchDEBUG.txt");
#else
                if (Game.Logger.HasErrors())
                {
                    Game.Logger.Dump($"dumpPhysicsBench{DateTime.Now:yyyyMMddHHmmss.fff}.txt");
                }
#endif
            }
        }
    }
}