using Engine.Common;
using Engine.PathFinding.RecastNavigation;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Linq;

namespace Engine.PathFinding.RecastNavigationTests
{
    /// <summary>
    /// Test class for SimplePath unit tests
    /// </summary>
    [TestClass]
    public sealed class SimplePathTests
    {
        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
        }

        /// <summary>
        /// A default path starts empty.
        /// </summary>
        [TestMethod]
        public void Constructor_Default_StartsEmpty()
        {
            var path = new SimplePath();

            Assert.AreEqual(0, path.Count);
            Assert.AreEqual(0, path.Start);
            Assert.AreEqual(0, path.End);
        }

        /// <summary>
        /// A non-positive max size is rejected.
        /// </summary>
        [TestMethod]
        public void Constructor_NonPositive_Throws()
        {
            Assert.ThrowsExactly<ArgumentException>(() => new SimplePath(0));
            Assert.ThrowsExactly<ArgumentException>(() => new SimplePath(-5));
        }

        /// <summary>
        /// Add appends references until the maximum is reached, then refuses more.
        /// </summary>
        [TestMethod]
        public void Add_AppendsUntilFull()
        {
            var path = new SimplePath(2);

            Assert.IsTrue(path.Add(1));
            Assert.IsTrue(path.Add(2));
            Assert.IsFalse(path.Add(3));

            Assert.AreEqual(2, path.Count);
            Assert.AreEqual(1, path.Start);
            Assert.AreEqual(2, path.End);
        }

        /// <summary>
        /// GetPath returns a copy of the current references.
        /// </summary>
        [TestMethod]
        public void GetPath_ReturnsCopy()
        {
            var path = new SimplePath();
            path.StartPath(7);
            path.Add(8);

            int[] got = path.GetPath();

            Assert.HasCount(2, got);
            Assert.AreEqual(7, got[0]);
            Assert.AreEqual(8, got[1]);
        }

        /// <summary>
        /// StartPath with a single reference sets count to one.
        /// </summary>
        [TestMethod]
        public void StartPath_Single_SetsOne()
        {
            var path = new SimplePath();
            path.StartPath(4);

            Assert.AreEqual(1, path.Count);
            Assert.AreEqual(4, path.Start);
            Assert.AreEqual(4, path.End);
        }

        /// <summary>
        /// StartPath with a list clamps to the maximum size.
        /// </summary>
        [TestMethod]
        public void StartPath_List_ClampsToMax()
        {
            var path = new SimplePath(3);
            path.StartPath([1, 2, 3, 4, 5]);

            Assert.AreEqual(3, path.Count);
            Assert.AreEqual(1, path.Start);
            Assert.AreEqual(3, path.End);
        }

        /// <summary>
        /// StartPath with an explicit size uses only that many references.
        /// </summary>
        [TestMethod]
        public void StartPath_ListWithSize_UsesGivenSize()
        {
            var path = new SimplePath(5);
            path.StartPath([1, 2, 3, 4], 2);

            Assert.AreEqual(2, path.Count);
            Assert.AreEqual(1, path.Start);
            Assert.AreEqual(2, path.End);
        }

        /// <summary>
        /// Merge prepends the list and removes a trackback when neighbours match.
        /// </summary>
        [TestMethod]
        public void Merge_RemovesTrackback()
        {
            var path = new SimplePath();
            path.StartPath([1]);
            path.Merge([1, 2]);

            Assert.AreEqual(1, path.Count);
            Assert.AreEqual(1, path.GetPath()[0]);
        }

        /// <summary>
        /// Merge prepends the list when there is no trackback.
        /// </summary>
        [TestMethod]
        public void Merge_PrependsWithoutTrackback()
        {
            var path = new SimplePath();
            path.StartPath([1, 2]);
            path.Merge([3]);

            int[] got = path.GetPath();

            Assert.HasCount(3, got);
            Assert.AreEqual(3, got[0]);
            Assert.AreEqual(1, got[1]);
            Assert.AreEqual(2, got[2]);
        }

        /// <summary>
        /// Cut removes leading references by the given offset.
        /// </summary>
        [TestMethod]
        public void Cut_ShiftsReferencesLeft()
        {
            var path = new SimplePath();
            path.StartPath([1, 2, 3, 4]);
            path.Cut(1);

            int[] got = path.GetPath();

            Assert.HasCount(3, got);
            Assert.AreEqual(1, got[0]);
            Assert.AreEqual(3, got[1]);
            Assert.AreEqual(4, got[2]);
        }

