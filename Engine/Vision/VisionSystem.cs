using Engine.Mathematics;
using System;
using System.Collections.Generic;

namespace Engine.Vision
{
    /// <summary>
    /// On-demand vision queries: area detection and line of sight
    /// </summary>
    public static class VisionSystem
    {
        /// <summary>
        /// Gets the scene objects detected by the vision area (area test only)
        /// </summary>
        public static ISceneObject[] Query(Scene scene, VisionArea area)
        {
            List<ISceneObject> results = [];
            foreach (ISceneObject obj in GetCandidates(scene, area.DetectionLayers))
            {
                if (GetPosition(obj) is Vector3 position && area.Contains(position))
                {
                    results.Add(obj);
                }
            }
            return [.. results];
        }

        /// <summary>
        /// Gets the scene objects visible from the vision area (area and line of sight)
        /// </summary>
        public static ISceneObject[] QueryVisible(Scene scene, VisionArea area)
        {
            List<ISceneObject> results = [];
            foreach (ISceneObject obj in Query(scene, area))
            {
                if (GetPosition(obj) is Vector3 position && HasLineOfSight(scene, area.Origin, position, area.OcclusionLayers))
                {
                    results.Add(obj);
                }
            }
            return [.. results];
        }

        /// <summary>
        /// Tests whether the line of sight between two points is clear. Collects occluders internally.
        /// </summary>
        public static bool HasLineOfSight(Scene scene, Vector3 from, Vector3 to, ObjectLayers occlusionLayers)
            => HasLineOfSight(scene, from, to, CollectOccluders(scene, occlusionLayers));

        /// <summary>
        /// Tests whether the line of sight between two points is clear against a pre-collected set of occluders
        /// </summary>
        public static bool HasLineOfSight(Scene scene, Vector3 from, Vector3 to, IEnumerable<ISceneObject> occluders)
        {
            float distance = Vector3.Distance(from, to);
            if (distance <= 0f)
            {
                return true;
            }
            VisionRayHit hit = CastRay(scene, from, to - from, distance, occluders);
            return !hit.Hit || hit.Distance >= distance - MathF.Max(distance * 0.01f, 0.01f);
        }

        /// <summary>
        /// Collects the scene objects that can occlude vision for the given layers. Call once and
        /// reuse the result across many rays to avoid re-querying the scene per ray.
        /// </summary>
        public static ISceneObject[] CollectOccluders(Scene scene, ObjectLayers occlusionLayers)
            => [.. scene.Components.Get(SceneObjectUsages.Object | SceneObjectUsages.Agent, o => o.Active && (o.Layers & occlusionLayers) != 0)];

        /// <summary>
        /// Casts a ray against occluders and terrain, returning the first hit. Collects occluders internally.
        /// </summary>
        public static VisionRayHit CastRay(Scene scene, Vector3 from, Vector3 direction, float maxDistance, ObjectLayers occlusionLayers)
            => CastRay(scene, from, direction, maxDistance, CollectOccluders(scene, occlusionLayers));

        /// <summary>
        /// Casts a ray against a pre-collected set of occluders and terrain, returning the first hit
        /// </summary>
        public static VisionRayHit CastRay(Scene scene, Vector3 from, Vector3 direction, float maxDistance, IEnumerable<ISceneObject> occluders)
        {
            direction = Vector3.Normalize(direction);
            Vector3 target = from + direction * maxDistance;
            var ray = new PickingRay(from, direction, PickingHullTypes.Default, maxDistance);

            bool hit = false;
            float best = maxDistance;
            Vector3 bestPosition = default;
            bool terrain = false;

            if (scene.PickNearest<Triangle>(in ray, SceneObjectUsages.Ground, out var ground) && ground.PickingResult.Distance < best)
            {
                best = ground.PickingResult.Distance;
                bestPosition = ground.PickingResult.Position;
                terrain = true;
                hit = true;
            }

            foreach (ISceneObject obj in occluders)
            {
                if (obj is not IRayPickable<Triangle> pickable)
                {
                    continue;
                }
                BoundingSphere bsph = pickable.GetBoundingSphere();
                if (!Collision.RayIntersectsSphere(in ray, in bsph, out _))
                {
                    continue;
                }
                // Skip the occluder that contains the ray end (the target itself)
                if (Vector3.Distance(bsph.Center, target) <= bsph.Radius)
                {
                    continue;
                }
                if (pickable.PickNearest(in ray, out var result) && result.Distance < best)
                {
                    best = result.Distance;
                    bestPosition = result.Position;
                    terrain = false;
                    hit = true;
                }
            }

            return new VisionRayHit(hit, best, bestPosition, terrain);
        }

        /// <summary>
        /// Gets the position of a scene object, if any
        /// </summary>
        public static Vector3? GetPosition(ISceneObject obj)
        {
            if (obj is ITransformable3D transformable)
            {
                return transformable.Manipulator.Position;
            }
            if (obj is ITransform transform)
            {
                return transform.Position;
            }
            return null;
        }

        private static ISceneObject[] GetCandidates(Scene scene, ObjectLayers layers)
        {
            return scene.Components.Get(SceneObjectUsages.Object | SceneObjectUsages.Agent, o => o.Active && (o.Layers & layers) != 0);
        }
    }

    /// <summary>
    /// Ray cast result against occluders and terrain
    /// </summary>
    public readonly struct VisionRayHit(bool hit, float distance, Vector3 position, bool terrain)
    {
        /// <summary>
        /// Whether the ray hit something
        /// </summary>
        public readonly bool Hit = hit;
        /// <summary>
        /// Distance from the ray origin to the hit
        /// </summary>
        public readonly float Distance = distance;
        /// <summary>
        /// Hit position
        /// </summary>
        public readonly Vector3 Position = position;
        /// <summary>
        /// Whether the hit is the terrain
        /// </summary>
        public readonly bool Terrain = terrain;
    }
}