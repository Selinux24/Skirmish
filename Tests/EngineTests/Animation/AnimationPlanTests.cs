using Engine;
using Engine.Animation;
using Engine.Content.Persistence;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace EngineTests.Animation
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class AnimationPlanTests
    {
        /// <summary>
        /// Deterministic skinning data stub for plan tests
        /// </summary>
        private sealed class FakeSkinningData(float clipDuration, uint offset) : ISkinningData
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

        /// <summary>
        /// CreateRepeat must build a plan with a repeating clip
        /// </summary>
        [TestMethod()]
        public void CreateRepeat_ShouldCreateRepeatingPath()
        {
            // Act
            var plan = AnimationPlan.CreateRepeat("walk", 3);

            // Assert
            Assert.AreEqual("walk", plan.CurrentPath.CurrentItem.ClipName, "The clip name must be set");
            Assert.AreEqual(3, plan.CurrentPath.CurrentItem.Repeats, "The repeats must be set");
        }

        /// <summary>
        /// CreateLoop must build a plan with a looping clip
        /// </summary>
        [TestMethod()]
        public void CreateLoop_ShouldCreateLoopingPath()
        {
            // Act
            var plan = AnimationPlan.CreateLoop("walk");

            // Assert
            Assert.IsTrue(plan.CurrentPath.CurrentItem.Loop, "The item must loop");
        }

        /// <summary>
        /// The clip name constructor must add a single path
        /// </summary>
        [TestMethod()]
        public void Constructor_WithClipName_ShouldAddPath()
        {
            // Act
            var plan = new AnimationPlan("walk");

            // Assert
            Assert.IsTrue(plan.Any(), "The plan must contain the path");
            Assert.AreEqual("walk", plan.CurrentPath.CurrentItem.ClipName, "The clip name must be set");
        }

        /// <summary>
        /// AddItem must append the path as the next path
        /// </summary>
        [TestMethod()]
        public void AddItem_ShouldAppendPath()
        {
            // Arrange
            var plan = AnimationPlan.Create("walk");

            // Act
            plan.AddItem(new AnimationPath("run"));

            // Assert
            Assert.AreEqual("run", plan.NextPath.CurrentItem.ClipName, "The added path must be the next path");
        }

        /// <summary>
        /// AddItemRange must append all the paths
        /// </summary>
        [TestMethod()]
        public void AddItemRange_ShouldAppendPaths()
        {
            // Arrange
            var plan = AnimationPlan.Create("walk");

            // Act
            plan.AddItemRange([new AnimationPath("run"), new AnimationPath("idle")]);

            // Assert
            Assert.AreEqual("run", plan.NextPath.CurrentItem.ClipName, "The first added path must be the next path");
            Assert.AreEqual(0, plan.CurrentPathIndex, "The current index must stay at the first path");
        }

        /// <summary>
        /// GetClipAndTime without items must return false
        /// </summary>
        [TestMethod()]
        public void GetClipAndTime_WithNoItems_ShouldReturnFalse()
        {
            // Arrange
            var plan = new AnimationPlan(new AnimationPath());

            // Act
            var recovered = plan.GetClipAndTime(out float time, out string clipName);

            // Assert
            Assert.IsFalse(recovered, "A path without items must not recover a clip");
            Assert.AreEqual(0f, time, "The time must stay at zero");
            Assert.IsNull(clipName, "The clip name must stay null");
        }

        /// <summary>
        /// GetClipAndTime with a playing path must recover the clip
        /// </summary>
        [TestMethod()]
        public void GetClipAndTime_WithPlayingPath_ShouldRecoverClip()
        {
            // Arrange
            var plan = AnimationPlan.Create("walk");

            // Act
            var recovered = plan.GetClipAndTime(out _, out string clipName);

            // Assert
            Assert.IsTrue(recovered, "A playing path must recover its clip");
            Assert.AreEqual("walk", clipName, "The clip name must be recovered");
        }

        /// <summary>
        /// GetAnimationOffset with null skinning data must return false
        /// </summary>
        [TestMethod()]
        public void GetAnimationOffset_WithNull_ShouldReturnFalse()
        {
            // Arrange
            var plan = AnimationPlan.Create("walk");

            // Act
            var recovered = plan.GetAnimationOffset(null, out uint offset);

            // Assert
            Assert.IsFalse(recovered, "Null skinning data must not recover an offset");
            Assert.AreEqual(0u, offset, "The offset must stay at zero");
        }

        /// <summary>
        /// GetAnimationOffset must return the offset from the skinning data
        /// </summary>
        [TestMethod()]
        public void GetAnimationOffset_ShouldReturnOffset()
        {
            // Arrange
            var plan = AnimationPlan.Create("walk");

            // Act
            var recovered = plan.GetAnimationOffset(new FakeSkinningData(2f, 42), out uint offset);

            // Assert
            Assert.IsTrue(recovered, "The offset must be recovered");
            Assert.AreEqual(42u, offset, "The offset must come from the skinning data");
        }

        /// <summary>
        /// GetCurrentPose with a playing clip must use the clip pose
        /// </summary>
        [TestMethod()]
        public void GetCurrentPose_WithClip_ShouldReturnPose()
        {
            // Arrange
            var plan = AnimationPlan.Create("walk");

            // Act
            var pose = plan.GetCurrentPose(new FakeSkinningData(2f, 0));

            // Assert
            Assert.HasCount(2, pose, "The pose must come from the clip lookup");
        }

        /// <summary>
        /// GetCurrentPose without a current clip must fall back to the last state
        /// </summary>
        [TestMethod()]
        public void GetCurrentPose_WithoutClip_ShouldUseFallback()
        {
            // Arrange
            var plan = new AnimationPlan();

            // Act
            var pose = plan.GetCurrentPose(new FakeSkinningData(2f, 0));

            // Assert
            Assert.HasCount(2, pose, "The fallback pose must be returned");
        }

        /// <summary>
        /// Update with an empty plan must end immediately
        /// </summary>
        [TestMethod()]
        public void Update_WithEmptyPlan_ShouldBeAtEnd()
        {
            // Arrange
            var plan = new AnimationPlan();

            // Act
            var result = plan.Update(new FakeSkinningData(2f, 0), 1f);

            // Assert
            Assert.IsTrue(plan.AtEnd, "An empty plan must be at end");
            Assert.AreEqual(AnimationPlanIntegrationResults.None, result, "An empty plan must not report results");
        }

        /// <summary>
        /// Update across items must flag the path update
        /// </summary>
        [TestMethod()]
        public void Update_AcrossItems_ShouldFlagUpdatedPath()
        {
            // Arrange
            var path = new AnimationPath();
            path.Add("walk");
            path.Add("run");
            var plan = new AnimationPlan(path);

            // Act
            var result = plan.Update(new FakeSkinningData(1f, 0), 1.5f);

            // Assert
            Assert.IsTrue(result.HasFlag(AnimationPlanIntegrationResults.UpdatedPath), "Moving across items must flag the path update");
            Assert.IsFalse(plan.AtEnd, "The plan must not end inside the path");
        }

        /// <summary>
        /// Update at the path end must move to the next path and end the plan
        /// </summary>
        [TestMethod()]
        public void Update_AtPathEnd_ShouldMoveToNextPath()
        {
            // Arrange
            var walkPath = new AnimationPath();
            walkPath.Add("walk");
            var runPath = new AnimationPath();
            runPath.Add("run");
            var plan = new AnimationPlan([walkPath, runPath]);

            // Act
            var result = plan.Update(new FakeSkinningData(1f, 0), 1.5f);

            // Assert
            Assert.IsTrue(result.HasFlag(AnimationPlanIntegrationResults.PathChanged), "Moving to the next path must flag the change");
            Assert.IsTrue(result.HasFlag(AnimationPlanIntegrationResults.EndPlan), "Ending the last path must flag the plan end");
            Assert.IsTrue(plan.AtEnd, "The plan must be at end");
        }

        /// <summary>
        /// Update must refresh the animation offset when it changes
        /// </summary>
        [TestMethod()]
        public void Update_ShouldFlagUpdatedOffset()
        {
            // Arrange
            var plan = AnimationPlan.Create("walk");

            // Act
            var result = plan.Update(new FakeSkinningData(2f, 42), 0.5f);

            // Assert
            Assert.IsTrue(result.HasFlag(AnimationPlanIntegrationResults.UpdatedOffset), "A changed offset must flag the update");
            Assert.AreEqual(42u, plan.AnimationOffset, "The plan offset must be refreshed");
        }

        /// <summary>
        /// Update at an intermediate path end must move to the next path without ending the plan
        /// </summary>
        [TestMethod()]
        public void Update_IntermediatePathEnd_ShouldMoveToNextPath()
        {
            // Arrange
            var walkPath = new AnimationPath();
            walkPath.Add("walk");
            var runPath = new AnimationPath();
            runPath.Add("run");
            var idlePath = new AnimationPath();
            idlePath.Add("idle");
            var plan = new AnimationPlan([walkPath, runPath, idlePath]);

            // Act
            var result = plan.Update(new FakeSkinningData(1f, 0), 1.5f);

            // Assert
            Assert.IsTrue(result.HasFlag(AnimationPlanIntegrationResults.PathChanged), "Moving to the next path must flag the change");
            Assert.IsFalse(result.HasFlag(AnimationPlanIntegrationResults.EndPlan), "An intermediate path end must not end the plan");
            Assert.IsFalse(plan.AtEnd, "The plan must not be at end");
            Assert.AreEqual(2, plan.CurrentPathIndex, "The plan must advance past the ended path");
        }

        /// <summary>
        /// CutFromCurrent must remove all paths after the current one
        /// </summary>
        [TestMethod()]
        public void CutFromCurrent_ShouldRemoveFollowingPaths()
        {
            // Arrange
            var walkPath = new AnimationPath();
            walkPath.Add("walk");
            var runPath = new AnimationPath();
            runPath.Add("run");
            var idlePath = new AnimationPath();
            idlePath.Add("idle");
            var plan = new AnimationPlan([walkPath, runPath, idlePath]);

            // Act
            plan.CutFromCurrent();

            // Assert
            Assert.AreEqual(0, plan.CurrentPathIndex, "The current path index must stay at the first path");
            Assert.AreEqual("walk", plan.CurrentPath.CurrentItem.ClipName, "The current path must be preserved");
            Assert.IsNull(plan.NextPath, "Paths after the current one must be removed");
        }

        /// <summary>
        /// GetState and SetState must restore the plan path elapsed time and playing state
        /// </summary>
        [TestMethod()]
        public void State_ShouldRestorePathTime()
        {
            // Arrange
            var plan = AnimationPlan.Create("walk");
            plan.Update(new FakeSkinningData(4f, 0), 1.5f);
            var state = plan.GetState();
            float savedTime = plan.CurrentPath.PathElapsedTime;

            var restored = AnimationPlan.Create("walk");

            // Act
            restored.SetState(state);

            // Assert
            Assert.AreEqual(savedTime, restored.CurrentPath.PathElapsedTime, "The path elapsed time must be restored");
            Assert.AreEqual(plan.CurrentPath.Playing, restored.CurrentPath.Playing, "The playing state must be restored");
        }

        /// <summary>
        /// SetState with more states than paths must skip the extra ones without throwing
        /// </summary>
        [TestMethod()]
        public void SetState_WithExtraStates_ShouldNotThrow()
        {
            // Arrange
            var plan = AnimationPlan.Create("walk");

            // Act
            plan.SetState(new IGameState[3]);

            // Assert
            Assert.AreEqual("walk", plan.CurrentPath.CurrentItem.ClipName, "The plan must keep its only path");
        }

        /// <summary>
        /// The resources updated event must invoke subscribed handlers
        /// </summary>
        [TestMethod()]
        public void OnResourcesUpdated_ShouldInvokeHandler()
        {
            // Arrange
            var fake = new FakeSkinningData(1f, 0);
            int calls = 0;
            fake.OnResourcesUpdated += (_, _) => calls++;

            // Act
            fake.RaiseResourcesUpdated();

            // Assert
            Assert.AreEqual(1, calls, "The handler must be invoked exactly once");
        }
    }
}