        /// <summary>
        /// Prune removes references before the given position.
        /// </summary>
        [TestMethod]
        public void Prune_RemovesBeforePosition()
        {
            var path = new SimplePath();
            path.StartPath([1, 2, 3, 4, 5]);
            path.Prune(2);

            int[] got = path.GetPath();

            Assert.HasCount(3, got);
            Assert.AreEqual(3, got[0]);
            Assert.AreEqual(5, got[2]);
        }

        /// <summary>
        /// FixStart with a short path expands it to three references.
        /// </summary>
        [TestMethod]
        public void FixStart_ShortPath_ExpandsToThree()
        {
            var path = new SimplePath();
            path.StartPath([1, 2]);
            path.FixStart(9);

            int[] got = path.GetPath();

            Assert.AreEqual(3, path.Count);
            Assert.AreEqual(9, got[0]);
            Assert.AreEqual(0, got[1]);
            Assert.AreEqual(0, got[2]);
        }

        /// <summary>
        /// FixStart with a long path only replaces the first reference.
        /// </summary>
        [TestMethod]
        public void FixStart_LongPath_ReplacesFirst()
        {
            var path = new SimplePath();
            path.StartPath([1, 2, 3, 4]);
            path.FixStart(9);

            int[] got = path.GetPath();

            Assert.AreEqual(4, path.Count);
            Assert.AreEqual(9, got[0]);
            Assert.AreEqual(0, got[1]);
        }

        /// <summary>
        /// SetLength changes the count directly.
        /// </summary>
        [TestMethod]
        public void SetLength_ChangesCount()
        {
            var path = new SimplePath();
            path.StartPath([1, 2, 3]);
            path.SetLength(2);

            Assert.AreEqual(2, path.Count);
        }

        /// <summary>
        /// Clear resets the count to zero.
        /// </summary>
        [TestMethod]
        public void Clear_ResetsCount()
        {
            var path = new SimplePath();
            path.StartPath([1, 2]);
            path.Clear();

            Assert.AreEqual(0, path.Count);
            Assert.AreEqual(0, path.Start);
            Assert.AreEqual(0, path.End);
        }

        /// <summary>
        /// Copy with zero max duplicates the whole path.
        /// </summary>
        [TestMethod]
        public void Copy_ZeroMax_Duplicates()
        {
            var path = new SimplePath();
            path.StartPath([1, 2, 3]);

            var copy = path.Copy();

            Assert.AreEqual(3, copy.Count);
            Assert.AreEqual(1, copy.Start);
            Assert.AreEqual(3, copy.End);
        }

        /// <summary>
        /// Copy truncates when the count exceeds the requested max.
        /// </summary>
        [TestMethod]
        public void Copy_TruncatesWhenCountExceedsMax()
        {
            var path = new SimplePath();
            path.StartPath([1, 2, 3, 4]);

            var copy = path.Copy(2);

            Assert.AreEqual(2, copy.Count);
            Assert.AreEqual(1, copy.Start);
            Assert.AreEqual(2, copy.End);
        }

        /// <summary>
        /// Copy keeps the count when it is below the requested max.
        /// </summary>
        [TestMethod]
        public void Copy_KeepsCountWhenBelowMax()
        {
            var path = new SimplePath();
            path.StartPath([1, 2]);

            var copy = path.Copy(5);

            Assert.AreEqual(2, copy.Count);
        }

        /// <summary>
        /// ToString reports start, end and step count.
        /// </summary>
        [TestMethod]
        public void ToString_Formats()
        {
            var path = new SimplePath();
            path.StartPath([1, 2]);

            Assert.AreEqual("1=>2. 2 steps.", path.ToString());
        }

        /// <summary>
        /// FixupCorridor leaves the path unchanged when there is no intersection.
        /// </summary>
        [TestMethod]
        public void FixupCorridor_NoIntersection_Unchanged()
        {
            var path = new SimplePath();
            path.StartPath([1, 2]);
            var visited = new SimplePath();
            visited.StartPath([3, 4]);

            SimplePath.FixupCorridor(path, visited);

            Assert.AreEqual(2, path.Count);
            Assert.AreEqual(1, path.Start);
        }

