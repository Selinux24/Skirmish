using Engine.BuiltIn.Format;
using Engine.Collections;
using Engine.Common;
using Engine.Mathematics;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Engine.BuiltIn.Components.Foliage
{
    /// <summary>
    /// Foliage patch
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    class FoliagePatch(QuadTreeNode node)
    {
        /// <summary>
        /// Maximum number of elements in patch
        /// </summary>
        public const int MAX = 1024 * 4;

        /// <summary>
        /// Foliage patch id static counter
        /// </summary>
        private static int ID = 0;
        /// <summary>
        /// Gets the next instance Id
        /// </summary>
        /// <returns>Returns the next Instance Id</returns>
        private static int GetID()
        {
            return ++ID;
        }

        /// <summary>
        /// Foliage generated data
        /// </summary>
        private readonly VertexBillboard[] foliageData = new VertexBillboard[MAX];
        /// <summary>
        /// Foliage data count
        /// </summary>
        private int foliageCount = 0;
        /// <summary>
        /// Temporal planting data
        /// </summary>
        private readonly ConcurrentBag<VertexBillboard> tmpData = [];

        /// <summary>
        /// Patch id
        /// </summary>
        public readonly int Id = GetID();
        /// <summary>
        /// Parent node
        /// </summary>
        public QuadTreeNode Node { get; private set; } = node ?? throw new ArgumentNullException(nameof(node));
        /// <summary>
        /// Foliage map channel
        /// </summary>
        public int Channel { get; set; } = -1;
        /// <summary>
        /// Foliage populated flag
        /// </summary>
        public bool Planted { get; protected set; } = false;
        /// <summary>
        /// Foliage populating flag
        /// </summary>
        public bool Planting { get; protected set; } = false;
        /// <summary>
        /// Returns true if the path has foliage data
        /// </summary>
        public bool HasData
        {
            get
            {
                return foliageCount > 0;
            }
        }
        /// <summary>
        /// Assigned buffer
        /// </summary>
        public FoliageBuffer Buffer { get; protected set; }
        /// <summary>
        /// Gets whether the patch is ready for drawing
        /// </summary>
        public bool ReadyForDrawing
        {
            get
            {
                return Planted && HasData && Buffer?.Ready == true;
            }
        }

        /// <summary>
        /// Calculates a list of points in the specified bounds
        /// </summary>
        /// <param name="scene">Scene</param>
        /// <param name="map">Foliage map</param>
        /// <param name="description">Foliage descripton</param>
        /// <param name="gbbox">Global bounding box</param>
        /// <param name="nbbox">Node bounding box</param>
        /// <param name="callback">Planted callback</param>
        /// <param name="cancellationToken">Cancellation token, linked to the scene one</param>
        /// <returns>Returns generated vertex data</returns>
        private Task CalculatePoints(Scene scene, FoliageMap map, FoliageMapChannel description, BoundingBox gbbox, BoundingBox nbbox, Action callback, CancellationToken cancellationToken)
        {
            //Skip overlapping requests: the patch stays unplanted and its owner reprocesses it on the next pass
            if (Planting)
            {
                return Task.CompletedTask;
            }

            Planting = true;

            tmpData.Clear();

            Random rnd = new(description.Seed);

            //Ground components with an analytical surface sampler are queried directly, no ray tests needed
            var sampler = scene.Components.First<IGroundSampler>(SceneObjectUsages.Ground);
            if (sampler != null)
            {
                PlantWithSampler(sampler, map, description, gbbox, nbbox, rnd, callback);

                return Task.CompletedTask;
            }

            var rayList = CalculatePickingRays(scene, map, description, gbbox, nbbox, rnd);

            int degree = Math.Max(1, GameEnvironment.DegreeOfParalelism / 2);

            //Half of the global parallelism softens the ray test bursts of the mesh path
            return scene.PickFirstAsync(rayList, SceneObjectUsages.Ground, ((bool, ScenePickingResult<Triangle>)[] res) =>
            {
                foreach (var (found, r) in res)
                {
                    Vector2 size = new(
                        rnd.NextSingle(description.MinSize.X, description.MaxSize.X),
                        rnd.NextSingle(description.MinSize.Y, description.MaxSize.Y));

                    if (found)
                    {
                        tmpData.Add(new()
                        {
                            Position = r.PickingResult.Position,
                            Size = size,
                        });
                    }
                }

                FinishPlanting(callback);
            }, 
            degree,
            cancellationToken);
        }
        /// <summary>
        /// Plants sampling the ground surface analytically, without ray tests
        /// </summary>
        /// <param name="sampler">Ground surface sampler</param>
        /// <param name="map">Foliage map</param>
        /// <param name="description">Foliage descripton</param>
        /// <param name="gbbox">Global bounding box</param>
        /// <param name="nbbox">Node bounding box</param>
        /// <param name="rnd">Randomizer</param>
        /// <param name="callback">Planted callback</param>
        private void PlantWithSampler(IGroundSampler sampler, FoliageMap map, FoliageMapChannel description, BoundingBox gbbox, BoundingBox nbbox, Random rnd, Action callback)
        {
            int count = (int)MathF.Min(MAX, MAX * description.Density);

            for (int i = 0; i < count; i++)
            {
                if (!CalculatePoint(map, description, gbbox, nbbox, rnd, out var pos))
                {
                    continue;
                }

                if (!sampler.TryGetSurfaceHeight(pos, out float y))
                {
                    continue;
                }

                tmpData.Add(new()
                {
                    Position = new Vector3(pos.X, y, pos.Z),
                    Size = new(
                        rnd.NextSingle(description.MinSize.X, description.MaxSize.X),
                        rnd.NextSingle(description.MinSize.Y, description.MaxSize.Y)),
                });
            }

            FinishPlanting(callback);
        }
        /// <summary>
        /// Copies the temporal planting data into the patch data and completes the planting
        /// </summary>
        /// <param name="callback">Planted callback</param>
        private void FinishPlanting(Action callback)
        {
            var array = tmpData.ToArray();
            Array.Copy(array, foliageData, array.Length);
            foliageCount = array.Length;

            Planting = false;
            Planted = true;

            callback?.Invoke();
        }
        /// <summary>
        /// Calculates a picking ray list to test over terrain
        /// </summary>
        /// <param name="scene">Scene</param>
        /// <param name="map">Foliage map</param>
        /// <param name="description">Foliage descripton</param>
        /// <param name="gbbox">Global bounding box</param>
        /// <param name="nbbox">Node bounding box</param>
        /// <param name="rnd">Randomizer</param>
        private static PickingRay[] CalculatePickingRays(Scene scene, FoliageMap map, FoliageMapChannel description, BoundingBox gbbox, BoundingBox nbbox, Random rnd)
        {
            List<PickingRay> res = [];

            int count = (int)MathF.Min(MAX, MAX * description.Density);

            for (int i = 0; i < count; i++)
            {
                if (!CalculatePoint(map, description, gbbox, nbbox, rnd, out var pos))
                {
                    continue;
                }

                var ray = scene.GetTopDownRay(in pos, PickingHullTypes.FacingOnly | PickingHullTypes.Geometry);

                res.Add(ray);
            }

            return [.. res];
        }
        /// <summary>
        /// Calculates a point
        /// </summary>
        /// <param name="map">Foliage map</param>
        /// <param name="description">Foliage descripton</param>
        /// <param name="gbbox">Relative bounding box to plant</param>
        /// <param name="nbbox">Node box</param>
        /// <param name="rnd">Randomizer</param>
        /// <param name="pos">Resulting point</param>
        private static bool CalculatePoint(FoliageMap map, FoliageMapChannel description, BoundingBox gbbox, BoundingBox nbbox, Random rnd, out Vector3 pos)
        {
            Vector2 min = new(gbbox.Minimum.X, gbbox.Minimum.Z);
            Vector2 max = new(gbbox.Maximum.X, gbbox.Maximum.Z);

            pos = new(
                rnd.NextSingle(nbbox.Minimum.X, nbbox.Maximum.X),
                nbbox.Maximum.Y + 1f,
                rnd.NextSingle(nbbox.Minimum.Z, nbbox.Maximum.Z));

            bool plant = false;
            if (map != null)
            {
                var c = map.GetRelative(pos, min, max);

                if (c[description.Index] > 0)
                {
                    plant = rnd.NextSingle(0, 1) < c[description.Index];
                }
            }
            else
            {
                plant = true;
            }

            return plant;
        }

        /// <summary>
        /// Launches foliage population
        /// </summary>
        /// <param name="scene">Scene</param>
        /// <param name="map">Foliage map</param>
        /// <param name="description">Terrain vegetation description</param>
        /// <param name="gbbox">Global bounding box</param>
        /// <param name="nbbox">Node bounding box</param>
        /// <param name="callback">Planted callback</param>
        /// <param name="cancellationToken">Cancellation token, linked to the scene one</param>
        public Task Plant(Scene scene, FoliageMap map, FoliageMapChannel description, BoundingBox gbbox, BoundingBox nbbox, Action callback, CancellationToken cancellationToken)
        {
            Channel = description.Index;

            return CalculatePoints(scene, map, description, gbbox, nbbox, callback, cancellationToken);
        }
        /// <summary>
        /// Sorts the internal data by distance to eye position. Far first if transparency specified, near first otherwise
        /// </summary>
        /// <param name="eyePosition">Eye position</param>
        /// <param name="transparent">Use transparency</param>
        public void SortData(Vector3 eyePosition, bool transparent)
        {
            //Sort data
            Array.Sort(foliageData, (obj1, obj2) =>
            {
                int f = transparent ? -1 : 1;

                var d1 = f * Vector3.DistanceSquared(obj1.Position, eyePosition);
                var d2 = f * Vector3.DistanceSquared(obj2.Position, eyePosition);

                return d1.CompareTo(d2);
            });
        }
        /// <summary>
        /// Get foliage data
        /// </summary>
        public VertexBillboard[] GetData()
        {
            if (foliageCount <= 0)
            {
                return [];
            }

            return [.. foliageData];
        }

        /// <summary>
        /// Associates the buffer to the current patch
        /// </summary>
        /// <param name="buffer">Buffer</param>
        public void SetBuffer(FoliageBuffer buffer)
        {
            Buffer = buffer;
            Buffer?.Clear();
        }
        /// <summary>
        /// Attaches the specified patch to buffer
        /// </summary>
        /// <param name="dc">Device context</param>
        /// <returns>False when the buffer write could not be produced</returns>
        public bool WriteData(IEngineDeviceContext dc)
        {
            if (Buffer == null)
            {
                return true;
            }

            var data = GetData();
            if (data.Length == 0)
            {
                return true;
            }

            return Buffer.WriteData(dc, data);
        }

        /// <inheritdoc/>
        public override string ToString()
        {
            return $"{Id}.Channel_{Channel} => Planted: {Planted}; HasData: {HasData}; {Buffer}";
        }
    }
}
