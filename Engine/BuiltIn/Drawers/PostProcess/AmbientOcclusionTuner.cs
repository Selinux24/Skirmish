using Engine.Common;
using System;

namespace Engine.BuiltIn.Drawers.PostProcess
{
    /// <summary>
    /// Measures the ambient occlusion map at runtime and adjusts the AO radius so that the fraction
    /// of covered pixels that are noticeably occluded converges to a target value, adapting the effect
    /// to the scale of each scene without manual tuning.
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    /// <param name="game">Game</param>
    public class AmbientOcclusionTuner(Game game)
    {
        /// <summary>
        /// Number of floats the measurement shader writes: the dark fraction
        /// </summary>
        private const int MeasurementSlots = 1;
        /// <summary>
        /// Maximum number of measurement frames
        /// </summary>
        private const int MaxFrames = 30;
        /// <summary>
        /// Minimum allowed AO radius
        /// </summary>
        private const float MinRadius = 0.2f;
        /// <summary>
        /// Maximum allowed AO radius
        /// </summary>
        /// <remarks>
        /// Kept near the scene scale on purpose: the sampling window grows with the radius (radius * 2.5),
        /// so a large cap lets the tuner darken whole walls to reach its target.
        /// </remarks>
        private const float MaxRadius = 3f;
        /// <summary>
        /// Target fraction of covered pixels that are noticeably occluded
        /// </summary>
        private const float TargetDarkFraction = 0.4f;
        /// <summary>
        /// Convergence threshold on the smoothed dark fraction
        /// </summary>
        private const float Epsilon = 0.02f;
        /// <summary>
        /// Weight of the previous measurement when smoothing
        /// </summary>
        /// <remarks>
        /// The raw measurement jumps from frame to frame because the AO sampling is stochastic and the
        /// radius is itself changing while it is measured. Stepping on single readings drives the radius
        /// into a limit cycle around the target instead of settling on it
        /// </remarks>
        private const float Smoothing = 0.7f;
        /// <summary>
        /// Minimum radius step per frame
        /// </summary>
        /// <remarks>
        /// Kept close to one on purpose. The smoothed fraction lags the measurement by a few frames, so a
        /// wide step carries the radius past the target and the convergence test then stops below the real
        /// equilibrium, leaving the effect too light. The 30 frame budget still covers the whole radius
        /// range at this step size
        /// </remarks>
        private const float StepMin = 0.95f;
        /// <summary>
        /// Maximum radius step per frame
        /// </summary>
        private const float StepMax = 1.05f;

        /// <summary>
        /// Game
        /// </summary>
        private readonly Game game = game;
        /// <summary>
        /// Measurement compute shader
        /// </summary>
        private readonly AmbientOcclusionMeasureCs shader = BuiltInShaders.GetComputeShader<AmbientOcclusionMeasureCs>();
        /// <summary>
        /// Measurement result buffer
        /// </summary>
        private EngineBuffer resultBuffer;
        /// <summary>
        /// Measurement result buffer unordered access view
        /// </summary>
        private EngineUnorderedAccessView resultUnorderedAccessView;
        /// <summary>
        /// Number of measured frames
        /// </summary>
        private int frames;
        /// <summary>
        /// True when the tuning converged or the frame budget was exhausted
        /// </summary>
        private bool converged;
        /// <summary>
        /// True when a measurement was recorded and is still waiting to be read back
        /// </summary>
        private bool measurementPending;
        /// <summary>
        /// Smoothed dark fraction, negative until the first measurement arrives
        /// </summary>
        private float smoothedDarkFraction = -1f;

