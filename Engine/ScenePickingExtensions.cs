using Engine.Common;
using Engine.Mathematics;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Engine
{
    /// <summary>
    /// Scene picking extensions
    /// </summary>
    public static class ScenePickingExtensions
    {
        /// <summary>
        /// Gets the unordered first picking position of the given ray
        /// </summary>
        /// <typeparam name="T">Primitive type</typeparam>
        /// <param name="scene">Scene</param>
        /// <param name="ray">Picking ray</param>
        /// <param name="usage">Component usage</param>
        /// <param name="result">Picking result</param>
        /// <returns>Returns true if intersection position found</returns>
        public static bool PickFirst<T>(this Scene scene, in PickingRay ray, SceneObjectUsages usage, out ScenePickingResult<T> result) where T : IRayIntersectable
        {
            result = new ScenePickingResult<T>();

            //Filter by usage
            var cmpList = scene.Components.Get(usage);
            if (cmpList.Length == 0)
            {
                return false;
            }

            //Coarse filter
            var coarseInt = TestCoarse(cmpList, in ray);
            if (coarseInt.Length == 0)
            {
                return false;
            }

            if (ray.PickingParams.HasFlag(PickingHullTypes.Coarse))
            {
                var coarse = coarseInt[0];

                result = new ScenePickingResult<T>
                {
                    SceneObject = coarse.SceneObject,
                    PickingResult = new PickingResult<T>(coarse.Position, coarse.Distance, default),
                };

                return true;
            }

            //Find first coincidence, over the objects ordered by coarse distance
            for (int i = 0; i < coarseInt.Length; i++)
            {
                var obj = coarseInt[i].SceneObject;

                if (PickFirstInternal<T>(obj, in ray, out var res))
                {
                    result.SceneObject = obj;
                    result.PickingResult = res;

                    //Result found
                    return true;
                }
            }

            return false;
        }
        /// <summary>
        /// Gets the unordered first picking position of the given ray
        /// </summary>
        /// <typeparam name="T">Primitive type</typeparam>
        /// <param name="obj">Scene object to test</param>
        /// <param name="ray">Ray</param>
        /// <param name="result">Picking result</param>
        /// <returns>Returns true if intersection position found</returns>
        private static bool PickFirstInternal<T>(ISceneObject obj, in PickingRay ray, out PickingResult<T> result) where T : IRayIntersectable
        {
            if (obj is IComposed composed)
            {
                return PickFirstInternal(composed, in ray, out result);
            }

            if (obj is IRayPickable<T> pickable)
            {
                return pickable.PickFirst(in ray, out result);
            }

            result = PickingResult<T>.Empty;
            return false;
        }
        /// <summary>
        /// Gets the unordered first picking position of the given ray
        /// </summary>
        /// <typeparam name="T">Primitive type</typeparam>
        /// <param name="obj">Object to test</param>
        /// <param name="ray">Ray</param>
        /// <param name="result">Resulting picking result</param>
        /// <returns>Returns true if intersection position found</returns>
        private static bool PickFirstInternal<T>(IComposed obj, in PickingRay ray, out PickingResult<T> result) where T : IRayIntersectable
        {
            var pickComponents = obj.GetComponents<IRayPickable<T>>();

            foreach (var pickable in pickComponents)
            {
                if (pickable.PickFirst(in ray, out var r))
                {
                    result = r;
                    return true;
                }
            }

            result = PickingResult<T>.Empty;
            return false;
        }

        /// <summary>
        /// Gets all picking positions of the given ray
        /// </summary>
        /// <typeparam name="T">Primitive type</typeparam>
        /// <param name="scene">Scene</param>
        /// <param name="ray">Picking ray</param>
        /// <param name="usage">Component usage</param>
        /// <param name="results">Picking results</param>
        /// <returns>Returns true if intersection position found</returns>
        public static bool PickAll<T>(this Scene scene, in PickingRay ray, SceneObjectUsages usage, out ScenePickingResultMultiple<T>[] results) where T : IRayIntersectable
        {
            results = [];

            var cmpList = scene.Components.Get(usage);
            if (cmpList.Length == 0)
            {
                return false;
            }

            var coarseInt = TestCoarse(cmpList, in ray);
            if (coarseInt.Length == 0)
            {
                return false;
            }

            if (ray.PickingParams.HasFlag(PickingHullTypes.Coarse))
            {
                results = new ScenePickingResultMultiple<T>[coarseInt.Length];

                for (int i = 0; i < coarseInt.Length; i++)
                {
                    var coarse = coarseInt[i];

                    results[i] = new ScenePickingResultMultiple<T>(coarse.SceneObject, [new PickingResult<T>(coarse.Position, coarse.Distance, default)]);
                }

                return true;
            }

            return PickAll(coarseInt, in ray, out results, scene.CancellationToken);
        }
        /// <summary>
        /// Gets all picking positions of the given ray
        /// </summary>
        /// <typeparam name="T">Primitive type</typeparam>
        /// <param name="coarse">Coarse picked scene objects</param>
        /// <param name="ray">Ray</param>
        /// <param name="results">Picking results</param>
        /// <param name="cancellationToken">Cancellation token, linked to the scene one</param>
        /// <returns>Returns true if intersection position found</returns>
        private static bool PickAll<T>(CoarsePickingResult[] coarse, in PickingRay ray, out ScenePickingResultMultiple<T>[] results, CancellationToken cancellationToken) where T : IRayIntersectable
        {
            var r = ray;

            //Every slot is written by a different iteration, so no synchronization is needed
            ScenePickingResultMultiple<T>[] picked = new ScenePickingResultMultiple<T>[coarse.Length];
            int count = 0;

            Parallel.For(0, coarse.Length, new ParallelOptions { MaxDegreeOfParallelism = GameEnvironment.DegreeOfParalelism, CancellationToken = cancellationToken }, i =>
            {
                var obj = coarse[i].SceneObject;

                if (PickAllInternal<T>(obj, in r, out var res))
                {
                    picked[Interlocked.Increment(ref count) - 1] = new ScenePickingResultMultiple<T>(obj, res);
                }
            });

            if (count == coarse.Length)
            {
                results = picked;
            }
            else if (count == 0)
            {
                results = [];
            }
            else
            {
                results = new ScenePickingResultMultiple<T>[count];
                Array.Copy(picked, results, count);
            }

            return count != 0;
        }
        /// <summary>
        /// Gets all picking positions of the given ray
        /// </summary>
        /// <typeparam name="T">Primitive type</typeparam>
        /// <param name="obj">Scene object to test</param>
        /// <param name="ray">Ray</param>
        /// <param name="results">Picking results</param>
        /// <returns>Returns true if intersection position found</returns>
        private static bool PickAllInternal<T>(ISceneObject obj, in PickingRay ray, out PickingResult<T>[] results) where T : IRayIntersectable
        {
            if (obj is IComposed composed)
            {
                return PickAllInternal(composed, in ray, out results);
            }

            if (obj is IRayPickable<T> pickable)
            {
                return pickable.PickAll(in ray, out results);
            }

            results = [];

            return false;
        }
        /// <summary>
        /// Gets all picking positions of the given ray
        /// </summary>
        /// <typeparam name="T">Primitive type</typeparam>
        /// <param name="obj">Scene object to test</param>
        /// <param name="ray">Ray</param>
        /// <param name="results">Picking results</param>
        /// <returns>Returns true if intersection position found</returns>
        private static bool PickAllInternal<T>(IComposed obj, in PickingRay ray, out PickingResult<T>[] results) where T : IRayIntersectable
        {
            List<PickingResult<T>> picks = null;

            foreach (var pickable in obj.GetComponents<IRayPickable<T>>())
            {
                if (pickable.PickAll(in ray, out var res))
                {
                    //Only allocated when a component reports picking positions
                    picks ??= [];
                    picks.AddRange(res);
                }
            }

            if (picks == null)
            {
                results = [];

                return false;
            }

            results = [.. picks];

            return true;
        }

        /// <summary>
        /// Gets nearest picking position of the given ray
        /// </summary>
        /// <typeparam name="T">Primitive type</typeparam>
        /// <param name="scene">Scene</param>
        /// <param name="ray">Picking ray</param>
        /// <param name="usage">Component usage</param>
        /// <param name="result">Picking result</param>
        /// <returns>Returns true if intersection position found</returns>
        public static bool PickNearest<T>(this Scene scene, in PickingRay ray, SceneObjectUsages usage, out ScenePickingResult<T> result) where T : IRayIntersectable
        {
            result = new ScenePickingResult<T>();

            //Filter by usage
            var cmpList = scene.Components.Get(usage);
            if (cmpList.Length == 0)
            {
                return false;
            }

            //Coarse filter
            var coarseInt = TestCoarse(cmpList, in ray);
            if (coarseInt.Length == 0)
            {
                return false;
            }

            if (ray.PickingParams.HasFlag(PickingHullTypes.Coarse))
            {
                var coarse = coarseInt[0];

                result = new ScenePickingResult<T>
                {
                    SceneObject = coarse.SceneObject,
                    PickingResult = new PickingResult<T>(coarse.Position, coarse.Distance, default),
                };

                return true;
            }

            //The bounding sphere order does not match the hit distance order, so the nearest hit
            //must be searched over every coarse picked object
            PickingResult<T> nearest = PickingResult<T>.Empty;
            ISceneObject nearestObject = null;

            for (int i = 0; i < coarseInt.Length; i++)
            {
                var obj = coarseInt[i].SceneObject;

                if (PickNearestInternal<T>(obj, in ray, out var res) && res.Distance < nearest.Distance)
                {
                    nearest = res;
                    nearestObject = obj;
                }
            }

            if (nearestObject == null)
            {
                return false;
            }

            result = new ScenePickingResult<T>
            {
                SceneObject = nearestObject,
                PickingResult = nearest,
            };

            return true;
        }
        /// <summary>
        /// Gets the nearest picking position of the given ray over a scene object
        /// </summary>
        /// <typeparam name="T">Primitive type</typeparam>
        /// <param name="obj">Scene object to test</param>
        /// <param name="ray">Ray</param>
        /// <param name="result">Picking result</param>
        /// <returns>Returns true if intersection position found</returns>
        private static bool PickNearestInternal<T>(ISceneObject obj, in PickingRay ray, out PickingResult<T> result) where T : IRayIntersectable
        {
            result = PickingResult<T>.Empty;

            if (obj is IComposed composed)
            {
                foreach (var component in composed.GetComponents<IRayPickable<T>>())
                {
                    if (component.PickNearest(in ray, out var res) && res.Distance < result.Distance)
                    {
                        result = res;
                    }
                }

                return result.Distance < float.MaxValue;
            }

            //Empty results are skipped to avoid reporting objects without picking positions
            if (obj is IRayPickable<T> pickable && pickable.PickNearest(in ray, out var r) && r.Distance < float.MaxValue)
            {
                result = r;

                return true;
            }

            return false;
        }
        /// <summary>
        /// Performs coarse ray picking over the specified scene object collection
        /// </summary>
        /// <param name="collection">Collection to test</param>
        /// <param name="ray">Ray</param>
        /// <returns>Returns a list of ray pickable objects order by distance to ray origin</returns>
        private static CoarsePickingResult[] TestCoarse(ISceneObject[] collection, in PickingRay ray)
        {
            ArgumentNullException.ThrowIfNull(collection);

            if (collection.Length == 0)
            {
                return [];
            }

            //Pre-sized buffer to avoid the collection growth allocations
            CoarsePickingResult[] coarse = new CoarsePickingResult[collection.Length];
            int count = 0;

            foreach (var obj in collection)
            {
                if (obj is IComposed componsed)
                {
                    bool intersection = TestCoarse(componsed, in ray, out var d, out var p);
                    if (intersection)
                    {
                        coarse[count++] = new(obj, d, p);
                    }
                }
                else if (obj is IRayPickable<Triangle> pickable)
                {
                    bool intersection = TestCoarse(pickable, in ray, out var d, out var p);
                    if (intersection)
                    {
                        coarse[count++] = new(obj, d, p);
                    }
                }
            }

            if (count == 0)
            {
                return [];
            }

            //Sort by distance
            if (count == coarse.Length)
            {
                Array.Sort(coarse, 0, count, CoarseDistanceComparer.Instance);

                return coarse;
            }

            var sorted = new CoarsePickingResult[count];
            Array.Copy(coarse, sorted, count);
            Array.Sort(sorted, 0, count, CoarseDistanceComparer.Instance);

            return sorted;
        }
        /// <summary>
        /// Performs picking between the specified ray and the bounding volume of the object
        /// </summary>
        /// <param name="componsed">Componsed object to test</param>
        /// <param name="ray">Ray</param>
        /// <param name="distance">Returns the picking distance if any intersection exists</param>
        /// <param name="position">Returns the picking intersection position if exists</param>
        /// <returns>Returns true if exists intersection between the ray and the bounding volume of the object, into the maximum distance</returns>
        private static bool TestCoarse(IComposed componsed, in PickingRay ray, out float distance, out Vector3 position)
        {
            distance = float.MaxValue;
            position = Vector3.Zero;

            bool picked = false;

            foreach (var pickable in componsed.GetComponents<IRayPickable<Triangle>>())
            {
                //Every component must be tested to report the nearest bounding sphere hit
                if (TestCoarse(pickable, in ray, out var d, out var p) && d < distance)
                {
                    distance = d;
                    position = p;
                    picked = true;
                }
            }

            return picked;
        }
        /// <summary>
        /// Performs picking between the specified ray and the bounding volume of the object
        /// </summary>
        /// <typeparam name="T">Primitive type</typeparam>
        /// <param name="obj">Object to test</param>
        /// <param name="ray">Ray</param>
        /// <param name="distance">Returns the picking distance if any intersection exists</param>
        /// <param name="position">Returns the picking intersection position if exists</param>
        /// <returns>Returns true if exists intersection between the ray and the bounding volume of the object, into the maximum distance</returns>
        private static bool TestCoarse<T>(IRayPickable<T> obj, in PickingRay ray, out float distance, out Vector3 position) where T : IRayIntersectable
        {
            var bsph = obj.GetBoundingSphere();
            return Collision.RayIntersectsSphere(in ray, in bsph, out distance, out position);
        }

        /// <summary>
        /// Gets the unordered first picking position of the given ray list
        /// </summary>
        /// <typeparam name="T">Primitive type</typeparam>
        /// <param name="scene">Scene</param>
        /// <param name="rayList">Picking ray list</param>
        /// <param name="usage">Component usage</param>
        /// <param name="callback">Result callback</param>
        /// <param name="cancellationToken">Cancellation token, linked to the scene one</param>
        public static Task PickFirstAsync<T>(this Scene scene, PickingRay[] rayList, SceneObjectUsages usage, Action<(bool, ScenePickingResult<T>)[]> callback, CancellationToken cancellationToken = default) where T : IRayIntersectable
        {
            return PickFirstAsync(scene, rayList, usage, callback, 0, cancellationToken);
        }
        /// <summary>
        /// Gets the unordered first picking position of the given ray list
        /// </summary>
        /// <typeparam name="T">Primitive type</typeparam>
        /// <param name="scene">Scene</param>
        /// <param name="rayList">Picking ray list</param>
        /// <param name="usage">Component usage</param>
        /// <param name="callback">Result callback</param>
        /// <param name="cancellationToken">Cancellation token, linked to the scene one</param>
        /// <param name="maxDegreeOfParallelism">Maximum degree of parallelism for the ray tests, zero keeps the global degree</param>
        public static Task PickFirstAsync<T>(this Scene scene, PickingRay[] rayList, SceneObjectUsages usage, Action<(bool, ScenePickingResult<T>)[]> callback, int maxDegreeOfParallelism, CancellationToken cancellationToken = default) where T : IRayIntersectable
        {
            return Task.Run(() =>
            {
                var query = new (bool, ScenePickingResult<T>)[rayList.Length];

                Query(
                    scene,
                    rayList.Length,
                    i =>
                    {
                        bool found = PickFirst<T>(scene, in rayList[i], usage, out var result);

                        query[i] = (found, result);
                    },
                    cancellationToken,
                    maxDegreeOfParallelism);

                callback(query);
            },
            cancellationToken);
        }
        /// <summary>
        /// Gets all picking positions of the given ray list
        /// </summary>
        /// <typeparam name="T">Primitive type</typeparam>
        /// <param name="scene">Scene</param>
        /// <param name="rayList">Picking ray list</param>
        /// <param name="usage">Component usage</param>
        /// <param name="callback">Result callback</param>
        /// <param name="cancellationToken">Cancellation token, linked to the scene one</param>
        public static Task PickAllAsync<T>(this Scene scene, PickingRay[] rayList, SceneObjectUsages usage, Action<(bool, ScenePickingResultMultiple<T>[])[]> callback, CancellationToken cancellationToken = default) where T : IRayIntersectable
        {
            return Task.Run(() =>
            {
                var query = new (bool, ScenePickingResultMultiple<T>[])[rayList.Length];

                Query(
                    scene,
                    rayList.Length,
                    i =>
                    {
                        bool found = PickAll<T>(scene, in rayList[i], usage, out var results);

                        query[i] = (found, results);
                    },
                    cancellationToken);

                callback(query);
            },
            cancellationToken);
        }
        /// <summary>
        /// Gets nearest picking position of the given ray list
        /// </summary>
        /// <typeparam name="T">Primitive type</typeparam>
        /// <param name="scene">Scene</param>
        /// <param name="rayList">Picking ray list</param>
        /// <param name="usage">Component usage</param>
        /// <param name="callback">Result callback</param>
        /// <param name="cancellationToken">Cancellation token, linked to the scene one</param>
        public static Task PickNearestAsync<T>(this Scene scene, PickingRay[] rayList, SceneObjectUsages usage, Action<(bool, ScenePickingResult<T>)[]> callback, CancellationToken cancellationToken = default) where T : IRayIntersectable
        {
            return Task.Run(() =>
            {
                var query = new (bool, ScenePickingResult<T>)[rayList.Length];

                Query(
                    scene,
                    rayList.Length,
                    i =>
                    {
                        bool found = PickNearest<T>(scene, in rayList[i], usage, out var result);

                        query[i] = (found, result);
                    },
                    cancellationToken);

                callback(query);
            },
            cancellationToken);
        }

        /// <summary>
        /// Runs the picking work over the ray indexes, tied to the scene lifetime
        /// </summary>
        /// <param name="scene">Scene owning the query</param>
        /// <param name="length">Ray count</param>
        /// <param name="action">Work to perform per ray index</param>
        /// <param name="cancellationToken">Additional cancellation token</param>
        /// <param name="maxDegreeOfParallelism">Degree of parallelism override, zero keeps the global degree</param>
        /// <remarks>
        /// Neither the scene disposal nor the caller cancellation throws: the token is never handed to the
        /// parallel loop, each item checks it and breaks out instead, so the rays left unprocessed keep
        /// their default no hit result and the caller callback still runs, never leaving the requester
        /// hanging. What cancels the task is a token already cancelled before the query starts, since the
        /// task is built carrying it
        /// </remarks>
        private static void Query(Scene scene, int length, Action<int> action, CancellationToken cancellationToken, int maxDegreeOfParallelism = 0)
        {
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(scene.CancellationToken, cancellationToken);

            //A positive override softens the caller burst, the rest keeps the global degree
            int degree = maxDegreeOfParallelism > 0 ? maxDegreeOfParallelism : GameEnvironment.DegreeOfParalelism;

            //Handing the token to the loop would make it throw, the items watch it and stop instead
            Parallel.For(0, length, new ParallelOptions { MaxDegreeOfParallelism = degree }, (i, state) =>
            {
                if (linked.IsCancellationRequested)
                {
                    state.Break();

                    return;
                }

                action(i);
            });
        }

        /// <summary>
        /// Coarse picking result distance comparer
        /// </summary>
        /// <remarks>
        /// Singleton instance to avoid the allocations of a comparer delegate
        /// </remarks>
        sealed class CoarseDistanceComparer : IComparer<CoarsePickingResult>
        {
            /// <summary>
            /// Comparer instance
            /// </summary>
            public static readonly CoarseDistanceComparer Instance = new();

            /// <inheritdoc/>
            public int Compare(CoarsePickingResult x, CoarsePickingResult y)
            {
                return x.Distance.CompareTo(y.Distance);
            }
        }
    }
}
