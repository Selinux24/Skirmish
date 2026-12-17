using Engine;
using Engine.Animation;
using Engine.Content.Persistence;
using Engine.Mathematics;
using System;

namespace EngineTests.Animation
{
    /// <summary>
    /// Deterministic skinning data stub for animation tests
    /// </summary>
    internal sealed class TestSkinningData(float clipDuration, uint offset) : ISkinningData
    {
        /// <inheritdoc/>
        public float TimeStep => 1f;
        /// <inheritdoc/>
        public uint ResourceIndex { get; set; }
        /// <inheritdoc/>
        public uint ResourceOffset { get; set; }
        /// <inheritdoc/>
        public uint ResourceSize { get; set; }
        /// <inheritdoc/>
        public event EventHandler OnResourcesUpdated;

        /// <inheritdoc/>
        public void Initialize(JointAnimation[] jointAnimations, AnimationFile animationDescription)
        {
        }

        /// <inheritdoc/>
        public void GetAnimationOffset(float time, string clipName, out uint animationOffset)
        {
            animationOffset = offset;
        }

        /// <inheritdoc/>
        public int GetClipIndex(string clipName) => 0;
        /// <inheritdoc/>
        public uint GetClipOffset(int clipIndex) => 0;
        /// <inheritdoc/>
        public float GetClipDuration(int clipIndex) => clipDuration;

        /// <inheritdoc/>
        public Matrix4x4[] GetPoseBase() => [];
        /// <inheritdoc/>
        public Matrix4x4[] GetPoseAtTime(float time, string clipName) => [Matrix4x4.Identity, Matrix4x4.Identity];
        /// <inheritdoc/>
        public Matrix4x4[] GetPoseAtTime(float time, int clipIndex) => [];
        /// <inheritdoc/>
        public Matrix4x4[] GetPoseAtTime(float time, string clipName1, string clipName2, float offset1, float offset2, float factor) => [];
        /// <inheritdoc/>
        public Matrix4x4[] GetPoseAtTime(float time, int clipIndex1, int clipIndex2, float offset1, float offset2, float factor) => [];

        /// <inheritdoc/>
        public Vector4[] Pack() => [];

        /// <inheritdoc/>
        public void UpdateResource(uint index, uint offset, uint size)
        {
        }

        /// <summary>
        /// Raise the resources updated event to verify handlers are invoked
        /// </summary>
        public void RaiseResourcesUpdated() => OnResourcesUpdated?.Invoke(this, EventArgs.Empty);
    }
}