        /// <summary>
        /// Measures the ambient occlusion map and tunes the radius toward the scene scale
        /// </summary>
        /// <remarks>
        /// The measurement is recorded in the caller device context, which is deferred while the scene
        /// renderer records its passes, and the recorded work only reaches the GPU when the command lists
        /// are executed. The result is therefore read on the next call, from the immediate context, where
        /// mapping a buffer is allowed and the previous dispatch has already run.
        /// </remarks>
        /// <param name="dc">Device context</param>
        /// <param name="positionTexture">G-buffer world position texture</param>
        /// <param name="aoTexture">Ambient occlusion map texture</param>
        /// <param name="state">Post-process state</param>
        public void Tune(IEngineDeviceContext dc, EngineShaderResourceView positionTexture, EngineShaderResourceView aoTexture, BuiltInPostProcessState state)
        {
            if (measurementPending)
            {
                ReadMeasurement(state);
                measurementPending = false;
            }

            if (converged)
            {
                return;
            }

            EnsureResources();

            shader.SetTextures(aoTexture, positionTexture);

            dc.SetComputeShader(shader.Shader);
            shader.SetShaderResources(dc);
            dc.SetComputeShaderUnorderedAccessView(0, resultUnorderedAccessView);

            dc.Dispatch(1, 1, 1);

            //The UAV must stay unbound so that the buffer can be mapped for the next read back
            dc.SetComputeShaderUnorderedAccessView(0, null);

            measurementPending = true;
        }
        /// <summary>
        /// Clears the tuning state so that the next measurement starts from scratch
        /// </summary>
        /// <remarks>
        /// The state is kept while the effect is enabled so that the tuned radius survives temporary
        /// occlusions, and is dropped when the effect is turned off: re-enabling it resets the parameters
        /// to their defaults, so the measurements of the previous run no longer apply.
        /// </remarks>
        public void Reset()
        {
            frames = 0;
            converged = false;
            measurementPending = false;
            smoothedDarkFraction = -1f;
        }
        /// <summary>
        /// Reads the measured dark fraction from the immediate context and adjusts the radius
        /// </summary>
        /// <param name="state">Post-process state</param>
        private void ReadMeasurement(BuiltInPostProcessState state)
        {
            var data = game.Graphics.ImmediateContext.ReadBuffer<float>(resultBuffer, MeasurementSlots);
            float darkFraction = data.Length > 0 ? data[0] : 0f;

            frames++;

            //The radius is driven from the smoothed value so that one noisy reading cannot move it
            smoothedDarkFraction = smoothedDarkFraction < 0f ? darkFraction : smoothedDarkFraction * Smoothing + darkFraction * (1f - Smoothing);

            AdjustRadius(state, smoothedDarkFraction);

            if (frames >= MaxFrames || Math.Abs(smoothedDarkFraction - TargetDarkFraction) < Epsilon)
            {
                converged = true;
                Game.Logger.WriteInformation(game, $"{nameof(AmbientOcclusionTuner)} =>Tuned after {frames} frames: radius {state.AmbientOcclusionRadius:0.##}, dark fraction {smoothedDarkFraction:0.##}");
            }
        }
        /// <summary>
        /// Adjusts the AO radius toward the target dark fraction
        /// </summary>
        /// <param name="state">Post-process state</param>
        /// <param name="darkFraction">Measured fraction of covered pixels that are noticeably occluded</param>
        private static void AdjustRadius(BuiltInPostProcessState state, float darkFraction)
        {
            //A larger radius occludes more pixels, so the ratio is inverted with respect to the measured
            //value: fewer dark pixels than the target must grow the radius, and more must shrink it
            float ratio = TargetDarkFraction / Math.Max(darkFraction, 1e-4f);
            ratio = Math.Clamp(ratio, StepMin, StepMax);

            state.AmbientOcclusionRadius = Math.Clamp(state.AmbientOcclusionRadius * ratio, MinRadius, MaxRadius);
        }
        /// <summary>
        /// Creates the measurement buffer and its unordered access view
        /// </summary>
        private void EnsureResources()
        {
            if (resultBuffer != null)
            {
                return;
            }

            resultBuffer = game.Graphics.CreateBuffer<float>(nameof(AmbientOcclusionTuner), MeasurementSlots, EngineResourceUsage.Default, EngineBinds.UnorderedAccess, EngineCpuAccess.Read);
            //The view must span every written slot: an out of range UAV write is dropped silently
            resultUnorderedAccessView = game.Graphics.CreateUnorderedAccessView(nameof(AmbientOcclusionTuner), resultBuffer, Vortice.DXGI.Format.R32_Float, MeasurementSlots);
        }
    }
}