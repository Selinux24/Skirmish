using Engine.BuiltIn.Format;
using Engine.Common;
using Engine.Mathematics;

namespace Engine.BuiltIn.Drawers.PostProcess
{
    /// <summary>
    /// Ambient occlusion drawer
    /// </summary>
    public class BuiltInAmbientOcclusion : BuiltInDrawer
    {
        /// <summary>
        /// Vertex buffer descriptor
        /// </summary>
        private BufferDescriptor vertexBuffer = null;
        /// <summary>
        /// Index buffer descriptor
        /// </summary>
        private BufferDescriptor indexBuffer = null;
        /// <summary>
        /// Ambient occlusion pixel shader
        /// </summary>
        private readonly AmbientOcclusionPs ambientOcclusionShader;
        /// <summary>
        /// Ambient occlusion apply pixel shader
        /// </summary>
        private readonly AmbientOcclusionApplyPs applyShader;
        /// <summary>
        /// Ambient occlusion temporal accumulation pixel shader
        /// </summary>
        private readonly AmbientOcclusionTemporalPs temporalShader;
        /// <summary>
        /// Per pass constant buffer
        /// </summary>
        private readonly EngineConstantBuffer<PerPassAO> cbPerPass;
        /// <summary>
        /// Temporal accumulation constant buffer
        /// </summary>
        private readonly EngineConstantBuffer<PerPassAOTemporal> cbTemporal;
        /// <summary>
        /// Ambient occlusion runtime tuner
        /// </summary>
        private AmbientOcclusionTuner tuner;

        /// <summary>
        /// Constructor
        /// </summary>
        public BuiltInAmbientOcclusion(Game game) : base(game)
        {
            SetVertexShader<PostProcessVs>(false);
            ambientOcclusionShader = SetPixelShader<AmbientOcclusionPs>(false);
            applyShader = SetPixelShader<AmbientOcclusionApplyPs>(false);
            temporalShader = SetPixelShader<AmbientOcclusionTemporalPs>(false);

            cbPerPass = BuiltInShaders.GetConstantBuffer<PerPassAO>(nameof(BuiltInAmbientOcclusion), false);
            cbTemporal = BuiltInShaders.GetConstantBuffer<PerPassAOTemporal>("AmbientOcclusionTemporal", false);

            InitializeBuffers();
        }

        /// <summary>
        /// Initialize buffers
        /// </summary>
        private void InitializeBuffers()
        {
            var graphics = Game.Graphics;
            var bufferManager = Game.BufferManager;

            var screen = GeometryUtil.CreateScreen((uint)graphics.Viewport.Width, (uint)graphics.Viewport.Height);
            var vertices = VertexPositionTexture.Generate(screen.Vertices, screen.Uvs);

            indexBuffer = bufferManager.AddIndexData("Ambient occlusion index buffer", false, screen.Indices);
            vertexBuffer = bufferManager.AddVertexData("Ambient occlusion vertex buffer", false, vertices);

            bufferManager.CreateBuffers(nameof(BuiltInAmbientOcclusion));
        }

