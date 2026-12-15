using Engine.Collections.Generic;
using Engine.Common;
using Engine.Mathematics;
using System.Collections.Generic;

namespace Engine.Collections.Helpers
{
    /// <summary>
    /// Picking quad-tree node helper
    /// </summary>
    /// <typeparam name="T">Node type</typeparam>
    static class PickingQuadTreeNodeHelper<T> where T : IVertexList, IRayIntersectable
    {
        /// <summary>
        /// Pick nearest position
        /// </summary>
        /// <param name="node">Node</param>
        /// <param name="ray">Ray</param>
        /// <param name="result">Pick result</param>
        /// <returns>Returns true if picked position found</returns>
        public static bool PickNearest(PickingQuadTreeNode<T> node, in PickingRay ray, out PickingResult<T> result)
        {
            var bbox = node.BoundingBox;
            var inBox = Collision.RayIntersectsBox(in ray, in bbox, out _);
            if (!inBox)
            {
                result = PickingResult<T>.Empty;
                return false;
            }

            if (node.IsLeaf)
            {
                return RayPickingHelper.PickNearestFromList(node.GetItems(), in ray, out result);
            }
            else
            {
                return PickNearestNode(node, in ray, out result);
            }
        }
        /// <summary>
        /// Pick nearest position in the node collection
        /// </summary>
        /// <param name="node">Node</param>
        /// <param name="ray">Ray</param>
        /// <param name="result">Pick result</param>
        /// <returns>Returns true if picked position found</returns>
        private static bool PickNearestNode(PickingQuadTreeNode<T> node, in PickingRay ray, out PickingResult<T> result)
        {
            var boxHitsByDistance = FindContacts(node, in ray);
            if (boxHitsByDistance.Count == 0)
            {
                result = PickingResult<T>.Empty;
                return false;
            }

            bool intersect = false;
            var bestHit = PickingResult<T>.Empty;

            foreach (var hitNode in boxHitsByDistance.Values)
            {
                // check that the intersection is closer than the nearest intersection found thus far
                var inItem = PickNearest(hitNode, in ray, out var thisHit);
                if (!inItem)
                {
                    continue;
                }

                if (thisHit.Distance < bestHit.Distance)
                {
                    // if we have found a closer intersection store the new closest intersection
                    bestHit = thisHit;
                    intersect = true;
                }
            }

            result = bestHit;
            return intersect;
        }
        /// <summary>
        /// Finds children contacts by distance to hit in bounding box
        /// </summary>
        /// <param name="node">Node</param>
        /// <param name="ray">Ray</param>
        /// <returns>Returns a sorted by distance node list</returns>
        private static SortedDictionary<float, PickingQuadTreeNode<T>> FindContacts(PickingQuadTreeNode<T> node, in PickingRay ray)
        {
            SortedDictionary<float, PickingQuadTreeNode<T>> boxHitsByDistance = [];

            foreach (var child in node.GetChildren())
            {
                var obb = child.BoundingBox;
                if (Collision.RayIntersectsBox(in ray, in obb, out float d))
                {
                    while (boxHitsByDistance.ContainsKey(d))
                    {
                        // avoid duplicate keys
                        d += 0.0001f;
                    }

                    boxHitsByDistance.Add(d, child);
                }
            }

            return boxHitsByDistance;
        }

        /// <summary>
        /// Pick first position
        /// </summary>
        /// <param name="node">Node</param>
        /// <param name="ray">Ray</param>
        /// <param name="result">Pick result</param>
        /// <returns>Returns true if picked position found</returns>
        public static bool PickFirst(PickingQuadTreeNode<T> node, in PickingRay ray, out PickingResult<T> result)
        {
            var bbox = node.BoundingBox;
            var inBox = Collision.RayIntersectsBox(in ray, in bbox, out _);
            if (!inBox)
            {
                result = PickingResult<T>.Empty;
                return false;
            }

            if (node.IsLeaf)
            {
                return RayPickingHelper.PickFirstFromList(node.GetItems(), in ray, out result);
            }
            else
            {
                return PickFirstNode(node, in ray, out result);
            }
        }
        /// <summary>
        /// Pick first position in the node collection
        /// </summary>
        /// <param name="node">Node</param>
        /// <param name="ray">Ray</param>
        /// <param name="result">Pick result</param>
        /// <returns>Returns true if picked position found</returns>
        private static bool PickFirstNode(PickingQuadTreeNode<T> node, in PickingRay ray, out PickingResult<T> result)
        {
            foreach (var child in node.GetChildren())
            {
                var bbox = child.BoundingBox;
                var inBox = Collision.RayIntersectsBox(in ray, in bbox, out _);
                if (!inBox)
                {
                    continue;
                }

                var inItem = PickFirst(child, in ray, out var thisHit);
                if (!inItem)
                {
                    continue;
                }

                result = thisHit;
                return true;
            }

            result = PickingResult<T>.Empty;
            return false;
        }

        /// <summary>
        /// Pick all position
        /// </summary>
        /// <param name="node">Node</param>
        /// <param name="ray">Ray</param>
        /// <param name="results">Pick results</param>
        /// <returns>Returns true if picked position found</returns>
        public static bool PickAll(PickingQuadTreeNode<T> node, in PickingRay ray, out PickingResult<T>[] results)
        {
            var bbox = node.BoundingBox;
            var inBox = Collision.RayIntersectsBox(in ray, in bbox, out _);
            if (!inBox)
            {
                results = [];

                return false;
            }

            if (node.IsLeaf)
            {
                return RayPickingHelper.PickAllFromlist(node.GetItems(), in ray, out results);
            }
            else
            {
                return PickAllNode(node, in ray, out results);
            }
        }
        /// <summary>
        /// Pick all position in the node collection
        /// </summary>
        /// <param name="node">Node</param>
        /// <param name="ray">Ray</param>
        /// <param name="results">Pick results</param>
        /// <returns>Returns true if picked position found</returns>
        private static bool PickAllNode(PickingQuadTreeNode<T> node, in PickingRay ray, out PickingResult<T>[] results)
        {
            bool intersect = false;

            List<PickingResult<T>> hits = [];

            foreach (var child in node.GetChildren())
            {
                var bbox = child.BoundingBox;
                var inBox = Collision.RayIntersectsBox(in ray, in bbox, out _);
                if (!inBox)
                {
                    continue;
                }

                var inItem = PickAll(child, in ray, out var thisHits);
                if (!inItem)
                {
                    continue;
                }

                for (int i = 0; i < thisHits.Length; i++)
                {
                    var h = thisHits[i];
                    if (!hits.Contains(h))
                    {
                        hits.Add(h);
                    }
                }

                intersect = true;
            }

            results = [.. hits];

            return intersect;
        }
    }
}
