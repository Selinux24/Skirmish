using Engine;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;

namespace EngineTests
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class CameraTests
    {
        const float Tolerance = 1e-3f;

        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
        }

        static void AssertVec(Vector3 expected, Vector3 actual)
        {
            Assert.AreEqual(expected.X, actual.X, Tolerance, $"X mismatch: expected {expected.X}, got {actual.X}");
            Assert.AreEqual(expected.Y, actual.Y, Tolerance, $"Y mismatch: expected {expected.Y}, got {actual.Y}");
            Assert.AreEqual(expected.Z, actual.Z, Tolerance, $"Z mismatch: expected {expected.Z}, got {actual.Z}");
        }

        static IGameTime Time(float elapsedSeconds)
        {
            var mock = new Mock<IGameTime>();
            mock.Setup(t => t.ElapsedSeconds).Returns(elapsedSeconds);
            mock.Setup(t => t.ElapsedTime).Returns(TimeSpan.FromSeconds(elapsedSeconds));
            return mock.Object;
        }

        #region Factory methods

        [TestMethod]
        public void CreateFree_SetsFreeModePositionAndInterest()
        {
            var cam = Camera.CreateFree(new Vector3(1, 2, 3), new Vector3(4, 5, 6), 800, 600);
            cam.Update(Time(0.1f));

            AssertVec(new Vector3(1, 2, 3), cam.Position);
            AssertVec(new Vector3(4, 5, 6), cam.Interest);
            Assert.AreEqual(CameraModes.Free, cam.Mode);
            Assert.AreEqual(800f, ((CameraState)cam.GetState()).ViewportWidth, Tolerance);
        }

        [TestMethod]
        public void CreateIsometric_SetsIsometricMode()
        {
            var cam = Camera.CreateIsometric(IsometricAxis.NE, new Vector3(0, 0, 0), 50f, 800, 600);

            Assert.AreEqual(CameraModes.FreeIsometric, cam.Mode);
            Assert.AreEqual(IsometricAxis.NE, cam.GetState() is CameraState s ? s.IsometricAxis : IsometricAxis.NW);
        }

        [TestMethod]
        public void CreateOrtho_Vector_SetsOrthoMode()
        {
            var cam = Camera.CreateOrtho(new Vector3(0, 10, 0), Vector3.Zero, 800, 600);

            Assert.AreEqual(CameraModes.Ortho, cam.Mode);
            AssertVec(new Vector3(0, 10, 0), cam.GetNextPosition());
        }

        [TestMethod]
        public void CreateMirrored_ReflectsAboutPlane()
        {
            var source = Camera.CreateFree(new Vector3(1, 2, 3), new Vector3(4, 5, 6), 800, 600);
            source.Update(Time(0.1f));

            var mirror = Camera.CreateMirrored(source, 0f);

            AssertVec(new Vector3(1, -2, 3), mirror.Position);
            AssertVec(new Vector3(4, -5, 6), mirror.Interest);
            Assert.AreEqual(source.Projection, mirror.Projection);
            //The mirrored camera carries its reflection plane (used to clip submerged geometry); a normal camera has clipping disabled
            Assert.AreEqual(0f, mirror.MirrorPlaneY);
            Assert.AreEqual(float.NegativeInfinity, source.MirrorPlaneY);
        }

        [TestMethod]
        public void CreateMirrored_ReversesViewWindingAndKeepsRightAxis()
        {
            var source = Camera.CreateFree(new Vector3(1, 2, 3), new Vector3(4, 5, 6), 800, 600);
            source.Update(Time(0.1f));

            var mirror = Camera.CreateMirrored(source, 0f);

            //View * plane reflection reverses the determinant sign, so winding IS reversed and the
            //reflection pass culls front faces. The horizontal mirror never flips left/right: the
            //right axis x component keeps its sign
            float srcDet = source.View.Determinant();
            float mirrorDet = mirror.View.Determinant();
            Assert.IsGreaterThan(1e-4f, Math.Abs(srcDet), $"Source view determinant too small: {srcDet}");
            Assert.AreEqual(-Math.Sign(srcDet), Math.Sign(mirrorDet), $"Winding not reversed: src={srcDet}, mirror={mirrorDet}");
            Assert.AreEqual(source.View.M11, mirror.View.M11, "Right axis x was flipped by the mirror view");
        }

        [TestMethod]
        public void CreateOrtho_BoundingBox_SetsOrthoMode()
        {
            var area = new BoundingBox(new Vector3(-5, -5, -5), new Vector3(5, 5, 5));
            var cam = Camera.CreateOrtho(area, 2f, 800, 600);

            Assert.AreEqual(CameraModes.Ortho, cam.Mode);
            // eyePosition Y = area.Size.Y + nearPlane = 10 + 2 = 12 (stored as next position)
            Assert.AreEqual(12f, cam.GetNextPosition().Y, Tolerance);
        }

        #endregion

        #region Properties across modes

        [TestMethod]
        public void Forward_DependsOnMode()
        {
            var free = Camera.CreateFree(Vector3.Zero, new Vector3(0, 0, 1), 800, 600);
            free.Update(Time(0f));
            AssertVec(new Vector3(0, 0, 1), free.Forward);

            var iso = Camera.CreateIsometric(IsometricAxis.NW, Vector3.Zero, 50f, 800, 600);
            AssertVec(new Vector3(-1, 0, -1), iso.Forward);

            var fp = Camera.CreateFree(Vector3.Zero, new Vector3(0, 0, 1), 800, 600);
            fp.Mode = CameraModes.FirstPerson;
            // FirstPerson forward is flattened direction (Y removed, normalized)
            Assert.AreEqual(0f, fp.Forward.Y, Tolerance);
        }

        [TestMethod]
        public void Backward_Left_Right_Up_Down_DependOnMode()
        {
            var free = Camera.CreateFree(Vector3.Zero, new Vector3(0, 0, 1), 800, 600);
            AssertVec(-free.Forward, free.Backward);
            AssertVec(Vector3.Cross(free.Forward, Vector3.Up), free.Left);
            AssertVec(-free.Left, free.Right);

            var iso = Camera.CreateIsometric(IsometricAxis.NW, Vector3.Zero, 50f, 800, 600);
            AssertVec(new Vector3(1, 0, 1), iso.Backward);
            AssertVec(new Vector3(1, 0, -1), iso.Left);
            AssertVec(new Vector3(-1, 0, 1), iso.Right);
            AssertVec(new Vector3(0, 1, 0), iso.Up);
            AssertVec(new Vector3(0, -1, 0), iso.Down);
        }

        [TestMethod]
        public void Direction_Rotation_Scaling_Velocity_Getters()
        {
            var cam = Camera.CreateFree(Vector3.Zero, new Vector3(0, 0, 10), 800, 600);
            cam.Update(Time(0f));

            AssertVec(new Vector3(0, 0, 1), cam.Direction);
            Assert.AreEqual(Vector3.One, cam.Scaling);
            AssertVec(Vector3.Zero, cam.Velocity);
            Assert.IsInstanceOfType<Quaternion>(cam.Rotation);
        }

        [TestMethod]
        public void LocalAndGlobalTransformReturnViewProjection()
        {
            var cam = Camera.CreateFree(Vector3.Zero, new Vector3(0, 0, 1), 800, 600);
            cam.Update(Time(0.1f));

            Assert.AreEqual(cam.ViewProjection, cam.LocalTransform);
            Assert.AreEqual(cam.ViewProjection, cam.GlobalTransform);
        }

        [TestMethod]
        public void LensProperties_SetterUpdatesValue()
        {
            var cam = Camera.CreateFree(Vector3.Zero, new Vector3(0, 0, 1), 800, 600);

            cam.FieldOfView = 0.9f;
            cam.NearPlaneDistance = 2f;
            cam.FarPlaneDistance = 500f;
            cam.AspectRelation = 1.5f;

            Assert.AreEqual(0.9f, cam.FieldOfView, Tolerance);
            Assert.AreEqual(2f, cam.NearPlaneDistance, Tolerance);
            Assert.AreEqual(500f, cam.FarPlaneDistance, Tolerance);
            Assert.AreEqual(1.5f, cam.AspectRelation, Tolerance);
        }

        [TestMethod]
        public void ModeSetter_TransitionsToEachMode()
        {
            var cam = Camera.CreateFree(Vector3.Zero, new Vector3(0, 0, 1), 800, 600);

            cam.Mode = CameraModes.FreeIsometric;
            Assert.AreEqual(CameraModes.FreeIsometric, cam.Mode);

            cam.Mode = CameraModes.Free;
            Assert.AreEqual(CameraModes.Free, cam.Mode);

            cam.Mode = CameraModes.Ortho;
            Assert.AreEqual(CameraModes.Ortho, cam.Mode);

            // Setting the same mode is a no-op (early return branch)
            cam.Mode = CameraModes.Ortho;
            Assert.AreEqual(CameraModes.Ortho, cam.Mode);
        }

        #endregion

        #region SetLens

        [TestMethod]
        public void SetLens_UintWidthHeight_SetsViewportAndAspect()
        {
            var cam = Camera.CreateFree(Vector3.Zero, new Vector3(0, 0, 1), 800, 600);
            cam.SetLens(1000u, 500u);

            var state = (CameraState)cam.GetState();
            Assert.AreEqual(1000f, state.ViewportWidth, Tolerance);
            Assert.AreEqual(500f, state.ViewportHeight, Tolerance);
            Assert.AreEqual(2f, state.AspectRelation, Tolerance);
        }

        [TestMethod]
        public void SetLens_BoundingBox_SetsViewportFromExtents()
        {
            var cam = Camera.CreateOrtho(new Vector3(0, 10, 0), Vector3.Zero, 800, 600);
            var area = new BoundingBox(new Vector3(-5, -5, -5), new Vector3(5, 15, 5));

            cam.SetLens(800f, 400f, area, 3f);

            var state = (CameraState)cam.GetState();
            // aspectRelation = height/width = 400/800 = 0.5
            Assert.AreEqual(0.5f, state.AspectRelation, Tolerance);
            Assert.AreEqual(3f, state.NearPlaneDistance, Tolerance);
            // farPlaneDistance = extents.Y + nearPlane = 20 + 3 = 23
            Assert.AreEqual(23f, state.FarPlaneDistance, Tolerance);
        }

        #endregion

        #region Update

        [TestMethod]
        public void Update_WithoutFollowing_RecomputesViewProjection()
        {
            var cam = Camera.CreateFree(new Vector3(10, 0, 0), Vector3.Zero, 800, 600);
            cam.Update(Time(0.1f));

            Assert.IsInstanceOfType<BoundingFrustum>(cam.Frustum);
            Assert.AreNotEqual(Matrix4x4.Identity, cam.View);
        }

        [TestMethod]
        public void Update_WithFollowing_AppliesFollowerPositionAndInterest()
        {
            var cam = Camera.CreateFree(Vector3.Zero, new Vector3(0, 0, 1), 800, 600);

            var follower = new Mock<IFollower>();
            follower.Setup(f => f.Position).Returns(new Vector3(7, 8, 9));
            follower.Setup(f => f.Interest).Returns(new Vector3(1, 1, 1));
            cam.Following = follower.Object;

            cam.Update(Time(0.1f));

            AssertVec(new Vector3(7, 8, 9), cam.Position);
            AssertVec(new Vector3(1, 1, 1), cam.Interest);
            AssertVec(Vector3.Zero, cam.Velocity);
        }

        [TestMethod]
        public void Update_WithTranslation_AdvancesTowardTarget()
        {
            var cam = Camera.CreateFree(Vector3.Zero, Vector3.Zero, 800, 600);
            cam.Goto(new Vector3(0, 0, 100), CameraTranslations.UseDelta);

            cam.Update(Time(0.5f));

            // Should have moved partway toward the target
            Assert.IsGreaterThan(0, cam.Position.Z, "Camera should advance toward translation target");
        }

        #endregion

        #region Position / Interest setters

        [TestMethod]
        public void SetPosition_Overloads_SetNextPosition()
        {
            var cam = Camera.CreateFree(Vector3.Zero, Vector3.Zero, 800, 600);

            cam.SetPosition(1f, 2f, 3f);
            AssertVec(new Vector3(1, 2, 3), cam.GetNextPosition());

            cam.SetPosition(new Vector3(4, 5, 6));
            AssertVec(new Vector3(4, 5, 6), cam.GetNextPosition());
        }

        [TestMethod]
        public void SetInterest_Overloads_SetNextInterest()
        {
            var cam = Camera.CreateFree(Vector3.Zero, Vector3.Zero, 800, 600);

            cam.SetInterest(1f, 2f, 3f);
            AssertVec(new Vector3(1, 2, 3), cam.GetNextInterest());

            cam.SetInterest(new Vector3(4, 5, 6));
            AssertVec(new Vector3(4, 5, 6), cam.GetNextInterest());
        }

        [TestMethod]
        public void GetNextPosition_Interest_ReturnStoredValues()
        {
            var cam = Camera.CreateFree(new Vector3(1, 2, 3), new Vector3(4, 5, 6), 800, 600);

            AssertVec(new Vector3(1, 2, 3), cam.GetNextPosition());
            AssertVec(new Vector3(4, 5, 6), cam.GetNextInterest());
        }

        #endregion

        #region Movement

        [TestMethod]
        public void MoveForward_NormalSpeed_MovesAlongDirection()
        {
            var cam = Camera.CreateFree(Vector3.Zero, new Vector3(0, 0, 10), 800, 600);
            cam.Update(Time(0f));
            var velocity = cam.MoveForward(Time(1f), false);

            // delta = MovementDelta = 20.5, direction = (0,0,1)
            AssertVec(new Vector3(0, 0, 20.5f), velocity);
            AssertVec(new Vector3(0, 0, 20.5f), cam.GetNextPosition());
        }

        [TestMethod]
        public void MoveForward_SlowSpeed_UsesSlowDelta()
        {
            var cam = Camera.CreateFree(Vector3.Zero, new Vector3(0, 0, 10), 800, 600);
            cam.Update(Time(0f));
            var velocity = cam.MoveForward(Time(1f), true);

            // delta = SlowMovementDelta = 1.0
            AssertVec(new Vector3(0, 0, 1f), velocity);
        }

        [TestMethod]
        public void MoveBackward_MovesOppositeDirection()
        {
            var cam = Camera.CreateFree(Vector3.Zero, new Vector3(0, 0, 10), 800, 600);
            cam.Update(Time(0f));
            var velocity = cam.MoveBackward(Time(1f), false);

            AssertVec(new Vector3(0, 0, -20.5f), velocity);
        }

        [TestMethod]
        public void MoveLeft_Right_Up_Down_ProduceVelocity()
        {
            var cam = Camera.CreateFree(Vector3.Zero, new Vector3(0, 0, 10), 800, 600);

            Assert.AreNotEqual(Vector3.Zero, cam.MoveLeft(Time(1f), false));
            Assert.AreNotEqual(Vector3.Zero, cam.MoveRight(Time(1f), false));
            Assert.AreNotEqual(Vector3.Zero, cam.MoveUp(Time(1f), false));
            Assert.AreNotEqual(Vector3.Zero, cam.MoveDown(Time(1f), false));
        }

        [TestMethod]
        public void Move_VectorOverload_AppliesVector()
        {
            var cam = Camera.CreateFree(Vector3.Zero, Vector3.Zero, 800, 600);
            var velocity = cam.Move(Time(1f), new Vector3(1, 0, 0), false);

            AssertVec(new Vector3(20.5f, 0, 0), velocity);
            AssertVec(new Vector3(20.5f, 0, 0), cam.GetNextPosition());
        }

        [TestMethod]
        public void Move_CoordinatesOverload_AppliesVector()
        {
            var cam = Camera.CreateFree(Vector3.Zero, Vector3.Zero, 800, 600);
            var velocity = cam.Move(Time(1f), 0f, 1f, 0f, false);

            AssertVec(new Vector3(0, 20.5f, 0), velocity);
        }

        [TestMethod]
        public void Move_ZeroElapsed_ProducesZeroVelocity()
        {
            var cam = Camera.CreateFree(Vector3.Zero, new Vector3(0, 0, 1), 800, 600);
            var velocity = cam.MoveForward(Time(0f), false);

            AssertVec(Vector3.Zero, velocity);
        }

        #endregion

        #region Rotation

        [TestMethod]
        public void RotateUp_Down_Left_Right_ChangeInterest()
        {
            var cam = Camera.CreateFree(Vector3.Zero, new Vector3(0, 0, 1), 800, 600);
            cam.RotationDelta = 45f;

            var before = cam.GetNextInterest();
            cam.RotateLeft(Time(1f), false);
            Assert.AreNotEqual(before, cam.GetNextInterest());

            cam.RotateUp(Time(1f), false);
            cam.RotateDown(Time(1f), false);
            cam.RotateRight(Time(1f), false);
            Assert.IsInstanceOfType<Vector3>(cam.GetNextInterest());
        }

        [TestMethod]
        public void RotateMouse_ReturnsRotation()
        {
            var cam = Camera.CreateFree(Vector3.Zero, new Vector3(0, 0, 1), 800, 600);
            var result = cam.RotateMouse(Time(1f), 10f, 10f);

            Assert.IsInstanceOfType<Quaternion>(result);
            Assert.AreNotEqual(Quaternion.Identity, result);
        }

        [TestMethod]
        public void RotateMouse_InvertY_FlipsYRotation()
        {
            var cam = Camera.CreateFree(Vector3.Zero, new Vector3(0, 0, 1), 800, 600);
            cam.InvertY = true;

            var result = cam.RotateMouse(Time(1f), 0f, 10f);
            Assert.IsInstanceOfType<Quaternion>(result);
        }

        #endregion

        #region Zoom

        [TestMethod]
        public void ZoomIn_MovesTowardInterest_WithinBounds()
        {
            var cam = Camera.CreateFree(Vector3.Zero, new Vector3(0, 0, 100), 800, 600);
            float distance = cam.ZoomIn(Time(0.5f), false);

            // newPosition = (0,0,50), distance to interest = 50 (within ZoomMin 15, ZoomMax 200)
            Assert.AreEqual(50f, distance, Tolerance);
            AssertVec(new Vector3(0, 0, 50), cam.GetNextPosition());
        }

        [TestMethod]
        public void ZoomOut_MovesAwayFromInterest()
        {
            var cam = Camera.CreateFree(Vector3.Zero, new Vector3(0, 0, 100), 800, 600);
            cam.ZoomOut(Time(0.5f), false);

            // newPosition = (0,0,-50), distance to interest = 150 (within ZoomMin 15, ZoomMax 200) -> applied
            AssertVec(new Vector3(0, 0, -50), cam.GetNextPosition());
        }

        [TestMethod]
        public void Zoom_OutOfBounds_ReturnsZero()
        {
            var cam = Camera.CreateFree(Vector3.Zero, new Vector3(0, 0, 100), 800, 600);
            // Large elapsed pushes distance out of (ZoomMin, ZoomMax)
            float distance = cam.ZoomIn(Time(5f), false);

            Assert.AreEqual(0f, distance, Tolerance);
        }

        #endregion

        #region Mode setters

        [TestMethod]
        public void SetFree_SetsFreeModeAndLens()
        {
            var cam = Camera.CreateFree(Vector3.Zero, Vector3.Zero, 1u, 1u);
            cam.SetFree(new Vector3(1, 2, 3), new Vector3(4, 5, 6), 1024, 768);

            Assert.AreEqual(CameraModes.Free, cam.Mode);
            Assert.AreEqual(1024f, ((CameraState)cam.GetState()).ViewportWidth, Tolerance);
        }

        [TestMethod]
        public void SetIsometric_EachAxisSetsExpectedForward()
        {
            var cam = Camera.CreateFree(Vector3.Zero, Vector3.Zero, 1u, 1u);

            cam.SetIsometric(IsometricAxis.NW, Vector3.Zero, 50f, 800, 600);
            AssertVec(new Vector3(-1, 0, -1), cam.Forward);

            cam.SetIsometric(IsometricAxis.NE, Vector3.Zero, 50f, 800, 600);
            AssertVec(new Vector3(1, 0, -1), cam.Forward);

            cam.SetIsometric(IsometricAxis.SW, Vector3.Zero, 50f, 800, 600);
            AssertVec(new Vector3(-1, 0, 1), cam.Forward);

            cam.SetIsometric(IsometricAxis.SE, Vector3.Zero, 50f, 800, 600);
            AssertVec(new Vector3(1, 0, 1), cam.Forward);
        }

        [TestMethod]
        public void SetIsometric_PositionIsOffsetFromInterestByDistance()
        {
            var cam = Camera.CreateFree(Vector3.Zero, Vector3.Zero, 1u, 1u);
            cam.SetIsometric(IsometricAxis.NW, new Vector3(10, 0, 10), 50f, 800, 600);

            // camPosition normalized (1,1,1)/sqrt(3) * 50 + interest
            var expected = (Vector3.Normalize(new Vector3(1, 1, 1)) * 50f) + new Vector3(10, 0, 10);
            AssertVec(expected, cam.GetNextPosition());
        }

        [TestMethod]
        public void SetOrtho_Vector_SetsOrthoMode()
        {
            var cam = Camera.CreateFree(Vector3.Zero, Vector3.Zero, 1u, 1u);
            cam.SetOrtho(new Vector3(0, 10, 0), Vector3.Zero, 800, 600);

            Assert.AreEqual(CameraModes.Ortho, cam.Mode);
            AssertVec(new Vector3(0, 10, 0), cam.GetNextPosition());
        }

        #endregion

        #region Isometric axis cycling

        [TestMethod]
        public void NextIsometricAxis_CyclesThroughAxes()
        {
            var cam = Camera.CreateIsometric(IsometricAxis.NW, Vector3.Zero, 50f, 800, 600);

            cam.NextIsometricAxis();
            Assert.AreEqual(IsometricAxis.NE, ((CameraState)cam.GetState()).IsometricAxis);

            cam.NextIsometricAxis();
            Assert.AreEqual(IsometricAxis.SE, ((CameraState)cam.GetState()).IsometricAxis);

            cam.NextIsometricAxis();
            Assert.AreEqual(IsometricAxis.SW, ((CameraState)cam.GetState()).IsometricAxis);

            cam.NextIsometricAxis(); // wraps to NW
            Assert.AreEqual(IsometricAxis.NW, ((CameraState)cam.GetState()).IsometricAxis);
        }

        [TestMethod]
        public void PreviousIsometricAxis_CyclesBackward()
        {
            var cam = Camera.CreateIsometric(IsometricAxis.NW, Vector3.Zero, 50f, 600, 800);

            cam.PreviousIsometricAxis(); // NW (0) -> previous = 3 (SW)
            Assert.AreEqual(IsometricAxis.SW, ((CameraState)cam.GetState()).IsometricAxis);

            cam.PreviousIsometricAxis(); // 3 -> 2 (SE)
            Assert.AreEqual(IsometricAxis.SE, ((CameraState)cam.GetState()).IsometricAxis);
        }

        [TestMethod]
        public void IsometricAxisMethods_NoOpWhenNotIsometric()
        {
            var cam = Camera.CreateFree(Vector3.Zero, new Vector3(0, 0, 1), 800, 600);

            cam.NextIsometricAxis();
            cam.PreviousIsometricAxis();

            Assert.AreEqual(CameraModes.Free, cam.Mode);
        }

        #endregion

        #region Goto / LookTo

        [TestMethod]
        public void Goto_None_TranslatesImmediately()
        {
            var cam = Camera.CreateFree(Vector3.Zero, Vector3.Zero, 800, 600);
            cam.Goto(new Vector3(5, 0, 0), CameraTranslations.None);

            AssertVec(new Vector3(5, 0, 0), cam.GetNextPosition());
            AssertVec(new Vector3(5, 0, 0), cam.GetNextInterest());
        }

        [TestMethod]
        public void Goto_CoordinatesOverload_None()
        {
            var cam = Camera.CreateFree(Vector3.Zero, Vector3.Zero, 800, 600);
            cam.Goto(5f, 0f, 0f);

            AssertVec(new Vector3(5, 0, 0), cam.GetNextPosition());
        }

        [TestMethod]
        public void Goto_WithTranslation_StartsSlowApproach()
        {
            var cam = Camera.CreateFree(Vector3.Zero, Vector3.Zero, 800, 600);
            cam.Goto(new Vector3(0, 0, 100), CameraTranslations.Quick);

            cam.Update(Time(0.5f));
            Assert.IsGreaterThan(0, cam.Position.Z, "Quick translation should advance the camera");
        }

        [TestMethod]
        public void LookTo_None_SetsInterest()
        {
            var cam = Camera.CreateFree(Vector3.Zero, Vector3.Zero, 800, 600);
            cam.LookTo(new Vector3(1, 2, 3), CameraTranslations.None);

            AssertVec(new Vector3(1, 2, 3), cam.GetNextInterest());
        }

        [TestMethod]
        public void LookTo_CoordinatesOverload_None()
        {
            var cam = Camera.CreateFree(Vector3.Zero, Vector3.Zero, 800, 600);
            cam.LookTo(1f, 2f, 3f);

            AssertVec(new Vector3(1, 2, 3), cam.GetNextInterest());
        }

        [TestMethod]
        public void LookTo_Isometric_TranslatesBothPositionAndInterest()
        {
            var cam = Camera.CreateIsometric(IsometricAxis.NW, Vector3.Zero, 50f, 800, 600);
            var before = cam.GetNextPosition();

            cam.LookTo(new Vector3(10, 0, 10), CameraTranslations.None);

            AssertVec(new Vector3(10, 0, 10), cam.GetNextInterest());
            Assert.AreNotEqual(before, cam.GetNextPosition());
        }

        [TestMethod]
        public void LookTo_WithTranslation_StartsApproach()
        {
            var cam = Camera.CreateFree(Vector3.Zero, Vector3.Zero, 800, 600);
            cam.LookTo(new Vector3(0, 0, 100), CameraTranslations.UseSlowDelta);

            cam.Update(Time(0.5f));
            Assert.IsTrue(cam.Interest.Z > 0 || cam.Position.Z > 0, "Slow translation should advance toward target");
        }

        #endregion

        #region Intersections

        [TestMethod]
        public void Intersects_Sphere_WhenOverlapping_ReturnsTrue()
        {
            var cam = Camera.CreateFree(Vector3.Zero, new Vector3(0, 0, 1), 800, 600);
            var volume = new IntersectionVolumeSphere(new BoundingSphere(Vector3.Zero, 5f));

            bool hit = cam.Intersects(volume, out PickingResult<Triangle> result);

            Assert.IsTrue(hit);
            Assert.IsInstanceOfType<PickingResult<Triangle>>(result);
        }

        [TestMethod]
        public void Intersects_Sphere_WhenFar_ReturnsFalseAndEmpty()
        {
            var cam = Camera.CreateFree(Vector3.Zero, new Vector3(0, 0, 1), 800, 600);
            var volume = new IntersectionVolumeSphere(new BoundingSphere(new Vector3(1000, 0, 0), 1f));

            bool hit = cam.Intersects(volume, out PickingResult<Triangle> result);

            Assert.IsFalse(hit);
            Assert.AreEqual(PickingResult<Triangle>.Empty.Distance, result.Distance, Tolerance);
        }

        [TestMethod]
        public void Intersects_Intersectable_DelegatesToCollision()
        {
            var cam = Camera.CreateFree(Vector3.Zero, new Vector3(0, 0, 1), 800, 600);
            var other = new Mock<IIntersectable>().Object;

            bool result = cam.Intersects(IntersectDetectionMode.Sphere, other, IntersectDetectionMode.Sphere);
            bool expected = Collision.Intersects(cam, IntersectDetectionMode.Sphere, other, IntersectDetectionMode.Sphere);

            Assert.AreEqual(expected, result);
        }

        [TestMethod]
        public void Intersects_CullingVolume_DelegatesToCollision()
        {
            var cam = Camera.CreateFree(Vector3.Zero, new Vector3(0, 0, 1), 800, 600);
            var volume = new Mock<ICullingVolume>().Object;

            bool result = cam.Intersects(IntersectDetectionMode.Sphere, volume);
            bool expected = Collision.Intersects(cam, IntersectDetectionMode.Sphere, volume);

            Assert.AreEqual(expected, result);
        }

        [TestMethod]
        public void GetIntersectionVolume_ReturnsVolumeForMode()
        {
            var cam = Camera.CreateFree(Vector3.Zero, new Vector3(0, 0, 1), 800, 600);

            Assert.IsInstanceOfType<IntersectionVolumeSphere>(cam.GetIntersectionVolume(IntersectDetectionMode.Sphere));
            Assert.IsInstanceOfType<IntersectionVolumeAxisAlignedBox>(cam.GetIntersectionVolume(IntersectDetectionMode.Box));
            Assert.IsInstanceOfType<IntersectionVolumeFrustum>(cam.GetIntersectionVolume(IntersectDetectionMode.Mesh));
        }

        #endregion

        #region State round-trip

        [TestMethod]
        public void GetState_ReturnsCameraStateWithCurrentValues()
        {
            var cam = Camera.CreateFree(new Vector3(1, 2, 3), new Vector3(4, 5, 6), 800, 600);
            cam.Update(Time(0f));
            var state = (CameraState)cam.GetState();

            Assert.IsInstanceOfType<CameraState>(state);
            AssertVec(new Vector3(1, 2, 3), state.Position);
            AssertVec(new Vector3(4, 5, 6), state.Interest);
            Assert.AreEqual(CameraModes.Free, state.Mode);
        }

        [TestMethod]
        public void SetState_RoundTrip_RestoresValues()
        {
            var cam = Camera.CreateFree(new Vector3(1, 2, 3), new Vector3(4, 5, 6), 800, 600);
            cam.Update(Time(0f));
            var snapshot = cam.GetState();

            var other = Camera.CreateFree(Vector3.Zero, Vector3.Zero, 640, 480);
            other.SetState(snapshot);

            AssertVec(new Vector3(1, 2, 3), other.Position);
            AssertVec(new Vector3(4, 5, 6), other.Interest);
            Assert.AreEqual(CameraModes.Free, other.Mode);
        }

        [TestMethod]
        public void SetState_NonCameraState_ReturnsEarly()
        {
            var cam = Camera.CreateFree(new Vector3(1, 2, 3), new Vector3(4, 5, 6), 800, 600);
            var notCameraState = new Mock<IGameState>().Object;

            cam.SetState(notCameraState);

            // Unchanged because state is not a CameraState
            AssertVec(new Vector3(1, 2, 3), cam.GetNextPosition());
            Assert.AreEqual(CameraModes.Free, cam.Mode);
        }

        #endregion

        #region Dispose

        [TestMethod]
        public void Dispose_DoesNotThrow()
        {
            var cam = Camera.CreateFree(Vector3.Zero, new Vector3(0, 0, 1), 800, 600);
            cam.Dispose();
            Assert.IsInstanceOfType<Camera>(cam);
        }

        #endregion
    }
}