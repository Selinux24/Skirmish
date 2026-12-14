using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Engine.PathFinding.RecastNavigationTests.Detour
{
    [TestClass]
    public sealed class StraightPathTests
    {
        private static Vector3 At(float x) => new(x, 0, 0);

        [TestMethod]
        public void Constructor_DefaultCapacity_FillsUpTo256Vertices()
        {
            var path = new StraightPath();

            for (int i = 0; i < 256; i++)
            {
                Assert.IsTrue(path.Append(At(i), StraightPathFlagTypes.DT_STRAIGHTPATH_START, i));
            }

            Assert.IsFalse(path.Append(At(256), StraightPathFlagTypes.DT_STRAIGHTPATH_START, 256));
            Assert.AreEqual(256, path.Count);
        }

        [TestMethod]
        public void Append_StoresVerticesFlagsAndRefs()
        {
            var path = new StraightPath(4);

            Assert.IsTrue(path.Append(At(0f), StraightPathFlagTypes.DT_STRAIGHTPATH_START, 1));
            Assert.IsTrue(path.Append(At(1f), StraightPathFlagTypes.DT_STRAIGHTPATH_END, 2));

            Assert.AreEqual(2, path.Count);
            Assert.AreEqual(0f, path.StartPath.X);
            Assert.AreEqual(1f, path.EndPath.X);
            Assert.AreEqual(StraightPathFlagTypes.DT_STRAIGHTPATH_START, path.StartFlags);
            Assert.AreEqual(StraightPathFlagTypes.DT_STRAIGHTPATH_END, path.EndFlags);
            Assert.AreEqual(1, path.StartRef);
            Assert.AreEqual(2, path.EndRef);

            Assert.HasCount(2, path.GetPath());
            Assert.HasCount(2, path.GetFlags());
            Assert.HasCount(2, path.GetRefs());

            Assert.AreEqual(1f, path.GetPathPosition(1).X);
            Assert.AreEqual(StraightPathFlagTypes.DT_STRAIGHTPATH_END, path.GetFlag(1));
            Assert.AreEqual(2, path.GetRef(1));
        }

        [TestMethod]
        public void Append_FullBuffer_Rejected()
        {
            var path = new StraightPath(2);

            Assert.IsTrue(path.Append(At(0f), StraightPathFlagTypes.DT_STRAIGHTPATH_START, 1));
            Assert.IsTrue(path.Append(At(1f), StraightPathFlagTypes.DT_STRAIGHTPATH_END, 2));
            Assert.IsFalse(path.Append(At(2f), StraightPathFlagTypes.DT_STRAIGHTPATH_END, 3));

            Assert.AreEqual(2, path.Count);
            Assert.AreEqual(2, path.EndRef);
        }

        [TestMethod]
        public void SetFlags_SetRef_UpdateExistingEntries()
        {
            var path = new StraightPath(2);
            path.Append(At(0f), StraightPathFlagTypes.DT_STRAIGHTPATH_START, 1);

            path.SetFlags(0, StraightPathFlagTypes.DT_STRAIGHTPATH_OFFMESH_CONNECTION);
            path.SetRef(0, 9);

            Assert.AreEqual(StraightPathFlagTypes.DT_STRAIGHTPATH_OFFMESH_CONNECTION, path.GetFlag(0));
            Assert.AreEqual(9, path.GetRef(0));
        }

        [TestMethod]
        public void AppendVertex_NewVertex_ReturnsInProgress()
        {
            var path = new StraightPath(8);

            Assert.AreEqual(Status.DT_IN_PROGRESS, path.AppendVertex(At(0f), StraightPathFlagTypes.DT_STRAIGHTPATH_START, 1, 8));

            Assert.AreEqual(1, path.Count);
            Assert.AreEqual(1, path.StartRef);
            Assert.AreEqual(StraightPathFlagTypes.DT_STRAIGHTPATH_START, path.StartFlags);
        }

        [TestMethod]
        public void AppendVertex_EndVertex_ReturnsSuccess()
        {
            var path = new StraightPath(8);

            Assert.AreEqual(Status.DT_SUCCESS, path.AppendVertex(At(0f), StraightPathFlagTypes.DT_STRAIGHTPATH_END, 1, 8));

            Assert.AreEqual(1, path.Count);
            Assert.AreEqual(StraightPathFlagTypes.DT_STRAIGHTPATH_END, path.EndFlags);
            Assert.AreEqual(1, path.EndRef);
        }

        [TestMethod]
        public void AppendVertex_DuplicateVertex_UpdatesFlagsAndRef()
        {
            var path = new StraightPath(8);
            path.AppendVertex(At(0f), StraightPathFlagTypes.DT_STRAIGHTPATH_START, 1, 8);

            Assert.AreEqual(Status.DT_IN_PROGRESS, path.AppendVertex(At(0f), StraightPathFlagTypes.DT_STRAIGHTPATH_OFFMESH_CONNECTION, 7, 8));

            // The vertex was not appended again, only its metadata was updated.
            Assert.AreEqual(1, path.Count);
            Assert.AreEqual(StraightPathFlagTypes.DT_STRAIGHTPATH_OFFMESH_CONNECTION, path.StartFlags);
            Assert.AreEqual(7, path.StartRef);
        }

        [TestMethod]
        public void AppendVertex_BufferFull_ReturnsBufferTooSmall()
        {
            var path = new StraightPath(8);

            Status status = path.AppendVertex(At(0f), StraightPathFlagTypes.DT_STRAIGHTPATH_START, 1, 1);

            Assert.IsTrue(status.HasFlag(Status.DT_SUCCESS));
            Assert.IsTrue(status.HasFlag(Status.DT_BUFFER_TOO_SMALL));
            Assert.AreEqual(1, path.Count);
        }

        [TestMethod]
        public void Copy_IsIndependentFromSource()
        {
            var path = new StraightPath(4);
            path.Append(At(0f), StraightPathFlagTypes.DT_STRAIGHTPATH_START, 1);
            path.Append(At(1f), StraightPathFlagTypes.DT_STRAIGHTPATH_END, 2);

            var copy = path.Copy();

            Assert.AreEqual(2, copy.Count);
            Assert.AreEqual(1f, copy.EndPath.X);
            Assert.HasCount(2, copy.GetPath());

            copy.SetFlags(0, StraightPathFlagTypes.DT_STRAIGHTPATH_END);
            Assert.AreEqual(StraightPathFlagTypes.DT_STRAIGHTPATH_END, copy.GetFlag(0));
            Assert.AreEqual(StraightPathFlagTypes.DT_STRAIGHTPATH_START, path.GetFlag(0));
        }

        [TestMethod]
        public void RemoveFirst_ShiftsTheRemainingVertices()
        {
            var path = new StraightPath(4);
            path.Append(At(0f), StraightPathFlagTypes.DT_STRAIGHTPATH_START, 1);
            path.Append(At(1f), StraightPathFlagTypes.DT_STRAIGHTPATH_START, 2);
            path.Append(At(2f), StraightPathFlagTypes.DT_STRAIGHTPATH_END, 3);

            path.RemoveFirst();

            Assert.AreEqual(2, path.Count);
            Assert.AreEqual(1f, path.StartPath.X);
            Assert.AreEqual(2, path.StartRef);
            Assert.AreEqual(StraightPathFlagTypes.DT_STRAIGHTPATH_END, path.EndFlags);
            Assert.AreEqual(3, path.EndRef);
            Assert.HasCount(2, path.GetPath());
        }

        [TestMethod]
        public void RemoveFirst_LastVertex_EmptiesPath()
        {
            var path = new StraightPath(4);
            path.Append(At(0f), StraightPathFlagTypes.DT_STRAIGHTPATH_START, 1);

            path.RemoveFirst();

            Assert.AreEqual(0, path.Count);
            Assert.IsEmpty(path.GetPath());
        }

        [TestMethod]
        public void PruneAndClear_TruncateCount()
        {
            var path = new StraightPath(4);
            path.Append(At(0f), StraightPathFlagTypes.DT_STRAIGHTPATH_START, 1);
            path.Append(At(1f), StraightPathFlagTypes.DT_STRAIGHTPATH_START, 2);
            path.Append(At(2f), StraightPathFlagTypes.DT_STRAIGHTPATH_END, 3);

            path.Prune(1);
            Assert.AreEqual(1, path.Count);
            Assert.HasCount(1, path.GetPath());
            Assert.AreEqual(1, path.EndRef);

            path.Clear();
            Assert.AreEqual(0, path.Count);
            Assert.IsEmpty(path.GetPath());
        }
    }
}