        /// <summary>
        /// Updates the ambient occlusion pass
        /// </summary>
        /// <param name="dc">Device context</param>
        /// <param name="positionTexture">G-buffer world position texture</param>
        /// <param name="normalTexture">G-buffer world normal texture</param>
        /// <param name="state">Post-process state</param>
        public void UpdateAO(IEngineDeviceContext dc, EngineShaderResourceView positionTexture, EngineShaderResourceView normalTexture, BuiltInPostProcessState state)
        {
            dc.UpdateConstantBuffer(cbPerPass, PerPassAO.Build(state));

            SetPixelShader(ambientOcclusionShader);
            ambientOcclusionShader.SetPerPassConstantBuffer(cbPerPass);
            ambientOcclusionShader.SetTextures(positionTexture, normalTexture);
        }
        /// <summary>
        /// Draws the ambient occlusion map into the bound target
        /// </summary>
        /// <param name="dc">Device context</param>
        /// <returns>True if the draw was executed</returns>
        public bool DrawAO(IEngineDeviceContext dc)
        {
            return Draw(dc, new DrawOptions
            {
                Topology = Topology.TriangleList,
                VertexBuffer = vertexBuffer,
                IndexBuffer = indexBuffer,
            });
        }
        /// <summary>
        /// Measures the ambient occlusion map and tunes the radius to the scene scale
        /// </summary>
        /// <param name="dc">Device context</param>
        /// <param name="positionTexture">G-buffer world position texture</param>
        /// <param name="aoTexture">Ambient occlusion map texture</param>
        /// <param name="state">Post-process state</param>
        public void TuneAmbientOcclusion(IEngineDeviceContext dc, EngineShaderResourceView positionTexture, EngineShaderResourceView aoTexture, BuiltInPostProcessState state)
        {
            tuner ??= new AmbientOcclusionTuner(Game);

            tuner.Tune(dc, positionTexture, aoTexture, state);
        }
        /// <summary>
        /// Restarts the automatic tuning from scratch
        /// </summary>
        public void ResetTuning()
        {
            tuner?.Reset();
        }
        /// <summary>
        /// Updates the ambient occlusion apply pass
        /// </summary>
        /// <param name="dc">Device context</param>
        /// <param name="sourceTexture">Source texture</param>
        /// <param name="aoTexture">Ambient occlusion map texture</param>
        /// <param name="emissiveTexture">Emissive map texture (g-buffer mat2), kept unaffected by AO</param>
        /// <param name="positionTexture">G-buffer world position texture, used for the edge-aware blur</param>
        /// <param name="normalTexture">G-buffer world normal texture, used for the edge-aware blur</param>
        /// <param name="state">Post-process state</param>
        public void UpdateApply(IEngineDeviceContext dc, EngineShaderResourceView sourceTexture, EngineShaderResourceView aoTexture, EngineShaderResourceView emissiveTexture, EngineShaderResourceView positionTexture, EngineShaderResourceView normalTexture, BuiltInPostProcessState state)
        {
            dc.UpdateConstantBuffer(cbPerPass, PerPassAO.Build(state));

            SetPixelShader(applyShader);
            applyShader.SetPerPassConstantBuffer(cbPerPass);
            applyShader.SetTextures(sourceTexture, aoTexture, emissiveTexture, positionTexture, normalTexture);
        }
        /// <summary>
        /// Draws the ambient occlusion apply pass
        /// </summary>
        /// <param name="dc">Device context</param>
        /// <returns>True if the draw was executed</returns>
        public bool DrawApply(IEngineDeviceContext dc)
        {
            return Draw(dc, new DrawOptions
            {
                Topology = Topology.TriangleList,
                VertexBuffer = vertexBuffer,
                IndexBuffer = indexBuffer,
            });
        }
        /// <summary>
        /// Updates the ambient occlusion temporal accumulation pass
        /// </summary>
        /// <param name="dc">Device context</param>
        /// <param name="currentAoTexture">Current-frame ambient occlusion map</param>
        /// <param name="historyTexture">Previous accumulated ambient occlusion history</param>
        /// <param name="positionTexture">G-buffer world position texture, used to reproject the history</param>
        /// <param name="previousViewProjection">Previous frame view projection (row-major), used to reproject the history</param>
        /// <param name="historyValid">True when there is a valid history to blend</param>
        public void UpdateTemporalAccumulation(IEngineDeviceContext dc, EngineShaderResourceView currentAoTexture, EngineShaderResourceView historyTexture, EngineShaderResourceView positionTexture, Matrix4x4 previousViewProjection, bool historyValid)
        {
            dc.UpdateConstantBuffer(cbTemporal, PerPassAOTemporal.Build(previousViewProjection, historyValid));

            SetPixelShader(temporalShader);
            temporalShader.SetPerPassConstantBuffer(cbTemporal);
            temporalShader.SetTextures(currentAoTexture, historyTexture, positionTexture);
        }
        /// <summary>
        /// Draws the ambient occlusion temporal accumulation pass into the bound target
        /// </summary>
        /// <param name="dc">Device context</param>
        /// <returns>True if the draw was executed</returns>
        public bool DrawTemporalAccumulation(IEngineDeviceContext dc)
        {
            return Draw(dc, new DrawOptions
            {
                Topology = Topology.TriangleList,
                VertexBuffer = vertexBuffer,
                IndexBuffer = indexBuffer,
            });
        }

        /// <inheritdoc/>
        public void Resize()
        {
            InitializeBuffers();
        }

        /// <inheritdoc/>
        public override string ToString()
        {
            return $"{nameof(BuiltInAmbientOcclusion)}";
        }
    }
}