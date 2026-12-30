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
        /// Convergence threshold on the measured dark fraction
        /// </summary>
        private const float Epsilon = 0.02f;
        /// <summary>
        /// Minimum radius step per frame
        /// </summary>
        private const float StepMin = 0.9f;
        /// <summary>
        /// Maximum radius step per frame
        /// </summary>
        private const float StepMax = 1.1f;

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
        }
        /// <summary>
        /// Reads the measured dark fraction from the immediate context and adjusts the radius
        /// </summary>
        /// <param name="state">Post-process state</param>
        private void ReadMeasurement(BuiltInPostProcessState state)
        {
            var data = game.Graphics.ImmediateContext.ReadBuffer<float>(resultBuffer, 1);
            float darkFraction = data.Length > 0 ? data[0] : 0f;

            frames++;

            AdjustRadius(state, darkFraction);

            if (frames >= MaxFrames || Math.Abs(darkFraction - TargetDarkFraction) < Epsilon)
            {
                converged = true;
                Game.Logger.WriteInformation(game, $"{nameof(AmbientOcclusionTuner)} =>Tuned after {frames} frames: radius {state.AmbientOcclusionRadius:0.##}, dark fraction {darkFraction:0.##}");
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

            resultBuffer = game.Graphics.CreateBuffer<float>(nameof(AmbientOcclusionTuner), 1, EngineResourceUsage.Default, EngineBinds.UnorderedAccess, EngineCpuAccess.Read);
            resultUnorderedAccessView = game.Graphics.CreateUnorderedAccessView(nameof(AmbientOcclusionTuner), resultBuffer, Vortice.DXGI.Format.R32_Float, 1);
        }
    }
}