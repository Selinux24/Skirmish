using Engine;
using Engine.Animation;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace EngineTests.Animation
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class AnimationPathTests
    {
        private static Mock<ISkinningData> CreateSkinningData(string clipName, float duration)
        {
            var mock = new Mock<ISkinningData>();
            mock.Setup(s => s.GetClipIndex(clipName)).Returns(0);
            mock.Setup(s => s.GetClipDuration(0)).Returns(duration);
            return mock;
        }

        /// <summary>
        /// An empty path must expose zero duration and no current item
        /// </summary>
        [TestMethod()]
        public void Constructor_Empty_ShouldExposeEmptyState()
        {
            // Act
            var path = new AnimationPath();

            // Assert
            Assert.AreEqual(0, path.TotalDuration, "An empty path must have zero duration");
            Assert.IsNull(path.CurrentItem, "An empty path must have no current item");
            Assert.IsTrue(path.Playing, "A fresh path must be playing");
            Assert.AreEqual(0, path.PathElapsedTime, "The elapsed time must start at zero");
        }

        /// <summary>
        /// The name constructor must add a single item with the given clip name
        /// </summary>
        [TestMethod()]
        public void Constructor_WithPathItemName_ShouldAddItem()
        {
            // Act
            var path = new AnimationPath("walk");

            // Assert
            Assert.IsNotNull(path.CurrentItem, "The path must have a current item");
            Assert.AreEqual("walk", path.CurrentItem.ClipName, "The clip name must be set");
        }

        /// <summary>
        /// SetTime must set the elapsed time and resume playing
        /// </summary>
        [TestMethod()]
        public void SetTime_ShouldSetTimeAndResumePlaying()
        {
            // Arrange
            var path = new AnimationPath("walk");

            // Act
            path.SetTime(3f);

            // Assert
            Assert.AreEqual(3f, path.PathElapsedTime, "The elapsed time must be set");
            Assert.IsTrue(path.Playing, "The path must be playing");
        }

        /// <summary>
        /// Add must append an item and invalidate the update flag
        /// </summary>
        [TestMethod()]
        public void Add_ShouldAppendItemAndInvalidateUpdate()
        {
            // Arrange
            var skData = CreateSkinningData("walk", 2f);
            var path = new AnimationPath();
            path.UpdateItems(skData.Object);
            path.Add("walk");

            // Act + Assert
            Assert.IsFalse(path.Updated, "Adding an item must invalidate the update flag");
            Assert.AreEqual(1, path.CurrentItem.Repeats, "The added item must not repeat");
            Assert.IsFalse(path.CurrentItem.Loop, "The added item must not loop");
        }

        /// <summary>
        /// AddRepeat must configure the repeats on the item
        /// </summary>
        [TestMethod()]
        public void AddRepeat_ShouldSetRepeats()
        {
            // Act
            var path = new AnimationPath();
            path.AddRepeat("walk", 3);

            // Assert
            Assert.AreEqual(3, path.CurrentItem.Repeats, "The repeats must be set");
        }

        /// <summary>
        /// AddLoop must configure the loop on the item
        /// </summary>
        [TestMethod()]
        public void AddLoop_ShouldSetLoop()
        {
            // Act
            var path = new AnimationPath();
            path.AddLoop("walk");

            // Assert
            Assert.IsTrue(path.CurrentItem.Loop, "The item must loop");
        }

        /// <summary>
        /// UpdateItems must load the clip duration and flag the update once
        /// </summary>
        [TestMethod()]
        public void UpdateItems_ShouldLoadClipDuration()
        {
            // Arrange
            var skData = CreateSkinningData("walk", 2f);
            var path = new AnimationPath("walk");

            // Act
            path.UpdateItems(skData.Object);

            // Assert
            Assert.IsTrue(path.Updated, "The path must be flagged as updated");
            Assert.AreEqual(2f, path.CurrentItem.Duration, "The item duration must come from the clip");
            Assert.AreEqual(2f, path.TotalDuration, "The total duration must reflect the clip duration");
        }

        /// <summary>
        /// UpdateItems with null skinning data must not update
        /// </summary>
        [TestMethod()]
        public void UpdateItems_WithNull_ShouldNotUpdate()
        {
            // Arrange
            var path = new AnimationPath("walk");

            // Act
            path.UpdateItems(null);

            // Assert
            Assert.IsFalse(path.Updated, "A null skinning data must not flag the update");
        }

        /// <summary>
        /// UpdateItems must run only once when the flag is set
        /// </summary>
        [TestMethod()]
        public void UpdateItems_ShouldRunOnlyOnce()
        {
            // Arrange
            var mock = CreateSkinningData("walk", 2f);
            var path = new AnimationPath("walk");

            // Act
            path.UpdateItems(mock.Object);
            path.UpdateItems(mock.Object);

            // Assert
            mock.Verify(s => s.GetClipIndex("walk"), Times.Once, "The clip lookup must run only once");
        }

        /// <summary>
        /// End must remove the items after the current one and end the current item
        /// </summary>
        [TestMethod()]
        public void End_ShouldRemoveFollowingItems()
        {
            // Arrange
            var skData = CreateSkinningData("walk", 2f);
            var path = new AnimationPath("walk");
            path.AddLoop("run");
            path.UpdateItems(skData.Object);

            // Act
            path.End();

            // Assert
            Assert.IsFalse(path.CurrentItem.Loop, "The current item must end without loop");
            Assert.AreEqual(1, path.CurrentItem.Repeats, "The current item must end with a single repeat");
            Assert.AreEqual(2f, path.TotalDuration, "The following items must be removed");
        }

        /// <summary>
        /// Integrate must ignore a null skinning data
        /// </summary>
        [TestMethod()]
        public void Integrate_WithNull_ShouldReturnFalse()
        {
            // Arrange
            var path = new AnimationPath("walk");

            // Act
            var indexChanged = path.Integrate(null, 1f, out bool atEnd);

            // Assert
            Assert.IsFalse(indexChanged, "A null skinning data must not change the index");
            Assert.IsFalse(atEnd, "A null skinning data must not end the path");
        }

        /// <summary>
        /// Integrate with zero elapsed time must not advance
        /// </summary>
        [TestMethod()]
        public void Integrate_WithZeroElapsed_ShouldNotAdvance()
        {
            // Arrange
            var skData = CreateSkinningData("walk", 2f);
            var path = new AnimationPath("walk");
            path.UpdateItems(skData.Object);

            // Act
            var indexChanged = path.Integrate(skData.Object, 0f, out bool atEnd);

            // Assert
            Assert.IsFalse(indexChanged, "A zero elapsed must not change the index");
            Assert.AreEqual(0f, path.PathElapsedTime, "A zero elapsed must not advance the time");
            Assert.IsFalse(atEnd, "A zero elapsed must not end the path");
        }

        /// <summary>
        /// Integrate inside the item duration must keep the path playing
        /// </summary>
        [TestMethod()]
        public void Integrate_InsideItem_ShouldKeepPlaying()
        {
            // Arrange
            var skData = CreateSkinningData("walk", 2f);
            var path = new AnimationPath("walk");

            // Act
            var indexChanged = path.Integrate(skData.Object, 1f, out bool atEnd);

            // Assert
            Assert.IsFalse(indexChanged, "The item index must not change inside the item");
            Assert.IsTrue(path.Playing, "The path must keep playing inside the item");
            Assert.AreEqual(1f, path.PathItemInterpolationValue, "The interpolation must match the elapsed time");
            Assert.IsFalse(atEnd, "The path must not be at end inside the item");
        }

        /// <summary>
        /// Integrate beyond the last item must end the path
        /// </summary>
        [TestMethod()]
        public void Integrate_PastLastItem_ShouldEndPath()
        {
            // Arrange
            var skData = CreateSkinningData("walk", 2f);
            var path = new AnimationPath("walk");

            // Act
            path.Integrate(skData.Object, 5f, out bool atEnd);

            // Assert
            Assert.IsTrue(atEnd, "The path must be at end past the last item");
            Assert.IsFalse(path.Playing, "The path must stop playing at end");
        }

        /// <summary>
        /// Integrate over a looping item must keep the path playing
        /// </summary>
        [TestMethod()]
        public void Integrate_LoopItem_ShouldKeepPlaying()
        {
            // Arrange
            var skData = CreateSkinningData("walk", 2f);
            var path = new AnimationPath();
            path.AddLoop("walk");

            // Act
            path.Integrate(skData.Object, 5f, out bool atEnd);

            // Assert
            Assert.IsFalse(atEnd, "A looping item must never end the path");
            Assert.IsTrue(path.Playing, "The path must keep playing on a loop");
            Assert.AreEqual(1f, path.PathItemInterpolationValue, "The interpolation must wrap modulo the duration");
        }

        /// <summary>
        /// The partial interpolation must wrap modulo the item duration
        /// </summary>
        [TestMethod()]
        public void PartialInterpolation_ShouldWrapModuloDuration()
        {
            // Arrange
            var skData = CreateSkinningData("walk", 2f);
            var path = new AnimationPath();
            path.AddLoop("walk");

            // Act
            path.Integrate(skData.Object, 3f, out _);

            // Assert
            Assert.AreEqual(1f, path.PartialPathItemInterpolationValue, "The partial interpolation must wrap modulo the duration");
        }

        /// <summary>
        /// GetItemList must format the items with the expected pattern
        /// </summary>
        [TestMethod()]
        public void GetItemList_ShouldFormatItems()
        {
            // Arrange
            var path = new AnimationPath();
            path.Add("walk");
            path.AddLoop("run");
            path.AddRepeat("idle", 3);

            // Act
            var list = path.GetItemList();

            // Assert
            var expected = string.Join(" => ", [
                $"walk x t{1f:0.00}",
                $"run.Loop x t{1f:0.00}",
                $"idle.R3 x t{1f:0.00}",
            ]);
            Assert.AreEqual(expected, list, "The item list must follow the expected format");
        }

        /// <summary>
        /// Clone must copy the name and the state without sharing items
        /// </summary>
        [TestMethod()]
        public void Clone_ShouldCopyState()
        {
            // Arrange
            var path = new AnimationPath("walk")
            {
                Name = "patrol"
            };
            path.SetTime(2f);

            // Act
            var clone = path.Clone();
            clone.SetTime(5f);

            // Assert
            Assert.AreEqual("patrol", clone.Name, "The clone must keep the name");
            Assert.AreEqual(2f, path.PathElapsedTime, "The original time must not change");
            Assert.AreEqual(5f, clone.PathElapsedTime, "The clone time must be independent");
        }

        /// <summary>
        /// GetState and SetState must round trip the path state
        /// </summary>
        [TestMethod()]
        public void State_ShouldRoundTrip()
        {
            // Arrange
            var skData = CreateSkinningData("walk", 2f);
            var path = new AnimationPath("walk");
            path.AddLoop("run");
            path.UpdateItems(skData.Object);
            path.Integrate(skData.Object, 1.5f, out _);

            var state = path.GetState();
            var restored = new AnimationPath();
            restored.Add("walk");
            restored.AddLoop("run");

            // Act
            restored.SetState(state);

            // Assert
            var stateInfo = (AnimationPathState)state;
            Assert.HasCount(2, stateInfo.PathItems, "The state must carry both items");
            Assert.AreEqual(path.TotalDuration, restored.TotalDuration, "The restored durations must match");
            Assert.AreEqual(path.PathElapsedTime, restored.PathElapsedTime, "The restored elapsed time must match");
        }

        /// <summary>
        /// SetState with a wrong state type must not change the path
        /// </summary>
        [TestMethod()]
        public void SetState_WithWrongType_ShouldNotChange()
        {
            // Arrange
            var path = new AnimationPath("walk");
            path.SetTime(1f);

            // Act
            path.SetState(new AnimationPathItemState());

            // Assert
            Assert.AreEqual(1f, path.PathElapsedTime, "The elapsed time must not change on a default state");
        }

        /// <summary>
        /// ConnectTo with an empty path must return an empty path
        /// </summary>
        [TestMethod()]
        public void ConnectTo_WithEmptyPath_ShouldReturnEmpty()
        {
            // Act
            var result = AnimationPath.ConnectTo(null, new AnimationPath());

            // Assert
            Assert.IsNull(result.CurrentItem, "Connecting an empty path must return an empty path");
        }

        /// <summary>
        /// ToString must describe the empty path with the fallback name
        /// </summary>
        [TestMethod()]
        public void ToString_EmptyPath_ShouldUseFallbackName()
        {
            // Act
            var text = new AnimationPath().ToString();

            // Assert
            Assert.Contains("NoName", text, "The fallback name must be used");
            Assert.Contains("0 items.", text, "The item count must be shown");
        }

        /// <summary>
        /// ToString must describe a playing path with interpolation
        /// </summary>
        [TestMethod()]
        public void ToString_NonLoopItem_ShouldShowInterpolation()
        {
            // Arrange
            var skData = CreateSkinningData("walk", 2f);
            var path = new AnimationPath("walk");

            // Act
            path.Integrate(skData.Object, 1f, out _);

            // Assert
            Assert.Contains("Interpolation:", path.ToString(), "The interpolation must be shown");
        }

        /// <summary>
        /// ToString must describe a looping path with the total interpolation
        /// </summary>
        [TestMethod()]
        public void ToString_LoopItem_ShouldShowTotalInterpolation()
        {
            // Arrange
            var path = new AnimationPath();
            path.AddLoop("walk");

            // Act
            var text = path.ToString();

            // Assert
            Assert.Contains(" of ", text, "The loop item must show the total interpolation");
            Assert.Contains("Item:", text, "The current item must be shown");
        }

        /// <summary>
        /// ConnectTo with items must clone the path and update its items
        /// </summary>
        [TestMethod()]
        public void ConnectTo_WithItems_ShouldCloneAndUpdateItems()
        {
            // Arrange
            var skData = CreateSkinningData("walk", 2f);
            var path = new AnimationPath();
            path.Add("walk");

            // Act
            var connected = AnimationPath.ConnectTo(skData.Object, path);

            // Assert
            Assert.IsNotNull(connected, "The connected path must not be null");
            Assert.AreEqual("walk", connected.CurrentItem.ClipName, "The clip name must be preserved");
            Assert.IsGreaterThan(0f, connected.TotalDuration, "The items must be updated with the clip duration");
        }

        /// <summary>
        /// End on a fresh empty path must return without throwing
        /// </summary>
        [TestMethod()]
        public void End_OnFreshEmptyPath_ShouldNotThrow()
        {
            // Arrange
            var path = new AnimationPath();

            // Act
            path.End();

            // Assert
            Assert.AreEqual(0f, path.PathElapsedTime, "The elapsed time must stay at zero");
            Assert.IsNull(path.CurrentItem, "The path must stay empty");
        }

        /// <summary>
        /// End with a negative current index must return without throwing
        /// </summary>
        [TestMethod()]
        public void End_WithNegativeCurrentIndex_ShouldNotThrow()
        {
            // Arrange
            var path = new AnimationPath("walk");
            path.SetState(new AnimationPathState { CurrentIndex = -1 });

            // Act
            path.End();

            // Assert
            Assert.AreEqual(-1, ((AnimationPathState)path.GetState()).CurrentIndex, "The current index must stay untouched");
        }

        /// <summary>
        /// Integrate with a zero duration item must not find the time and keep playing
        /// </summary>
        [TestMethod()]
        public void Integrate_WithZeroDurationItem_ShouldKeepPlaying()
        {
            // Arrange
            var skData = CreateSkinningData("walk", 0f);
            var path = new AnimationPath();
            path.Add("walk");

            // Act
            var changed = path.Integrate(skData.Object, 0.5f, out bool atEnd);

            // Assert
            Assert.IsFalse(atEnd, "A zero duration item must not end the path");
            Assert.IsFalse(changed, "The item index must not change");
            Assert.AreEqual(0.5f, path.PathElapsedTime, "The elapsed time must advance");
        }
    }
}