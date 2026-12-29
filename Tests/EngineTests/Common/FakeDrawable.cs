using Engine;
using Engine.Common;

namespace EngineTests.Common
{
    /// <summary>
    /// A lightweight drawable used only to carry the layer and blend mode data
    /// </summary>
    internal sealed class FakeDrawable(string id, int layer, BlendModes blendMode) : IDrawable
    {
        public string Id { get; } = id;
        public string Name { get; set; } = id;
        public bool Active { get; set; } = true;
        public Scene Scene => null;
        public SceneObjectUsages Usage { get; set; }
        public int ProcessingLayer { get; set; } = layer;
        public int VisionLayers { get; set; }
        public bool HasOwner => false;
        public ISceneObject Owner { get; set; }
        public bool Visible { get; set; } = true;
        public bool ReorderRequested { get; set; }
        public ShadowCastingAlgorihtms CastShadow => ShadowCastingAlgorihtms.None;
        public bool DeferredEnabled => true;
        public bool DepthEnabled => true;
        public BlendModes BlendMode { get; } = blendMode;
        public uint InstanceCount => 0;
        public bool DrawShadows(DrawContextShadows context) => false;
        public bool Draw(DrawContext context) => false;
    }
}