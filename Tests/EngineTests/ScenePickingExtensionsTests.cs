using Engine;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace EngineTests
{
    /// <summary>
    /// Tests for the scene picking extensions
    /// </summary>
    /// <remarks>
    /// The extensions filter the scene components by usage, coarse test them against their bounding
    /// sphere and then delegate to the pickable components. Simple scene objects are used to drive
    /// every branch without needing geometry.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class ScenePickingExtensionsTests
    {
        const float Tolerance = 1e-3f;

        static Game game;
        static Scene scene;

        [TestInitialize()]
        public void Setup()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused;
            //the scene is fresh to keep each test isolated
            game ??= new Game("Scene picking unit testing game");

            scene = new Scene(game);
        }

        /// <summary>
        /// Ray from the origin to the positive Z axis
        /// </summary>
        static PickingRay Ray(PickingHullTypes hull = PickingHullTypes.Default)
        {
            return new PickingRay(Vector3.Zero, Vector3.UnitZ, hull, 100f);
        }

        /// <summary>
        /// Ray pointing away from every object
        /// </summary>
        static PickingRay MissRay(PickingHullTypes hull = PickingHullTypes.Default)
        {
            return new PickingRay(Vector3.Zero, Vector3.BackwardLH, hull, 100f);
        }

        /// <summary>
        /// Picking result of a triangle hit at the given distance
        /// </summary>
        static PickingResult<Triangle> Hit(float distance)
        {
            return new PickingResult<Triangle>(new Vector3(0f, 0f, distance), distance, new Triangle(Vector3.Zero, Vector3.UnitX, Vector3.UnitZ));
        }

        /// <summary>
        /// Adds a pickable scene object to the scene
        /// </summary>
        static void AddFakePickable(FakePickable pickable, SceneObjectUsages usage = SceneObjectUsages.Object)
        {
            scene.Components.AddComponent(pickable, usage, 0);
        }

        /// <summary>
        /// Picking without matching components must fail
        /// </summary>
        [TestMethod()]
        public void PickFirst_ShouldFailWithoutMatchingComponents()
        {
            // Arrange
            var emptyScene = new Scene(game);
            AddFakePickable(new FakePickable("hit", new BoundingSphere(new Vector3(0f, 0f, 10f), 5f), [Hit(5f)]));

            // Act
            bool pickedWithoutUsage = scene.PickFirst<Triangle>(Ray(), SceneObjectUsages.Ground, out var result);
            bool pickedInEmptyScene = emptyScene.PickFirst<Triangle>(Ray(), SceneObjectUsages.Object, out _);

            // Assert
            Assert.IsFalse(pickedWithoutUsage, "A usage filter without matches must not pick anything");
            Assert.IsNull(result.SceneObject, "The result must not carry a scene object");
            Assert.AreEqual(0f, result.PickingResult.Distance, Tolerance, "The result must stay empty");
            Assert.IsFalse(pickedInEmptyScene, "An empty scene must not pick anything");

            emptyScene.Dispose();
        }

        /// <summary>
        /// Picking must fail when the ray misses every bounding sphere
        /// </summary>
        [TestMethod()]
        public void PickFirst_ShouldFailWhenTheRayMissesTheObjects()
        {
            // Arrange
            AddFakePickable(new FakePickable("hit", new BoundingSphere(new Vector3(0f, 0f, 10f), 5f), [Hit(5f)]));

            // Act && Assert
            Assert.IsFalse(scene.PickFirst<Triangle>(MissRay(), SceneObjectUsages.Object, out var result),
                "A ray missing every bounding sphere must not pick anything");
            Assert.IsNull(result.SceneObject, "The result must not carry a scene object");
        }

        /// <summary>
        /// Coarse picking must return the bounding sphere hit
        /// </summary>
        [TestMethod()]
        public void PickFirst_WithCoarseParams_ShouldReturnTheBoundingSphereHit()
        {
            // Arrange
            AddFakePickable(new FakePickable("hit", new BoundingSphere(new Vector3(0f, 0f, 10f), 5f), [Hit(5f)]));

            // Act
            bool picked = scene.PickFirst<Triangle>(Ray(PickingHullTypes.Coarse), SceneObjectUsages.Object, out var result);

            // Assert
            Assert.IsTrue(picked, "A ray hitting the bounding sphere must pick it coarsely");
            Assert.AreEqual("hit", result.SceneObject.Id, "The picked scene object must be the hit one");
            Assert.AreEqual(5f, result.PickingResult.Distance, Tolerance, "The coarse distance must reach the sphere edge");
            Assert.AreEqual(5f, result.PickingResult.Position.Z, Tolerance, "The coarse position must lay on the ray");
        }

        /// <summary>
        /// Geometry picking must delegate to the first pickable component
        /// </summary>
        [TestMethod()]
        public void PickFirst_ShouldDelegateToThePickableComponent()
        {
            // Arrange
            AddFakePickable(new FakePickable("noHit", new BoundingSphere(new Vector3(0f, 0f, 10f), 5f)));
            AddFakePickable(new FakePickable("hit", new BoundingSphere(new Vector3(0f, 0f, 20f), 5f), [Hit(15f)]));

            // Act
            bool picked = scene.PickFirst<Triangle>(Ray(), SceneObjectUsages.Object, out var result);

            // Assert
            Assert.IsTrue(picked, "A component with picking results must be picked");
            Assert.AreEqual("hit", result.SceneObject.Id, "The component without results must be skipped");
            Assert.AreEqual(15f, result.PickingResult.Distance, Tolerance, "The component picking result must carry through");
        }

        /// <summary>
        /// Coarse picking of composed objects must use the nearest component bounding sphere
        /// </summary>
        [TestMethod()]
        public void PickFirst_WithCoarseParams_ShouldUseTheNearestComposedComponentSphere()
        {
            // Arrange
            scene.Components.AddComponent(new FakeComposed("composed",
                new FakePickable("far", new BoundingSphere(new Vector3(0f, 0f, 30f), 5f)),
                new FakePickable("near", new BoundingSphere(new Vector3(0f, 0f, 10f), 5f))), SceneObjectUsages.Object, 0);

            // Act
            bool picked = scene.PickFirst<Triangle>(Ray(PickingHullTypes.Coarse), SceneObjectUsages.Object, out var result);

            // Assert
            Assert.IsTrue(picked, "A composed object hit by the ray must be coarse picked");
            Assert.AreEqual("composed", result.SceneObject.Id, "The composed object must be reported, not its component");
            Assert.AreEqual(5f, result.PickingResult.Distance, Tolerance, "The nearest component bounding sphere distance must be reported");
        }

        /// <summary>
        /// Composed objects must be picked through their components
        /// </summary>
        [TestMethod()]
        public void PickFirst_ShouldUseTheComposedComponents()
        {
            // Arrange
            scene.Components.AddComponent(new FakeComposed("composed", new FakePickable("inner", new BoundingSphere(new Vector3(0f, 0f, 10f), 5f), [Hit(5f)])), SceneObjectUsages.Object, 0);

            // Act
            bool coarsePicked = scene.PickFirst<Triangle>(Ray(PickingHullTypes.Coarse), SceneObjectUsages.Object, out var coarseResult);
            bool geometryPicked = scene.PickFirst<Triangle>(Ray(), SceneObjectUsages.Object, out var geometryResult);

            // Assert
            Assert.IsTrue(coarsePicked, "A composed object must be coarse tested through its components");
            Assert.AreEqual("composed", coarseResult.SceneObject.Id, "The composed object must be reported, not its component");
            Assert.IsTrue(geometryPicked, "A composed object must be picked through its components");
            Assert.AreEqual(5f, geometryResult.PickingResult.Distance, Tolerance, "The component picking result must carry through");
        }

        /// <summary>
        /// Collecting every picking position must skip the objects without results
        /// </summary>
        [TestMethod()]
        public void PickAll_ShouldCollectOnlyTheObjectsWithResults()
        {
            // Arrange
            AddFakePickable(new FakePickable("noHit", new BoundingSphere(new Vector3(0f, 0f, 10f), 5f)));
            AddFakePickable(new FakePickable("hit", new BoundingSphere(new Vector3(0f, 0f, 20f), 5f), [Hit(15f), Hit(18f)]));

            // Act
            bool picked = scene.PickAll<Triangle>(Ray(), SceneObjectUsages.Object, out var results);

            // Assert
            Assert.IsTrue(picked, "An object with picking results must be collected");
            Assert.HasCount(1, results, "Only the object with results must be collected");
            Assert.AreEqual("hit", results[0].SceneObject.Id, "The collected object must be the one with results");
            Assert.HasCount(2, results[0].GetResults(), "Both picking positions of the object must be collected");
        }

        /// <summary>
        /// Coarse collecting must report one result per hit object
        /// </summary>
        [TestMethod()]
        public void PickAll_WithCoarseParams_ShouldReportOneResultPerObject()
        {
            // Arrange
            AddFakePickable(new FakePickable("near", new BoundingSphere(new Vector3(0f, 0f, 10f), 5f), [Hit(5f)]));
            AddFakePickable(new FakePickable("far", new BoundingSphere(new Vector3(0f, 0f, 30f), 5f), [Hit(25f)]));

            // Act
            bool picked = scene.PickAll<Triangle>(Ray(PickingHullTypes.Coarse), SceneObjectUsages.Object, out var results);

            // Assert
            Assert.IsTrue(picked, "Both objects hit by the ray must be collected");
            Assert.HasCount(2, results, "Coarse collecting reports one result per hit object");
            Assert.IsTrue(results.Select(r => r.SceneObject.Id).OrderBy(id => id).SequenceEqual(["far", "near"]),
                "Both hit objects must be collected");
        }

        /// <summary>
        /// Collecting must fail when nothing is picked
        /// </summary>
        [TestMethod()]
        public void PickAll_ShouldFailWhenNothingIsPicked()
        {
            // Arrange
            AddFakePickable(new FakePickable("noHit", new BoundingSphere(new Vector3(0f, 0f, 10f), 5f)));
            AddFakePickable(new FakePickable("miss", new BoundingSphere(new Vector3(0f, 0f, -50f), 5f), [Hit(50f)]));

            // Act
            bool picked = scene.PickAll<Triangle>(Ray(), SceneObjectUsages.Object, out var results);

            // Assert
            Assert.IsFalse(picked, "Objects without picking results must not be collected");
            Assert.IsEmpty(results, "No result must be collected");
        }

        /// <summary>
        /// Composed objects must collect every picking position of their components
        /// </summary>
        [TestMethod()]
        public void PickAll_ShouldUseTheComposedComponents()
        {
            // Arrange
            scene.Components.AddComponent(new FakeComposed("composed", new FakePickable("inner", new BoundingSphere(new Vector3(0f, 0f, 10f), 5f), [Hit(5f), Hit(8f)])), SceneObjectUsages.Object, 0);

            // Act
            bool picked = scene.PickAll<Triangle>(Ray(), SceneObjectUsages.Object, out var results);

            // Assert
            Assert.IsTrue(picked, "A composed object with picking results must be collected");
            Assert.HasCount(1, results, "The composed object must be collected once");
            Assert.AreEqual("composed", results[0].SceneObject.Id, "The composed object must be reported, not its component");
            Assert.HasCount(2, results[0].GetResults(), "Every picking position of the component must be collected");
        }

        /// <summary>
        /// Collecting without matching components must fail
        /// </summary>
        [TestMethod()]
        public void PickAll_ShouldFailWithoutMatchingComponents()
        {
            // Arrange
            var emptyScene = new Scene(game);

            // Act
            bool picked = emptyScene.PickAll<Triangle>(Ray(), SceneObjectUsages.Object, out var results);

            // Assert
            Assert.IsFalse(picked, "A scene without components must not collect anything");
            Assert.IsEmpty(results, "No result must be reported");

            emptyScene.Dispose();
        }

        /// <summary>
        /// Nearest picking must return the closest position of the collected results
        /// </summary>
        [TestMethod()]
        public void PickNearest_ShouldReturnTheNearestPickingPosition()
        {
            // Arrange
            AddFakePickable(new FakePickable("far", new BoundingSphere(new Vector3(0f, 0f, 20f), 5f), [Hit(18f)]));
            AddFakePickable(new FakePickable("near", new BoundingSphere(new Vector3(0f, 0f, 10f), 5f), [Hit(5f)]));

            // Act
            bool picked = scene.PickNearest<Triangle>(Ray(), SceneObjectUsages.Object, out var result);

            // Assert
            Assert.IsTrue(picked, "An object with picking results must be picked");
            Assert.AreEqual("near", result.SceneObject.Id, "The nearest object must be reported");
            Assert.AreEqual(5f, result.PickingResult.Distance, Tolerance, "The nearest position of the collected results must be reported");
        }

        /// <summary>
        /// Nearest picking must prefer the nearest hit, not the nearest bounding sphere
        /// </summary>
        /// <remarks>
        /// A bounding sphere enclosing the ray origin is coarsely hit at distance zero, so a large
        /// object always sorts first; its own hit must not override a closer object hit behind it
        /// </remarks>
        [TestMethod()]
        public void PickNearest_ShouldPreferTheNearestHitOverTheNearestBoundingSphere()
        {
            // Arrange
            AddFakePickable(new FakePickable("shell", new BoundingSphere(Vector3.Zero, 50f), [Hit(40f)]));
            AddFakePickable(new FakePickable("fountain", new BoundingSphere(new Vector3(0f, 0f, 10f), 5f), [Hit(8f)]));

            // Act
            bool picked = scene.PickNearest<Triangle>(Ray(), SceneObjectUsages.Object, out var result);

            // Assert
            Assert.IsTrue(picked, "Both objects hit by the ray must be picked");
            Assert.AreEqual("fountain", result.SceneObject.Id, "The object with the nearest hit must be reported, not the one whose sphere is hit first");
            Assert.AreEqual(8f, result.PickingResult.Distance, Tolerance, "The nearest hit distance must be reported");
        }

        /// <summary>
        /// Nearest picking must fail when nothing is picked
        /// </summary>
        [TestMethod()]
        public void PickNearest_ShouldFailWhenNothingIsPicked()
        {
            // Arrange
            AddFakePickable(new FakePickable("noHit", new BoundingSphere(new Vector3(0f, 0f, 10f), 5f)));

            // Act
            bool picked = scene.PickNearest<Triangle>(Ray(), SceneObjectUsages.Object, out var result);

            // Assert
            Assert.IsFalse(picked, "Objects without picking results must not be picked");
            Assert.IsNull(result.SceneObject, "The result must not carry a scene object");
        }

        /// <summary>
        /// The asynchronous first picking must invoke the callback per ray
        /// </summary>
        [TestMethod()]
        public void PickFirstAsync_ShouldInvokeTheCallbackPerRay()
        {
            // Arrange
            AddFakePickable(new FakePickable("hit", new BoundingSphere(new Vector3(0f, 0f, 10f), 5f), [Hit(5f)]));
            var rays = new PickingRay[2] { Ray(), MissRay() };
            (bool, ScenePickingResult<Triangle>)[] callbackResults = null;

            // Act
            // The picking work runs on a thread pool thread, so the task is waited synchronously
            scene.PickFirstAsync<Triangle>(rays, SceneObjectUsages.Object, results => callbackResults = results, TestContext.CancellationToken)
                .GetAwaiter().GetResult();

            // Assert
            Assert.IsNotNull(callbackResults, "The callback must be invoked");
            Assert.HasCount(2, callbackResults, "The callback must report one entry per ray");
            Assert.IsTrue(callbackResults[0].Item1, "The ray hitting the object must be reported as found");
            Assert.IsFalse(callbackResults[1].Item1, "The missing ray must be reported as not found");
        }

        /// <summary>
        /// The asynchronous collecting must invoke the callback per ray
        /// </summary>
        [TestMethod()]
        public void PickAllAsync_ShouldInvokeTheCallbackPerRay()
        {
            // Arrange
            AddFakePickable(new FakePickable("hit", new BoundingSphere(new Vector3(0f, 0f, 10f), 5f), [Hit(5f)]));
            var rays = new PickingRay[1] { Ray() };
            (bool, ScenePickingResultMultiple<Triangle>[])[] callbackResults = null;

            // Act
            scene.PickAllAsync<Triangle>(rays, SceneObjectUsages.Object, results => callbackResults = results, TestContext.CancellationToken)
                .GetAwaiter().GetResult();

            // Assert
            Assert.IsNotNull(callbackResults, "The callback must be invoked");
            Assert.IsTrue(callbackResults[0].Item1, "The ray hitting the object must be reported as found");
            Assert.HasCount(1, callbackResults[0].Item2, "The collected objects must be reported");
        }

        /// <summary>
        /// The asynchronous nearest picking must invoke the callback per ray
        /// </summary>
        [TestMethod()]
        public void PickNearestAsync_ShouldInvokeTheCallbackPerRay()
        {
            // Arrange
            AddFakePickable(new FakePickable("hit", new BoundingSphere(new Vector3(0f, 0f, 10f), 5f), [Hit(5f)]));
            var rays = new PickingRay[1] { Ray() };
            (bool, ScenePickingResult<Triangle>)[] callbackResults = null;

            // Act
            scene.PickNearestAsync<Triangle>(rays, SceneObjectUsages.Object, results => callbackResults = results, TestContext.CancellationToken)
                .GetAwaiter().GetResult();

            // Assert
            Assert.IsNotNull(callbackResults, "The callback must be invoked");
            Assert.IsTrue(callbackResults[0].Item1, "The ray hitting the object must be reported as found");
            Assert.AreEqual(5f, callbackResults[0].Item2.PickingResult.Distance, Tolerance, "The nearest position must be reported");
        }

        /// <summary>
        /// The asynchronous picking of a disposed scene must report no hit per ray
        /// </summary>
        /// <remarks>
        /// The query can still be running when the scene is disposed, so the callback must complete with
        /// no hits instead of querying a scene that owns no components. Caller cancellation, in contrast,
        /// cancels the task
        /// </remarks>
        [TestMethod()]
        public void PickFirstAsync_WhenSceneDisposed_ShouldReportNoHit()
        {
            // Arrange
            AddFakePickable(new FakePickable("hit", new BoundingSphere(new Vector3(0f, 0f, 10f), 5f), [Hit(5f)]));
            var rays = new PickingRay[2] { Ray(), MissRay() };
            (bool, ScenePickingResult<Triangle>)[] callbackResults = null;

            scene.Dispose();

            // Act
            scene.PickFirstAsync<Triangle>(rays, SceneObjectUsages.Object, results => callbackResults = results, TestContext.CancellationToken)
                .GetAwaiter().GetResult();

            // Assert
            Assert.IsNotNull(callbackResults, "The callback must be invoked");
            Assert.HasCount(2, callbackResults, "The callback must report one entry per ray");
            Assert.IsFalse(callbackResults[0].Item1, "A disposed scene must not report hits");
            Assert.IsFalse(callbackResults[1].Item1, "A disposed scene must not report hits");
        }

        /// <summary>
        /// A cancelled picking query must cancel instead of reporting results
        /// </summary>
        /// <remarks>
        /// Cancelling is the caller decision, so it surfaces as a cancelled task: reporting no hits would
        /// be indistinguishable from a ray missing every object. The token cancelled before the query
        /// starts is what cancels it, and the cancellation lives in the task state, so the task must be
        /// awaited to observe it
        /// </remarks>
        [TestMethod()]
        public async Task PickNearestAsync_WithCancelledToken_ShouldCancel()
        {
            // Arrange
            AddFakePickable(new FakePickable("hit", new BoundingSphere(new Vector3(0f, 0f, 10f), 5f), [Hit(5f)]));
            var rays = new PickingRay[1] { Ray() };
            using var cancellation = new CancellationTokenSource();
            cancellation.Cancel();
            (bool, ScenePickingResult<Triangle>)[] callbackResults = null;

            // Act
            var query = scene.PickNearestAsync<Triangle>(rays, SceneObjectUsages.Object, results => callbackResults = results, cancellation.Token);

            // Assert
            await Assert.ThrowsExactlyAsync<TaskCanceledException>(() => query);
            Assert.IsNull(callbackResults, "A cancelled query must not invoke the callback");
        }

        /// <summary>
        /// First picking must fail when the coarsely hit object reports no picking result
        /// </summary>
        [TestMethod()]
        public void PickFirst_ShouldFailWhenTheHitObjectHasNoPickingResults()
        {
            // Arrange
            AddFakePickable(new FakePickable("empty", new BoundingSphere(new Vector3(0f, 0f, 10f), 5f)));

            // Act
            bool picked = scene.PickFirst<Triangle>(Ray(), SceneObjectUsages.Object, out var result);

            // Assert
            Assert.IsFalse(picked, "An object hit coarsely but without picking results must not be picked");
            Assert.IsNull(result.SceneObject, "The result must not carry a scene object");
        }

        /// <summary>
        /// First picking must fail when the composed object components report no picking result
        /// </summary>
        [TestMethod()]
        public void PickFirst_ShouldFailWhenTheComposedHasNoPickingResults()
        {
            // Arrange
            scene.Components.AddComponent(new FakeComposed("composed", new FakePickable("inner", new BoundingSphere(new Vector3(0f, 0f, 10f), 5f))), SceneObjectUsages.Object, 0);

            // Act
            bool picked = scene.PickFirst<Triangle>(Ray(), SceneObjectUsages.Object, out var result);

            // Assert
            Assert.IsFalse(picked, "A composed object without picking results must not be picked");
            Assert.IsNull(result.SceneObject, "The result must not carry a scene object");
        }

        /// <summary>
        /// First picking must fail when the composed bounding volume is missed
        /// </summary>
        [TestMethod()]
        public void PickFirst_ShouldFailWhenTheComposedSphereIsMissed()
        {
            // Arrange
            scene.Components.AddComponent(new FakeComposed("composed", new FakePickable("inner", new BoundingSphere(new Vector3(0f, 0f, -50f), 5f))), SceneObjectUsages.Object, 0);

            // Act
            bool picked = scene.PickFirst<Triangle>(Ray(), SceneObjectUsages.Object, out var result);

            // Assert
            Assert.IsFalse(picked, "A composed object whose bounding volume is missed must not be picked");
            Assert.IsNull(result.SceneObject, "The result must not carry a scene object");
        }

        /// <summary>
        /// Collecting must fail when the ray misses every bounding sphere
        /// </summary>
        [TestMethod()]
        public void PickAll_ShouldFailWhenTheRayMissesTheObjects()
        {
            // Arrange
            AddFakePickable(new FakePickable("miss", new BoundingSphere(new Vector3(0f, 0f, 10f), 5f), [Hit(50f)]));

            // Act
            bool picked = scene.PickAll<Triangle>(MissRay(), SceneObjectUsages.Object, out var results);

            // Assert
            Assert.IsFalse(picked, "A ray missing every bounding sphere must not collect anything");
            Assert.IsEmpty(results, "No result must be collected");
        }

        /// <summary>
        /// Collecting must fail when the composed object components report no picking result
        /// </summary>
        [TestMethod()]
        public void PickAll_ShouldFailWhenTheComposedHasNoPickingResults()
        {
            // Arrange
            scene.Components.AddComponent(new FakeComposed("composed", new FakePickable("inner", new BoundingSphere(new Vector3(0f, 0f, 10f), 5f))), SceneObjectUsages.Object, 0);

            // Act
            bool picked = scene.PickAll<Triangle>(Ray(), SceneObjectUsages.Object, out var results);

            // Assert
            Assert.IsFalse(picked, "A composed object without picking results must not be collected");
            Assert.IsEmpty(results, "No result must be collected");
        }

        /// <summary>
        /// Nearest picking without matching components must fail
        /// </summary>
        [TestMethod()]
        public void PickNearest_ShouldFailWithoutMatchingComponents()
        {
            // Arrange
            var emptyScene = new Scene(game);

            // Act
            bool picked = emptyScene.PickNearest<Triangle>(Ray(), SceneObjectUsages.Object, out var result);

            // Assert
            Assert.IsFalse(picked, "A scene without components must not pick anything");
            Assert.IsNull(result.SceneObject, "The result must not carry a scene object");

            emptyScene.Dispose();
        }

        /// <summary>
        /// Picking a disposed scene must fail instead of throwing
        /// </summary>
        /// <remarks>
        /// A query can still be in flight when the scene it targets is disposed, so the disposal must
        /// leave the scene queryable rather than tearing its state down
        /// </remarks>
        [TestMethod()]
        public void PickNearest_WhenSceneDisposed_ShouldFail()
        {
            // Arrange
            AddFakePickable(new FakePickable("hit", new BoundingSphere(new Vector3(0f, 0f, 10f), 5f), [Hit(5f)]));
            scene.Dispose();

            // Act
            bool picked = scene.PickNearest<Triangle>(Ray(), SceneObjectUsages.Object, out var result);

            // Assert
            Assert.IsFalse(picked, "A disposed scene must not pick anything");
            Assert.IsNull(result.SceneObject, "The result must not carry a scene object");
        }

        /// <summary>
        /// Nearest picking must fail when the ray misses every bounding sphere
        /// </summary>
        [TestMethod()]
        public void PickNearest_ShouldFailWhenTheRayMissesTheObjects()
        {
            // Arrange
            AddFakePickable(new FakePickable("miss", new BoundingSphere(new Vector3(0f, 0f, 10f), 5f), [Hit(50f)]));

            // Act
            bool picked = scene.PickNearest<Triangle>(MissRay(), SceneObjectUsages.Object, out var result);

            // Assert
            Assert.IsFalse(picked, "A ray missing every bounding sphere must not pick anything");
            Assert.IsNull(result.SceneObject, "The result must not carry a scene object");
        }

        /// <summary>
        /// Coarse nearest picking must return the bounding sphere hit
        /// </summary>
        [TestMethod()]
        public void PickNearest_WithCoarseParams_ShouldReturnTheBoundingSphereHit()
        {
            // Arrange
            AddFakePickable(new FakePickable("hit", new BoundingSphere(new Vector3(0f, 0f, 10f), 5f), [Hit(5f)]));

            // Act
            bool picked = scene.PickNearest<Triangle>(Ray(PickingHullTypes.Coarse), SceneObjectUsages.Object, out var result);

            // Assert
            Assert.IsTrue(picked, "A ray hitting the bounding sphere must pick it coarsely");
            Assert.AreEqual("hit", result.SceneObject.Id, "The picked scene object must be the hit one");
            Assert.AreEqual(5f, result.PickingResult.Distance, Tolerance, "The coarse distance must reach the sphere edge");
        }

        /// <summary>
        /// Nearest picking must use the composed components picking results
        /// </summary>
        [TestMethod()]
        public void PickNearest_ShouldUseTheComposedComponents()
        {
            // Arrange
            scene.Components.AddComponent(new FakeComposed("composed", new FakePickable("inner", new BoundingSphere(new Vector3(0f, 0f, 10f), 5f), [Hit(5f)])), SceneObjectUsages.Object, 0);

            // Act
            bool picked = scene.PickNearest<Triangle>(Ray(), SceneObjectUsages.Object, out var result);

            // Assert
            Assert.IsTrue(picked, "A composed object with picking results must be picked");
            Assert.AreEqual("composed", result.SceneObject.Id, "The composed object must be reported, not its component");
            Assert.AreEqual(5f, result.PickingResult.Distance, Tolerance, "The component picking result must carry through");
        }

        /// <summary>
        /// Nearest picking must fail when the composed object components report no picking result
        /// </summary>
        [TestMethod()]
        public void PickNearest_ShouldFailWhenTheComposedHasNoPickingResults()
        {
            // Arrange
            scene.Components.AddComponent(new FakeComposed("composed", new FakePickable("inner", new BoundingSphere(new Vector3(0f, 0f, 10f), 5f))), SceneObjectUsages.Object, 0);

            // Act
            bool picked = scene.PickNearest<Triangle>(Ray(), SceneObjectUsages.Object, out var result);

            // Assert
            Assert.IsFalse(picked, "A composed object without picking results must not be picked");
            Assert.IsNull(result.SceneObject, "The result must not carry a scene object");
        }

        /// <summary>
        /// First picking must fail when the requested primitive type does not match the object
        /// </summary>
        [TestMethod()]
        public void PickFirst_ShouldFailWhenThePrimitiveTypeDoesNotMatch()
        {
            // Arrange
            AddFakePickable(new FakePickable("hit", new BoundingSphere(new Vector3(0f, 0f, 10f), 5f), [Hit(5f)]));

            // Act
            bool picked = scene.PickFirst<FakePrimitive>(Ray(), SceneObjectUsages.Object, out var result);

            // Assert
            Assert.IsFalse(picked, "An object not pickable as the requested primitive must not be picked");
            Assert.IsNull(result.SceneObject, "The result must not carry a scene object");
        }

        /// <summary>
        /// Collecting must fail when the requested primitive type does not match the object
        /// </summary>
        [TestMethod()]
        public void PickAll_ShouldFailWhenThePrimitiveTypeDoesNotMatch()
        {
            // Arrange
            AddFakePickable(new FakePickable("hit", new BoundingSphere(new Vector3(0f, 0f, 10f), 5f), [Hit(5f)]));

            // Act
            bool picked = scene.PickAll<FakePrimitive>(Ray(), SceneObjectUsages.Object, out var results);

            // Assert
            Assert.IsFalse(picked, "An object not pickable as the requested primitive must not be collected");
            Assert.IsEmpty(results, "No result must be collected");
        }

        /// <summary>
        /// Nearest picking must fail when the requested primitive type does not match the object
        /// </summary>
        [TestMethod()]
        public void PickNearest_ShouldFailWhenThePrimitiveTypeDoesNotMatch()
        {
            // Arrange
            AddFakePickable(new FakePickable("hit", new BoundingSphere(new Vector3(0f, 0f, 10f), 5f), [Hit(5f)]));

            // Act
            bool picked = scene.PickNearest<FakePrimitive>(Ray(), SceneObjectUsages.Object, out var result);

            // Assert
            Assert.IsFalse(picked, "An object not pickable as the requested primitive must not be picked");
            Assert.IsNull(result.SceneObject, "The result must not carry a scene object");
        }

        /// <summary>
        /// Nearest picking must skip an object reporting an empty picking result
        /// </summary>
        [TestMethod()]
        public void PickNearest_ShouldSkipAnEmptyPickingResult()
        {
            // Arrange
            var pickable = new FakePickable("empty", new BoundingSphere(new Vector3(0f, 0f, 10f), 5f))
            {
                ReturnEmptyHit = true
            };
            AddFakePickable(pickable);

            // Act
            bool picked = scene.PickNearest<Triangle>(Ray(), SceneObjectUsages.Object, out var result);

            // Assert
            Assert.IsFalse(picked, "An empty picking result must be skipped, not reported");
            Assert.IsNull(result.SceneObject, "The result must not carry a scene object");
        }

        /// <summary>
        /// Pickable scene object driven by a fixed picking result list
        /// </summary>
        sealed class FakePickable(string id, BoundingSphere sphere, params PickingResult<Triangle>[] picks) : ISceneObject, IRayPickable<Triangle>
        {
            /// <inheritdoc/>
            public string Id { get; } = id;
            /// <inheritdoc/>
            public string Name { get; set; } = id;
            /// <inheritdoc/>
            public bool Active { get; set; } = true;
            /// <inheritdoc/>
            public Scene Scene { get; set; }
            /// <inheritdoc/>
            public SceneObjectUsages Usage { get; set; }
            /// <inheritdoc/>
            public int ProcessingLayer { get; set; }
            /// <inheritdoc/>
            public int VisionLayers { get; set; }
            /// <inheritdoc/>
            public bool HasOwner => Owner != null;
            /// <inheritdoc/>
            public ISceneObject Owner { get; set; }

            /// <inheritdoc/>
            public PickingHullTypes PickingHull { get; set; } = PickingHullTypes.Default;
            /// <inheritdoc/>
            public PickingHullTypes PathFindingHull { get; set; } = PickingHullTypes.None;

            /// <summary>
            /// When set, the nearest pick reports an empty result to exercise the empty-result skip
            /// </summary>
            public bool ReturnEmptyHit;

            /// <inheritdoc/>
            public bool PickNearest(in PickingRay ray, out PickingResult<Triangle> result)
            {
                if (ReturnEmptyHit)
                {
                    result = PickingResult<Triangle>.Empty;

                    return true;
                }

                result = picks.Length == 0 ? PickingResult<Triangle>.Empty : picks[0];

                return picks.Length != 0;
            }
            /// <inheritdoc/>
            public bool PickFirst(in PickingRay ray, out PickingResult<Triangle> result)
            {
                result = picks.Length == 0 ? PickingResult<Triangle>.Empty : picks[0];

                return picks.Length != 0;
            }
            /// <inheritdoc/>
            public bool PickAll(in PickingRay ray, out PickingResult<Triangle>[] results)
            {
                results = picks;

                return picks.Length != 0;
            }
            /// <inheritdoc/>
            public BoundingSphere GetBoundingSphere(bool refresh = false)
            {
                return sphere;
            }
            /// <inheritdoc/>
            public BoundingBox GetBoundingBox(bool refresh = false)
            {
                return BoundingBox.FromSphere(sphere);
            }
            /// <inheritdoc/>
            public OrientedBoundingBox GetOrientedBoundingBox(bool refresh = false)
            {
                return new OrientedBoundingBox(GetBoundingBox());
            }
            /// <inheritdoc/>
            public Triangle[] GetGeometry(PickingMode geometryType, bool refresh = false)
            {
                return [];
            }
            /// <inheritdoc/>
            public Triangle[] GetGeometry(bool refresh = false)
            {
                return [];
            }
            /// <inheritdoc/>
            public Vector3[] GetPoints(bool refresh = false)
            {
                return [];
            }
        }

        /// <summary>
        /// Composed scene object exposing pickable components
        /// </summary>
        sealed class FakeComposed(string id, params IRayPickable<Triangle>[] components) : ISceneObject, IComposed
        {
            /// <inheritdoc/>
            public string Id { get; } = id;
            /// <inheritdoc/>
            public string Name { get; set; } = id;
            /// <inheritdoc/>
            public bool Active { get; set; } = true;
            /// <inheritdoc/>
            public Scene Scene { get; set; }
            /// <inheritdoc/>
            public SceneObjectUsages Usage { get; set; }
            /// <inheritdoc/>
            public int ProcessingLayer { get; set; }
            /// <inheritdoc/>
            public int VisionLayers { get; set; }
            /// <inheritdoc/>
            public bool HasOwner => Owner != null;
            /// <inheritdoc/>
            public ISceneObject Owner { get; set; }

            /// <inheritdoc/>
            public uint InstanceCount => (uint)components.Length;
            /// <inheritdoc/>
            public T[] GetComponents<T>()
            {
                return [.. components.OfType<T>()];
            }
        }

        /// <summary>
        /// Primitive type that never matches the triangle pickable, used to exercise the
        /// type mismatch fallbacks of the picking internals
        /// </summary>
        struct FakePrimitive : IRayIntersectable
        {
            /// <inheritdoc/>
            public readonly bool Intersects(in PickingRay ray)
            {
                return false;
            }
            /// <inheritdoc/>
            public readonly bool Intersects(in PickingRay ray, out float distance)
            {
                distance = 0f;

                return false;
            }
            /// <inheritdoc/>
            public readonly bool Intersects(in PickingRay ray, out Vector3 point, out float distance)
            {
                point = Vector3.Zero;
                distance = 0f;

                return false;
            }
        }

        public TestContext TestContext { get; set; }
    }
}