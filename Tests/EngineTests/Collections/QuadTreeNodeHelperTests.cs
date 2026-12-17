using Engine.Collections;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace EngineTests.Collections
{
    [ExcludeFromCodeCoverage]
    [TestClass]
    [OSCondition(OperatingSystems.Windows)]
    public class QuadTreeNodeHelperTests
    {
        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
        }

        static MethodInfo HelperMethod(string name)
        {
            Type helperType = typeof(QuadTree).Assembly
                .GetType("Engine.Collections.Helpers.QuadTreeNodeHelper`1")!;
            Type helper = helperType.MakeGenericType(typeof(QuadTreeNode));
            return helper.GetMethod(name)!;
        }

        [TestMethod]
        public void TestNullNodeGuards()
        {
            Assert.IsEmpty((BoundingBox[])HelperMethod("GetBoundingBoxes").Invoke(null, [null, 0]));
            Assert.IsEmpty((QuadTreeNode[])HelperMethod("GetLeafNodes").Invoke(null, [null]));
            Assert.IsNull(HelperMethod("GetNodeAtPosition").Invoke(null, [null, Vector3.Zero]));
            Assert.IsNull(HelperMethod("GetClosestNodeAtPosition").Invoke(null, [null, Vector3.Zero]));
            Assert.AreEqual(-1, HelperMethod("GetMaxLevel").Invoke(null, [null]));
        }

        [TestMethod]
        public void TestGetMaxLevelOnTree()
        {
            BoundingBox bbox = new();
            QuadTreeOptions options = new(2);

            QuadTree q = new(bbox, options);

            Assert.AreEqual(2, HelperMethod("GetMaxLevel").Invoke(null, [q.Root]));
            Assert.AreEqual(2, HelperMethod("GetMaxLevel").Invoke(null, [q.Root.TopLeftChild]));
            Assert.AreEqual(2, HelperMethod("GetMaxLevel").Invoke(null, [q.Root.TopLeftChild.TopLeftChild]));
        }
    }
}