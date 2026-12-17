using Engine;
using Engine.Animation;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace EngineTests.Animation
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class AnimationControllerTests
    {
        private static (AnimationController controller, Mock<ISkinningData> skinning) CreateController(params (string clip, float duration)[] clips)
        {
            var skinning = new Mock<ISkinningData>();
            foreach (var (clip, duration) in clips)
            {
                skinning.Setup(s => s.GetClipIndex(clip)).Returns(0);
                skinning.Setup(s => s.GetClipDuration(0)).Returns(duration);
            }

            var useSkinning = new Mock<IUseSkinningData>();
            useSkinning.Setup(u => u.SkinningData).Returns(skinning.Object);

            return (new AnimationController(useSkinning.Object), skinning);
        }

        /// <summary>
        /// CalcAnimationPlan without skinning data must return an empty plan
        /// </summary>
        [TestMethod()]
        public void CalcAnimationPlan_WithoutSkinningData_ShouldReturnEmptyPlan()
        {
            // Arrange
            var useSkinning = new Mock<IUseSkinningData>();
            useSkinning.Setup(u => u.SkinningData).Returns((ISkinningData)null);
            var controller = new AnimationController(useSkinning.Object);

            // Act
            var plan = controller.CalcAnimationPlan("walk", 2f);

            // Assert
            Assert.IsFalse(plan.Any(), "The plan must be empty without skinning data");
        }

        /// <summary>
        /// CalcAnimationPlan with a clip covering the plan must scale the time delta
        /// </summary>
        [TestMethod()]
        public void CalcAnimationPlan_WhenClipCoversPlan_ShouldScaleTimeDelta()
        {
            // Arrange
            var (controller, _) = CreateController(("walk", 4f));

            // Act
            var plan = controller.CalcAnimationPlan("walk", 2f);

            // Assert
            Assert.AreEqual(0.5f, plan.CurrentPath.CurrentItem.TimeDelta, "The time delta must be the plan over clip ratio");
        }

        /// <summary>
        /// CalcAnimationPlan with a shorter clip must repeat it to cover the plan
        /// </summary>
        [TestMethod()]
        public void CalcAnimationPlan_WhenClipShorter_ShouldRepeat()
        {
            // Arrange
            var (controller, _) = CreateController(("walk", 2f));

            // Act
            var plan = controller.CalcAnimationPlan("walk", 5f);

            // Assert
            Assert.AreEqual(5, plan.CurrentPath.CurrentItem.Repeats, "The clip must repeat to cover the plan time");
        }

        /// <summary>
        /// AppendPlan without skinning data must be ignored
        /// </summary>
        [TestMethod()]
        public void AppendPlan_WithoutSkinningData_ShouldBeIgnored()
        {
            // Arrange
            var useSkinning = new Mock<IUseSkinningData>();
            useSkinning.Setup(u => u.SkinningData).Returns((ISkinningData)null);
            var controller = new AnimationController(useSkinning.Object);

            // Act
            controller.AppendPlan(AnimationPlan.Create("walk"));

            // Assert
            Assert.IsFalse(controller.GetCurrentPlan().Any(), "The plan must stay empty without skinning data");
        }

        /// <summary>
        /// AppendPlan with an empty plan must be ignored
        /// </summary>
        [TestMethod()]
        public void AppendPlan_WithEmptyPlan_ShouldBeIgnored()
        {
            // Arrange
            var (controller, _) = CreateController(("walk", 2f));

            // Act
            controller.AppendPlan(new AnimationPlan());

            // Assert
            Assert.IsFalse(controller.GetCurrentPlan().Any(), "An empty plan must not be appended");
        }

        /// <summary>
        /// ReplacePlan must set the new plan as current
        /// </summary>
        [TestMethod()]
        public void ReplacePlan_ShouldSetCurrentPlan()
        {
            // Arrange
            var (controller, _) = CreateController(("walk", 2f));

            // Act
            controller.ReplacePlan(AnimationPlan.Create("walk"));

            // Assert
            Assert.AreEqual("walk", controller.GetCurrentPlan().CurrentPath.CurrentItem.ClipName, "The current plan must carry the clip");
        }

        /// <summary>
        /// AppendPlan must add the plan as the next path
        /// </summary>
        [TestMethod()]
        public void AppendPlan_ShouldAddNextPath()
        {
            // Arrange
            var (controller, _) = CreateController(("walk", 2f), ("run", 2f));
            controller.ReplacePlan(AnimationPlan.Create("walk"));

            // Act
            controller.AppendPlan(AnimationPlan.Create("run"));

            // Assert
            Assert.AreEqual("run", controller.GetCurrentPlan().NextPath.CurrentItem.ClipName, "The appended plan must be the next path");
        }

        /// <summary>
        /// TransitionToPlan must set the transition plan and reset the interpolation
        /// </summary>
        [TestMethod()]
        public void TransitionToPlan_ShouldSetTransitionPlan()
        {
            // Arrange
            var (controller, _) = CreateController(("walk", 2f), ("run", 2f));
            controller.ReplacePlan(AnimationPlan.Create("walk"));

            // Act
            controller.TransitionToPlan(AnimationPlan.Create("run"));

            // Assert
            Assert.IsTrue(controller.GetTransitionPlan().Any(), "The transition plan must be set");
            Assert.AreEqual(0f, controller.TransitionInterpolationAmount, "The interpolation must start at zero");
        }

        /// <summary>
        /// Update without activation must initialize the plan without advancing
        /// </summary>
        [TestMethod()]
        public void Update_WithoutActive_ShouldInitializePlan()
        {
            // Arrange
            var (controller, _) = CreateController(("walk", 2f));
            controller.ReplacePlan(AnimationPlan.Create("walk"));

            // Act
            controller.Update(1f);

            // Assert
            Assert.IsTrue(controller.GetCurrentPlan().Initialized, "The plan must be initialized");
            Assert.AreEqual(0f, controller.TransitionInterpolationAmount, "The interpolation must stay at zero");
        }

        /// <summary>
        /// Start must activate the controller and seek the current path
        /// </summary>
        [TestMethod()]
        public void Start_ShouldActivateAndSeek()
        {
            // Arrange
            var (controller, _) = CreateController(("walk", 2f));
            controller.ReplacePlan(AnimationPlan.Create("walk"));

            // Act
            controller.Start(2f);

            // Assert
            Assert.AreEqual(2f, controller.GetCurrentPlan().CurrentPath.PathElapsedTime, "The current path must seek the start time");
        }

        /// <summary>
        /// Stop must pause the controller and seek the current path
        /// </summary>
        [TestMethod()]
        public void Stop_ShouldPauseAndSeek()
        {
            // Arrange
            var (controller, _) = CreateController(("walk", 2f));
            controller.ReplacePlan(AnimationPlan.Create("walk"));
            controller.Start();

            // Act
            controller.Stop(3f);

            // Assert
            Assert.AreEqual(3f, controller.GetCurrentPlan().CurrentPath.PathElapsedTime, "The current path must seek the stop time");
            Assert.IsFalse(controller.Playing, "The controller must not play after stopping");
        }

        /// <summary>
        /// Update with a full transition must commit the transition as current plan
        /// </summary>
        [TestMethod()]
        public void Update_WithFullTransition_ShouldCommitTransition()
        {
            // Arrange
            var (controller, _) = CreateController(("walk", 2f), ("run", 2f));
            controller.ReplacePlan(AnimationPlan.Create("walk"));
            controller.Start();
            controller.TransitionToPlan(AnimationPlan.Create("run"));

            // Act
            controller.Update(1f);

            // Assert
            Assert.AreEqual("run", controller.GetCurrentPlan().CurrentPath.CurrentItem.ClipName, "The transition must become the current plan");
            Assert.AreEqual(0f, controller.TransitionInterpolationAmount, "The interpolation must reset after committing");
            Assert.IsFalse(controller.GetTransitionPlan().Any(), "The transition plan must be cleared");
        }

        /// <summary>
        /// Update over the last path must fire the path changed and plan ending events
        /// </summary>
        [TestMethod()]
        public void Update_OverLastPath_ShouldFireEvents()
        {
            // Arrange
            var (controller, _) = CreateController(("walk", 2f), ("run", 2f));
            var pathChangedFired = false;
            var planEndingFired = false;
            controller.PathChanged += (_, _) => pathChangedFired = true;
            controller.PlanEnding += (_, _) => planEndingFired = true;

            var paths = new AnimationPath[]
            {
                new("walk"),
                new("run"),
            };
            controller.ReplacePlan(new AnimationPlan(paths));
            controller.Start();

            // Act
            controller.Update(3f);

            // Assert
            Assert.IsTrue(pathChangedFired, "The path changed event must fire when moving to the next path");
            Assert.IsTrue(planEndingFired, "The plan ending event must fire at the end");
        }

        /// <summary>
        /// GetState and SetState must restore the controller time delta
        /// </summary>
        [TestMethod()]
        public void State_ShouldRestoreTimeDelta()
        {
            // Arrange
            var (controller, _) = CreateController(("walk", 2f));
            controller.ReplacePlan(AnimationPlan.Create("walk"));
            controller.TimeDelta = 2f;
            var state = controller.GetState();

            var (restored, _) = CreateController(("walk", 2f));
            restored.ReplacePlan(AnimationPlan.Create("walk"));

            // Act
            restored.SetState(state);

            // Assert
            Assert.AreEqual(2f, restored.TimeDelta, "The time delta must be restored");
        }

        /// <summary>
        /// GetCurrentPose without skinning data must return an empty pose
        /// </summary>
        [TestMethod()]
        public void GetCurrentPose_WithoutSkinningData_ShouldReturnEmpty()
        {
            // Arrange
            var useSkinning = new Mock<IUseSkinningData>();
            useSkinning.Setup(u => u.SkinningData).Returns((ISkinningData)null);
            var controller = new AnimationController(useSkinning.Object);

            // Act
            var pose = controller.GetCurrentPose();

            // Assert
            Assert.IsEmpty(pose, "The pose must be empty without skinning data");
        }

        /// <summary>
        /// ToString must report inactivity for a controller without paths
        /// </summary>
        [TestMethod()]
        public void ToString_WithoutPaths_ShouldReportInactive()
        {
            // Arrange
            var (controller, _) = CreateController(("walk", 2f));

            // Act + Assert
            Assert.AreEqual("Inactive", controller.ToString(), "A controller without paths must be inactive");
        }

        /// <summary>
        /// Offsets must expose the plan and transition palette offsets
        /// </summary>
        [TestMethod()]
        public void Offsets_ShouldExposePlanOffsets()
        {
            // Arrange
            var (controller, _) = CreateController(("walk", 2f));

            // Act + Assert
            Assert.AreEqual(0u, controller.AnimationOffset, "The plan offset must start at zero");
            Assert.AreEqual(0u, controller.TransitionOffset, "The transition offset must start at zero");
        }

        /// <summary>
        /// CalcAnimationPlan with a fractional time must split the repeats
        /// </summary>
        [TestMethod()]
        public void CalcAnimationPlan_WithFractionalTime_ShouldSplitRepeats()
        {
            // Arrange
            var (controller, _) = CreateController(("walk", 2f));

            // Act
            var plan = controller.CalcAnimationPlan("walk", 2.5f);

            // Assert
            Assert.AreEqual(2, plan.CurrentPath.CurrentItem.Repeats, "The repeats must be adjusted to the fractional time");
            Assert.AreEqual(1.25f, plan.CurrentPath.CurrentItem.TimeDelta, "The loop delta must split the plan time over the repeats");
        }

        /// <summary>
        /// ReplacePlan over an existing plan must replace the current plan
        /// </summary>
        [TestMethod()]
        public void ReplacePlan_WithExistingPlan_ShouldReplaceCurrent()
        {
            // Arrange
            var (controller, _) = CreateController(("walk", 2f), ("run", 2f));
            controller.ReplacePlan(AnimationPlan.Create("walk"));

            // Act
            controller.ReplacePlan(AnimationPlan.Create("run"));

            // Assert
            Assert.AreEqual("run", controller.GetCurrentPlan().CurrentPath.CurrentItem.ClipName, "The new plan must replace the current one");
        }

        /// <summary>
        /// Update without skinning data must return without advancing
        /// </summary>
        [TestMethod()]
        public void Update_WithoutSkinningData_ShouldNotAdvance()
        {
            // Arrange
            var useSkinning = new Mock<IUseSkinningData>();
            useSkinning.Setup(u => u.SkinningData).Returns((ISkinningData)null);
            var controller = new AnimationController(useSkinning.Object);

            // Act
            controller.ReplacePlan(AnimationPlan.Create("walk"));
            controller.Start();
            controller.Update(1f);

            // Assert
            Assert.IsFalse(controller.GetCurrentPlan().Any(), "The plan must stay ignored without skinning data");
            Assert.IsFalse(controller.Playing, "The controller must not play without skinning data");
        }

        /// <summary>
        /// Update with zero elapsed time must not advance the plan
        /// </summary>
        [TestMethod()]
        public void Update_WithZeroElapsed_ShouldNotAdvance()
        {
            // Arrange
            var (controller, _) = CreateController(("walk", 2f));
            controller.ReplacePlan(AnimationPlan.Create("walk"));
            controller.Start();

            // Act
            controller.Update(0f);

            // Assert
            Assert.AreEqual(0f, controller.GetCurrentPlan().CurrentPath.PathElapsedTime, "Zero elapsed time must not advance the plan");
        }

        /// <summary>
        /// Update must fire PathUpdated when the item index changes inside the path
        /// </summary>
        [TestMethod()]
        public void Update_ShouldFirePathUpdated()
        {
            // Arrange
            var (controller, _) = CreateController(("walk", 1f));
            var path = new AnimationPath();
            path.Add("walk");
            path.Add("walk");
            controller.ReplacePlan(new AnimationPlan([path]));
            controller.Start();
            AnimationControllerEventArgs args = null;
            controller.PathUpdated += (_, e) => args = e;

            // Act
            controller.Update(1.5f);

            // Assert
            Assert.IsNotNull(args, "PathUpdated must fire when the item index changes");
            Assert.IsFalse(args.IsTransition, "The main plan update must not be a transition");
            Assert.AreEqual(0, args.CurrentIndex, "The event must carry the current path index");
        }

        /// <summary>
        /// Update must fire AnimationOffsetChanged when the palette offset changes
        /// </summary>
        [TestMethod()]
        public void Update_ShouldFireAnimationOffsetChanged()
        {
            // Arrange
            var useSkinning = new Mock<IUseSkinningData>();
            useSkinning.Setup(u => u.SkinningData).Returns(new TestSkinningData(1f, 42));
            var controller = new AnimationController(useSkinning.Object);
            controller.ReplacePlan(AnimationPlan.Create("walk"));
            controller.Start();
            AnimationControllerEventArgs args = null;
            controller.AnimationOffsetChanged += (_, e) => args = e;

            // Act
            controller.Update(0.5f);

            // Assert
            Assert.IsNotNull(args, "AnimationOffsetChanged must fire when the offset changes");
            Assert.AreEqual(42u, args.CurrentOffset, "The event must carry the new offset");
            Assert.AreEqual(42u, controller.AnimationOffset, "The controller must expose the new offset");
        }

        /// <summary>
        /// Start with a plan must append it and start playback at the given time
        /// </summary>
        [TestMethod()]
        public void Start_WithPlan_ShouldAppendAndStart()
        {
            // Arrange
            var (controller, _) = CreateController(("walk", 2f));

            // Act
            controller.Start(AnimationPlan.Create("walk"), 1f);

            // Assert
            Assert.IsTrue(controller.GetCurrentPlan().Any(), "The plan must be appended");
            Assert.AreEqual(1f, controller.GetCurrentPlan().CurrentPath.PathElapsedTime, "The playback must start at the given time");
        }

        /// <summary>
        /// Pause and Resume must control whether updates advance the plan
        /// </summary>
        [TestMethod()]
        public void PauseAndResume_ShouldControlUpdateAdvancement()
        {
            // Arrange
            var (controller, _) = CreateController(("walk", 2f));
            controller.ReplacePlan(AnimationPlan.Create("walk"));
            controller.Start();

            // Act
            controller.Pause();
            controller.Update(1f);

            // Assert
            Assert.AreEqual(0f, controller.GetCurrentPlan().CurrentPath.PathElapsedTime, "Paused updates must not advance the plan");

            // Act
            controller.Resume();
            controller.Update(1f);

            // Assert
            Assert.AreEqual(1f, controller.GetCurrentPlan().CurrentPath.PathElapsedTime, "Resumed updates must advance the plan");
        }

        /// <summary>
        /// SetState with a foreign state type must be ignored
        /// </summary>
        [TestMethod()]
        public void SetState_WithWrongStateType_ShouldBeIgnored()
        {
            // Arrange
            var (controller, _) = CreateController(("walk", 2f));

            // Act
            controller.SetState(new AnimationPathState());

            // Assert
            Assert.AreEqual(1f, controller.TimeDelta, "The time delta must stay untouched");
            Assert.IsFalse(controller.Playing, "The controller must not start playing");
        }

        /// <summary>
        /// ToString must describe the current paths and the transition when present
        /// </summary>
        [TestMethod()]
        public void ToString_WithPlanAndTransition_ShouldDescribePaths()
        {
            // Arrange
            var (controller, _) = CreateController(("walk", 2f), ("run", 2f));
            controller.ReplacePlan(AnimationPlan.Create("walk"));

            // Act
            string withoutTransition = controller.ToString();

            // Assert
            Assert.Contains("walk", withoutTransition, "The current path must be described");
            Assert.DoesNotContain("Transition to", withoutTransition, "No transition must be described");

            // Act
            controller.TransitionToPlan(AnimationPlan.Create("run"));
            string withTransition = controller.ToString();

            // Assert
            Assert.Contains("Transition to", withTransition, "The transition must be described");
        }
    }
}