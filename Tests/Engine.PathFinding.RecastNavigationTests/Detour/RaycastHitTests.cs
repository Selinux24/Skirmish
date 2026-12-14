using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace Engine.PathFinding.RecastNavigationTests.Detour
{
    [TestClass]
    public class RaycastHitTests
    {
        [TestMethod]
        public void NewInstance_HasNeutralValues()
        {
            var hit = new RaycastHit();

            Assert.AreEqual(0f, hit.T);
            Assert.AreEqual(0f, hit.HitNormal.X);
            Assert.AreEqual(0f, hit.HitNormal.Y);
            Assert.AreEqual(0f, hit.HitNormal.Z);
            Assert.AreEqual(0, hit.HitEdgeIndex);
            Assert.AreEqual(0, hit.MaxPath);
            Assert.AreEqual(0f, hit.PathCost);
            Assert.AreEqual(0, hit.PrevReference);
            Assert.AreEqual(0, hit.PathCount);
            Assert.IsEmpty(hit.GetPath());
        }

        [TestMethod]
        public void Properties_RoundTrip()
        {
            var hit = new RaycastHit
            {
                T = 1.5f,
                HitNormal = new Vector3(0f, 1f, 0f),
                HitEdgeIndex = 3,
                MaxPath = 8,
                PathCost = 2.5f,
                PrevReference = 42,
            };

            Assert.AreEqual(1.5f, hit.T);
            Assert.AreEqual(0f, hit.HitNormal.X);
            Assert.AreEqual(1f, hit.HitNormal.Y);
            Assert.AreEqual(0f, hit.HitNormal.Z);
            Assert.AreEqual(3, hit.HitEdgeIndex);
            Assert.AreEqual(8, hit.MaxPath);
            Assert.AreEqual(2.5f, hit.PathCost);
            Assert.AreEqual(42, hit.PrevReference);
        }

        [TestMethod]
        public void Add_AppendsReferencesInOrder()
        {
            var hit = new RaycastHit();

            hit.Add(7);
            hit.Add(9);

            Assert.AreEqual(2, hit.PathCount);
            Assert.AreSequenceEqual([7, 9], hit.GetPath());
        }

        [TestMethod]
        public void GetPath_ReturnsCopyNotInternalList()
        {
            var hit = new RaycastHit();
            hit.Add(1);

            int[] copy = hit.GetPath();
            copy[0] = 99;

            Assert.AreEqual(1, hit.PathCount);
            Assert.AreSequenceEqual([1], hit.GetPath());
        }

        [TestMethod]
        public void PrepareHitData_WithinCapacity_StoresRefAndAdvancesCounter()
        {
            var hit = new RaycastHit
            {
                MaxPath = 4,
                T = 0.5f,
            };

            int n = 0;
            var cur = new TileRef { Ref = 11 };

            Assert.IsTrue(hit.PrepareHitData(ref n, cur, 2f, 3));

            Assert.AreEqual(1, n);
            Assert.AreEqual(2f, hit.T);
            Assert.AreEqual(3, hit.HitEdgeIndex);
            Assert.AreEqual(1, hit.PathCount);
            Assert.AreSequenceEqual([11], hit.GetPath());
        }

        [TestMethod]
        public void PrepareHitData_KeepsLargerT()
        {
            var hit = new RaycastHit
            {
                MaxPath = 4,
                T = 5f,
            };

            int n = 0;

            Assert.IsTrue(hit.PrepareHitData(ref n, new TileRef { Ref = 1 }, 1f, 0));

            Assert.AreEqual(5f, hit.T);
            Assert.AreEqual(0, hit.HitEdgeIndex);
        }

        [TestMethod]
        public void PrepareHitData_OverCapacity_DoesNotStoreRef()
        {
            var hit = new RaycastHit { MaxPath = 2 };
            hit.Add(1);
            hit.Add(2);

            int n = 2;

            Assert.IsFalse(hit.PrepareHitData(ref n, new TileRef { Ref = 3 }, 1f, 4));

            Assert.AreEqual(2, n);
            Assert.AreEqual(4, hit.HitEdgeIndex);
            Assert.AreEqual(2, hit.PathCount);
            Assert.AreSequenceEqual([1, 2], hit.GetPath());
        }

        [TestMethod]
        public void Cut_TruncatesToLength()
        {
            var hit = new RaycastHit();
            hit.Add(1);
            hit.Add(2);
            hit.Add(3);

            hit.Cut(2);

            Assert.AreEqual(2, hit.PathCount);
            Assert.AreSequenceEqual([1, 2], hit.GetPath());
        }

        [TestMethod]
        public void Cut_DoesNothingWhenListIsShorterOrEqual()
        {
            var hit = new RaycastHit();
            hit.Add(1);

            hit.Cut(5);
            Assert.AreSequenceEqual([1], hit.GetPath());

            hit.Cut(1);
            Assert.AreSequenceEqual([1], hit.GetPath());
        }

        [TestMethod]
        public void CreateSimplePath_CopiesVisitedReferences()
        {
            var hit = new RaycastHit { MaxPath = 4 };
            hit.Add(1);
            hit.Add(2);
            hit.Add(3);

            SimplePath path = hit.CreateSimplePath();

            Assert.AreEqual(3, path.Count);
            Assert.AreEqual(1, path.Start);
            Assert.AreEqual(3, path.End);
        }

        [TestMethod]
        public void CreateSimplePath_EmptyHit_YieldsEmptyPath()
        {
            var hit = new RaycastHit { MaxPath = 3 };

            SimplePath path = hit.CreateSimplePath();

            Assert.AreEqual(0, path.Count);
        }

        [TestMethod]
        public void CreateSimplePath_InvalidMaxPath_Throws()
        {
            var hit = new RaycastHit();

            Assert.ThrowsExactly<ArgumentException>(() => hit.CreateSimplePath());
        }
    }
}