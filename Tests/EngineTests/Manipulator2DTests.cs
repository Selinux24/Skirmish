using Engine;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;

namespace EngineTests
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public sealed class Manipulator2DTests
    {
        const float Tolerance = 1e-3f;

        static Game game;

        static Mock<IGameTime> MockTime(float elapsedSeconds)
        {
            var time = new Mock<IGameTime>();
            time.SetupAllProperties();
            time.Setup(x => x.ElapsedSeconds).Returns(elapsedSeconds);

            return time;
        }

        static Manipulator2D CreateManipulator()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device and the form, so it is built once and reused
            game ??= new Game("Manipulator2D unit testing game");

            return new Manipulator2D(game);
        }

        static void AssertVec(Vector2 expected, Vector2 actual)
        {
            Assert.AreEqual(expected.X, actual.X, Tolerance, "The X component must match");
            Assert.AreEqual(expected.Y, actual.Y, Tolerance, "The Y component must match");
        }

        static void AssertMatrix(Matrix4x4 expected, Matrix4x4 actual, string message)
        {
            Assert.IsTrue(
                Matrix4x4.NearEqual(expected, actual, Tolerance),
                $"{message}.{Environment.NewLine}expected:{Environment.NewLine}{expected}{Environment.NewLine}actual:{Environment.NewLine}{actual}");
        }

        [TestMethod]
        public void NewManipulator_HasIdentityTransforms()
        {
            var manipulator = CreateManipulator();

            AssertVec(Vector2.One, manipulator.Size);
            AssertVec(Vector2.Zero, manipulator.Position);
            AssertVec(Vector2.One, manipulator.Scale);
            Assert.AreEqual(0f, manipulator.Rotation, Tolerance);
            Assert.AreEqual(1f, manipulator.LinearVelocity, Tolerance);
            Assert.AreEqual(Matrix4x4.Identity, manipulator.SizeTransform);
            Assert.AreEqual(Matrix4x4.Identity, manipulator.SpriteTransform);
            Assert.AreEqual(Matrix4x4.Identity, manipulator.LocalTransform);
        }

        [TestMethod]
        public void Setters_StoreTheRequestedValues()
        {
            var manipulator = CreateManipulator();

            manipulator.SetSize(10f, 20f);
            manipulator.SetPosition(5f, 6f);
            manipulator.SetScale(2f);
            manipulator.SetRotation(1.5f);
            manipulator.LinearVelocity = 3f;

            AssertVec(new Vector2(10f, 20f), manipulator.Size);
            AssertVec(new Vector2(5f, 6f), manipulator.Position);
            AssertVec(new Vector2(2f, 2f), manipulator.Scale);
            Assert.AreEqual(1.5f, manipulator.Rotation, Tolerance);
            Assert.AreEqual(3f, manipulator.LinearVelocity, Tolerance);
        }

        [TestMethod]
        public void SetOverloads_AcceptVectors()
        {
            var manipulator = CreateManipulator();

            manipulator.SetSize(new Vector2(4f, 8f));
            manipulator.SetPosition(new Vector2(1f, 2f));
            manipulator.SetScale(new Vector2(3f, 4f));

            AssertVec(new Vector2(4f, 8f), manipulator.Size);
            AssertVec(new Vector2(1f, 2f), manipulator.Position);
            AssertVec(new Vector2(3f, 4f), manipulator.Scale);
        }

        [TestMethod]
        public void Update2D_BuildsTheSizeAndSpriteTransforms()
        {
            var manipulator = CreateManipulator();
            manipulator.SetSize(2f, 4f);
            manipulator.SetPosition(1f, 1f);
            manipulator.SetScale(2f);

            manipulator.Update2D(null);

            manipulator.SetScale(3f, 4f);
            AssertVec(new Vector2(3f, 4f), manipulator.Scale);

            AssertMatrix(Matrix4x4.Scaling(new Vector3(2f, 4f, 0f)), manipulator.SizeTransform, "The size transform must scale by the size");
            AssertMatrix(
                Matrix4x4.Transformation2D(Vector2.Zero, 0f, new Vector2(2f, 2f), Vector2.Zero, 0f, game.Form.ToScreenSpace(new Vector2(2f, 3f))),
                manipulator.SpriteTransform,
                "The sprite transform must scale and translate without a parent");
            Assert.AreEqual(manipulator.SizeTransform * manipulator.SpriteTransform, manipulator.LocalTransform);
        }

        [TestMethod]
        public void Update2D_WithParent_AimsThePivotToTheParent()
        {
            var manipulator = CreateManipulator();
            manipulator.SetPosition(4f, 4f);
            manipulator.SetScale(3f);
            manipulator.SetRotation(0.7f);

            Vector2 parent = new(1f, 2f);
            manipulator.Update2D(parent);

            Vector2 localScrPosition = game.Form.ToScreenSpace(new Vector2(4.5f, 4.5f));
            Vector2 pivot = game.Form.ToScreenSpace(parent) - localScrPosition;

            //The scaling rotation stays at zero, as the manipulator does; the uniform scale makes the
            //matrix invariant under it, so comparing bit for bit would depend on the build
            AssertMatrix(
                Matrix4x4.Transformation2D(pivot, 0f, new Vector2(3f, 3f), pivot, 0.7f, localScrPosition),
                manipulator.SpriteTransform,
                "The sprite transform must aim the pivot to the parent");
        }

        [TestMethod]
        public void Update2D_WithRotationAndParent_ShiftsTheSpriteTransform()
        {
            //The pivot only affects the matrix when the sprite is rotated
            var manipulator = CreateManipulator();
            manipulator.SetRotation(0.5f);

            manipulator.Update2D(null);
            Matrix4x4 withoutParent = manipulator.SpriteTransform;

            manipulator.SetRotation(0.5f);
            manipulator.Update2D(new Vector2(100f, 100f));
            Matrix4x4 withParent = manipulator.SpriteTransform;

            Assert.AreNotEqual(withoutParent, withParent);
            Assert.AreEqual(manipulator.SizeTransform * withParent, manipulator.LocalTransform);
        }

        [TestMethod]
        public void Update2D_SecondCallIsSkippedUntilASetterRuns()
        {
            var manipulator = CreateManipulator();
            manipulator.SetPosition(1f, 1f);

            manipulator.Update2D(null);
            Matrix4x4 first = manipulator.LocalTransform;

            //No setter runs in between, so the internals stay clean and the transform is reused
            manipulator.Update2D(null);

            Assert.AreEqual(first, manipulator.LocalTransform);

            manipulator.SetPosition(9f, 9f);
            manipulator.Update2D(null);

            Assert.AreNotEqual(first, manipulator.LocalTransform);
        }

        [TestMethod]
        public void MoveMethods_UseTheElapsedTimeAndTheLinearVelocity()
        {
            var manipulator = CreateManipulator();
            manipulator.LinearVelocity = 2f;
            var gameTime = MockTime(0.5f).Object;

            manipulator.MoveRight(gameTime);
            AssertVec(new Vector2(1f, 0f), manipulator.Position);

            manipulator.MoveLeft(gameTime);
            AssertVec(Vector2.Zero, manipulator.Position);

            manipulator.MoveUp(gameTime);
            AssertVec(new Vector2(0f, 1f), manipulator.Position);

            manipulator.MoveDown(gameTime);
            AssertVec(Vector2.Zero, manipulator.Position);
        }

        [TestMethod]
        public void MoveMethodsWithDistance_ScalesTheDisplacement()
        {
            var manipulator = CreateManipulator();
            var gameTime = MockTime(1f).Object;

            manipulator.MoveRight(gameTime, 4f);
            AssertVec(new Vector2(4f, 0f), manipulator.Position);

            manipulator.MoveDown(gameTime, 3f);
            AssertVec(new Vector2(4f, -3f), manipulator.Position);
        }

        [TestMethod]
        public void ToString_DescribesBothTransforms()
        {
            var manipulator = CreateManipulator();

            string text = manipulator.ToString();

            Assert.Contains("Size:", text);
            Assert.Contains("Sprite:", text);
        }
    }
}