        /// <summary>
        /// FixupCorridor concatenates the visited path at the intersection.
        /// </summary>
        [TestMethod]
        public void FixupCorridor_Intersection_Concatenates()
        {
            var path = new SimplePath();
            path.StartPath([1, 2, 3, 4]);
            var visited = new SimplePath();
            visited.StartPath([4]);

            SimplePath.FixupCorridor(path, visited);

            Assert.AreEqual(1, path.Count);
            Assert.AreEqual(4, path.Start);
        }

        /// <summary>
        /// MergeCorridorStartMoved prepends the reversed visited path.
        /// </summary>
        [TestMethod]
        public void MergeCorridorStartMoved_PrependsReversedVisited()
        {
            var path = new SimplePath();
            path.StartPath([1, 2, 3]);
            var visited = new SimplePath();
            visited.StartPath([3, 4, 5]);

            SimplePath.MergeCorridorStartMoved(path, visited);

            int[] got = path.GetPath();

            Assert.AreEqual(3, path.Count);
            Assert.AreEqual(5, got[0]);
            Assert.AreEqual(3, got[2]);
        }

        /// <summary>
        /// MergeCorridorStartShortcut returns early when the visited offset is zero.
        /// </summary>
        [TestMethod]
        public void MergeCorridorStartShortcut_ZeroOffset_Returns()
        {
            var path = new SimplePath();
            path.StartPath([1, 2, 3]);
            var visited = new SimplePath();
            visited.StartPath([3, 4, 5]);

            SimplePath.MergeCorridorStartShortcut(path, visited);

            Assert.AreEqual(3, path.Count);
            Assert.AreEqual(1, path.Start);
        }

        /// <summary>
        /// MergeCorridorStartShortcut prepends visited when the offset is positive.
        /// </summary>
        [TestMethod]
        public void MergeCorridorStartShortcut_PositiveOffset_Prepends()
        {
            var path = new SimplePath();
            path.StartPath([1, 2, 3, 4, 5]);
            var visited = new SimplePath();
            visited.StartPath([2, 3, 4]);

            SimplePath.MergeCorridorStartShortcut(path, visited);

            int[] got = path.GetPath();

            Assert.AreEqual(4, path.Count);
            Assert.AreEqual(2, got[0]);
            Assert.AreEqual(5, got[3]);
        }

        /// <summary>
        /// MergeCorridorEndMoved appends the visited path after the intersection.
        /// </summary>
        [TestMethod]
        public void MergeCorridorEndMoved_AppendsVisited()
        {
            var path = new SimplePath();
            path.StartPath([1, 2, 3, 4]);
            var visited = new SimplePath();
            visited.StartPath([3, 4, 5]);

            SimplePath.MergeCorridorEndMoved(path, visited);

            Assert.AreEqual(5, path.Count);
            Assert.AreEqual(1, path.Start);
            Assert.AreEqual(4, path.GetPath()[3]);
        }

        /// <summary>
        /// FixupShortcuts returns early for paths shorter than three references.
        /// </summary>
        [TestMethod]
        public void FixupShortcuts_ShortPath_Returns()
        {
            var path = new SimplePath();
            path.StartPath([1, 2]);

            SimplePath.FixupShortcuts(path, null);

            Assert.AreEqual(2, path.Count);
        }

        /// <summary>
        /// FixupShortcuts runs the shortcut search against a real nav mesh without crashing.
        /// </summary>
        [TestMethod]
        public void FixupShortcuts_WithNavMesh_Runs()
        {
            var plane = GeometryUtil.CreateXZPlane(10, 10, 0);
            var triangles = GeometryUtil.ComputeTriangleList(plane.Vertices, plane.Indices);
            var settings = BuildSettings.CreateDefault();
            var input = new InputGeometry(() => triangles);
            var description = new PathFinderDescription(settings, input, [GraphAgentType.Default]);

            var built = description.BuildAsync(TestContext.CancellationToken).GetAwaiter().GetResult() as Graph;
            Assert.IsNotNull(built);
            using var graph = built;
            var query = graph.CreateAgentQuery(GraphAgentType.Default);
            var navMesh = query.GetAttachedNavMesh();

            var tile = navMesh.Tiles.FirstOrDefault(t => t.GetPolys().Length > 0);
            Assert.IsNotNull(tile);
            int validRef = navMesh.GetTileRef(tile);
            Assert.IsTrue(navMesh.IsValidPolyRef(validRef));

            var path = new SimplePath();
            path.StartPath([validRef, validRef, validRef, validRef]);

            SimplePath.FixupShortcuts(path, query);

            Assert.AreEqual(4, path.Count);
        }
    }
}