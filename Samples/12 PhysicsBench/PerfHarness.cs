using Engine;
using Engine.Common;
using Logger;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;

namespace PhysicsBench
{
    /// <summary>
    /// Frame-performance measurement harness for the physics scene.
    /// Toggles Game.CollectGameStatus periodically so GameStatusCollected fires,
    /// aggregates per-frame phase timings (input/update/draw/present/total) and
    /// samples FPS from FrameCounters. No scene or engine code is modified.
    /// </summary>
    class PerfHarness
    {
        public const string reportFile = "PhysicsBenchReport.txt";
        private const int sampleIntervalMs = 1000;
        // Auto-exit after this many status samples (~10 s) so an unattended run can finish
        private const int autoExitAfterSamples = 10;

        private readonly Game game;
        private readonly CancellationTokenSource stopSource = new();
        private readonly Thread measureThread;
        private readonly Dictionary<string, FrameStats> stats = [];
        private readonly Stopwatch runSW = new();

        private long fpsSamples = 0;
        private double fpsTotal = 0;
        private int statusSamples = 0;
        private int lastFrameCount = 0;

        public PerfHarness(Game game)
        {
            this.game = game;
            game.GameStatusCollected += OnGameStatusCollected;
            measureThread = new Thread(MeasureLoop) { IsBackground = true };
            runSW.Start();
            measureThread.Start();
        }

        private struct FrameStats
        {
            public double TotalMs;
            public int Count;
            public double MinMs;
            public double MaxMs;

            public FrameStats()
            {
                MinMs = double.MaxValue;
                MaxMs = 0;
            }

            public void Add(double ms)
            {
                TotalMs += ms;
                Count++;
                if (ms < MinMs) MinMs = ms;
                if (ms > MaxMs) MaxMs = ms;
            }
        }

        private void OnGameStatusCollected(object sender, GameStatusCollectedEventArgs e)
        {
            statusSamples++;

            // ReadStatus returns "Key: Value" lines; parse key and millisecond value
            foreach (var line in e.Trace.ReadStatus())
            {
                int sep = line.IndexOf(':');
                if (sep < 0) continue;

                var key = line.Substring(0, sep).Trim();
                var valueText = line.Substring(sep + 1).Trim();

                if (double.TryParse(valueText, out double ms))
                {
                    if (!stats.TryGetValue(key, out var s)) s = new FrameStats();
                    s.Add(ms);
                    stats[key] = s;
                }
            }
        }

        private void MeasureLoop()
        {
            var intervalSW = new Stopwatch();
            int iterations = 0;

            while (!stopSource.IsCancellationRequested)
            {
                intervalSW.Restart();

                // Trigger one status collection in the next frame
                game.CollectGameStatus = true;

                Thread.Sleep(sampleIntervalMs);

                if (stopSource.IsCancellationRequested) break;
                intervalSW.Stop();

                int current = FrameCounters.FrameCount;
                int delta = current - lastFrameCount;
                lastFrameCount = current;

                double sec = intervalSW.Elapsed.TotalSeconds;
                if (sec > 0 && delta > 0)
                {
                    fpsTotal += delta / sec;
                    fpsSamples++;
                }

                iterations++;

                // Auto-exit the render loop once enough samples were collected so Run() returns and the report is emitted
                if (iterations >= autoExitAfterSamples)
                {
                    game.Exit();
                    stopSource.Cancel();
                    break;
                }
            }
        }

        public void Stop()
        {
            stopSource.Cancel();

            try
            {
                measureThread.Join(2000);
            }
            catch
            {
                // Ignore join failures; measurement still proceeds
            }

            runSW.Stop();
        }

        public double AverageFps => fpsSamples > 0 ? fpsTotal / fpsSamples : (runSW.Elapsed.TotalSeconds > 0 ? FrameCounters.FrameCount / runSW.Elapsed.TotalSeconds : 0);

        public double RunSeconds => runSW.Elapsed.TotalSeconds;

        /// <summary>Averages of the collected per-frame phase timings for this run.</summary>
        public Dictionary<string, double> PhaseAverages()
        {
            var result = new Dictionary<string, double>();
            foreach (var kvp in stats)
                result[kvp.Key] = kvp.Value.Count > 0 ? kvp.Value.TotalMs / kvp.Value.Count : 0;
            return result;
        }
    }
}