using System;
using Engine.Common;

namespace Engine.BuiltIn.Drawers.PostProcess
{
    /// <summary>
    /// Measures the ambient occlusion map at runtime and adjusts the AO radius so that the
    /// average occlusion over covered pixels converges to a target value, adapting the effect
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
        private const float MaxRadius = 10f;
        /// <summary>
        /// Target average occlusion over covered pixels (1 = no occlusion)
        /// </summary>
        private const float TargetAverageOcclusion = 0.9f;
        /// <summary>
        /// Convergence threshold on the average occlusion
        /// </summary>
        private const float Epsilon = 0.01f;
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
        /// Measures the ambient occlusion map and tunes the radius toward the scene scale
        /// </summary>
        /// <param name="dc">Device context</param>
        /// <param name="positionTexture">G-buffer world position texture</param>
        /// <param name="aoTexture">Ambient occlusion map texture</param>
        /// <param name="state">Post-process state</param>
        public void Tune(IEngineDeviceContext dc, EngineShaderResourceView positionTexture, EngineShaderResourceView aoTexture, BuiltInPostProcessState state)
        {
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

            //The UAV must be unbound before reading the buffer back
            dc.SetComputeShaderUnorderedAccessView(0, null);

            var data = dc.ReadBuffer<float>(resultBuffer, 1);
            float occlusion = data.Length > 0 ? data[0] : 1f;

            frames++;

            AdjustRadius(state, occlusion);

            if (frames >= MaxFrames || Math.Abs(occlusion - TargetAverageOcclusion) < Epsilon)
            {
                converged = true;
            }
        }
        /// <summary>
        /// Adjusts the AO radius toward the target average occlusion
        /// </summary>
        /// <param name="state">Post-process state</param>
        /// <param name="occlusion">Measured average occlusion</param>
        private static void AdjustRadius(BuiltInPostProcessState state, float occlusion)
        {
            //A larger radius darkens the map: when the measured occlusion is below the target
            //the radius must shrink, and when it is above, the radius must grow
            float ratio = Math.Max(occlusion, 1e-4f) / TargetAverageOcclusion;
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