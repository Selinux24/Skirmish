using Engine.BuiltIn.Components.Geometry;
using Engine.Common;
using Engine.Mathematics;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Engine.Vision
{
    /// <summary>
    /// Draws the vision area on the terrain: the visible fan clipped by obstacles, and the line of sight to detected objects
    /// </summary>
    public sealed class VisionAreaDrawer(Scene scene, string id, string name) : BaseSceneObject<SceneObjectDescription>(scene, id, name)
    {
        private GeometryColorDrawer<Triangle> fanDrawer = null;
        private GeometryColorDrawer<Line3D> sightDrawer = null;
        private GeometryColorDrawer<Line3D> rayDrawer = null;
        private bool raysVisible = true;

        /// <summary>
        /// Gets or sets whether blocked line-of-sight lines (red) are drawn. Scenes drawing their
        /// own blocked sight visualization can turn them off
        /// </summary>
        public bool BlockedSightVisible { get; set; } = true;

        private readonly Color4 fanColor = new(0.0f, 0.5f, 1.0f, 0.35f);
        private readonly Color4 visibleColor = new(0.0f, 1.0f, 0.0f, 0.9f);
        private readonly Color4 blockedColor = new(1.0f, 0.0f, 0.0f, 0.9f);

        // Incremental render pass state (spreads ray casts across frames)
        private List<VisionArea> passAreas = null;
        private List<Color4> passColors = null;
        private Dictionary<Color4, List<Triangle>> passFan = null;
        private List<Line3D> passVisible = null;
        private List<Line3D> passBlocked = null;
        private ISceneObject[] passOccluders = null;
        private Vector3 passPrevPoint;
        private int passAreaIndex;
        private int passRayIndex;
        private int passRayCount;
        private int passRaysPerFrame;
        private bool passActive;
        //Whether the current area already cast its initial fan point and collected its occluders
        private bool passAreaStarted;
        private List<Line3D> passRayHit = null;
        private List<Line3D> passRayMiss = null;

        /// <summary>
        /// Creates the underlying geometry drawers
        /// </summary>
        public async Task Initialize()
        {
            fanDrawer = await Scene.AddComponentUI<GeometryColorDrawer<Triangle>, GeometryColorDrawerDescription<Triangle>>($"{Id}_fan", $"{Name} Fan", new GeometryColorDrawerDescription<Triangle> { Count = 10000 });
            fanDrawer.Visible = false;
            sightDrawer = await Scene.AddComponentUI<GeometryColorDrawer<Line3D>, GeometryColorDrawerDescription<Line3D>>($"{Id}_sight", $"{Name} Sight", new GeometryColorDrawerDescription<Line3D> { Count = 10000 });
            sightDrawer.Visible = false;
            // Debug rays are drawn above the fan (LayerUIEffects > LayerUI)
            rayDrawer = await Scene.AddComponentUI<GeometryColorDrawer<Line3D>, GeometryColorDrawerDescription<Line3D>>($"{Id}_rays", $"{Name} Rays", new GeometryColorDrawerDescription<Line3D> { Count = 10000 }, Scene.LayerUIEffects);
            rayDrawer.Visible = false;
        }

        /// <summary>
        /// Shows or hides the drawer
        /// </summary>
        public void SetVisible(bool visible)
        {
            fanDrawer?.Visible = visible;
            sightDrawer?.Visible = visible;
            rayDrawer?.Visible = visible && raysVisible;
        }
        /// <summary>
        /// Shows or hides the debug rays independently of the rest of the drawers
        /// </summary>
        public void SetRaysVisible(bool visible)
        {
            raysVisible = visible;
            rayDrawer?.Visible = visible;
        }

        /// <summary>
        /// Clears the drawn geometry
        /// </summary>
        public void Clear()
        {
            fanDrawer?.Clear();
            sightDrawer?.Clear();
            rayDrawer?.Clear();
            passRayHit = null;
            passRayMiss = null;
            passActive = false;
            passAreas = null;
            passColors = null;
            passFan = null;
            passVisible = null;
            passBlocked = null;
            passOccluders = null;
            passAreaIndex = 0;
            passRayIndex = 0;
            passAreaStarted = false;
        }

        /// <summary>Whether an incremental render pass is in progress</summary>
        public bool IsRendering => passActive;

        /// <summary>
        /// Renders a single vision area entirely within one frame
        /// </summary>
        public void Render(VisionArea area, int rays = 64)
            => Render([area], [fanColor], rays);

        /// <summary>
        /// Renders several vision areas (each with its own fan color) entirely within one frame
        /// </summary>
        public void Render(IEnumerable<VisionArea> areas, IEnumerable<Color4> colors, int rays = 64)
        {
            StartRender(areas, colors, rays, int.MaxValue);
            while (passActive)
            {
                UpdatePass();
            }
        }

        /// <summary>
        /// Begins an incremental render pass. The ray casts are spread across frames via <see cref="UpdatePass"/>
        /// </summary>
        public void StartRender(IEnumerable<VisionArea> areas, IEnumerable<Color4> colors, int rays = 64, int raysPerFrame = 8)
        {
            if (fanDrawer == null || sightDrawer == null)
            {
                return;
            }

            passAreas = [.. areas];
            passColors = [.. colors];
            passFan = [];
            passVisible = [];
            passBlocked = [];
            passRayHit = [];
            passRayMiss = [];
            passRayCount = Math.Max(1, rays);
            passRaysPerFrame = Math.Max(1, raysPerFrame);
            passAreaIndex = 0;
            passRayIndex = 0;
            passAreaStarted = false;
            passActive = passAreas.Count > 0;
        }

        /// <summary>
        /// Advances the current render pass by one frame's worth of ray casts. Commits the geometry when the pass completes.
        /// </summary>
        public void UpdatePass()
        {
            if (!passActive || fanDrawer == null || sightDrawer == null)
            {
                return;
            }

            int budget = passRaysPerFrame;
            while (budget > 0 && passAreaIndex < passAreas.Count)
            {
                VisionArea area = passAreas[passAreaIndex];
                Color4 color = passColors[passAreaIndex];
                Vector3 origin = area.Origin;
                Vector3 direction = Vector3.Normalize(area.Direction);
                Vector3 right = ComputeRight(direction);

                if (!passAreaStarted)
                {
                    // Collect occluders once per area and reuse across all its rays
                    passOccluders = VisionSystem.CollectOccluders(Scene, area.OcclusionLayers);
                    BuildSight(area, passOccluders, passVisible, passBlocked);
                    if (!passFan.TryGetValue(color, out _))
                    {
                        List<Triangle> triangles = [];
                        passFan[color] = triangles;
                    }
                    passPrevPoint = GetFanPoint(area, origin, direction, right, -area.Angle, passOccluders);
                    passAreaStarted = true;
                    budget--;
                }

                while (budget > 0 && passRayIndex < passRayCount)
                {
                    float angle = -area.Angle + 2f * area.Angle * (passRayIndex + 1) / passRayCount;
                    Vector3 point = GetFanPoint(area, origin, direction, right, angle, passOccluders);
                    passFan[color].Add(new Triangle(origin, passPrevPoint, point));
                    passPrevPoint = point;
                    passRayIndex++;
                    budget--;
                }

                if (passRayIndex >= passRayCount)
                {
                    passAreaIndex++;
                    passRayIndex = 0;
                    passAreaStarted = false;
                }
            }

            if (passAreaIndex >= passAreas.Count)
            {
                CommitPass();
            }
        }

        private void CommitPass()
        {
            var fanPrimitives = new Dictionary<Color4, IEnumerable<Triangle>>(passFan.Count);
            foreach (KeyValuePair<Color4, List<Triangle>> pair in passFan)
            {
                fanPrimitives[pair.Key] = pair.Value;
            }

            fanDrawer.SetPrimitives(fanPrimitives);
            sightDrawer.SetPrimitives(visibleColor, passVisible);
            if (BlockedSightVisible && passBlocked.Count > 0)
            {
                sightDrawer.AddPrimitives(blockedColor, passBlocked);
            }
            rayDrawer?.SetPrimitives(new Dictionary<Color4, IEnumerable<Line3D>>
            {
                [new Color4(0f, 1f, 0f, 1f)] = passRayHit,
                [new Color4(1f, 0f, 0f, 1f)] = passRayMiss,
            });

            passActive = false;
            passAreas = null;
            passColors = null;
        }

        private static Vector3 ComputeRight(Vector3 direction)
        {
            Vector3 right = Vector3.Normalize(Vector3.Cross(Vector3.Up, direction));
            if (right.LengthSquared() < float.Epsilon)
            {
                right = new Vector3(1f, 0f, 0f);
            }
            return right;
        }

        private void BuildSight(VisionArea area, ISceneObject[] occluders, List<Line3D> visible, List<Line3D> blocked)
        {
            foreach (ISceneObject obj in VisionSystem.Query(Scene, area))
            {
                if (VisionSystem.GetPosition(obj) is not Vector3 position)
                {
                    continue;
                }
                bool lineOfSight = VisionSystem.HasLineOfSight(Scene, area.Origin, position, occluders);
                (lineOfSight ? visible : blocked).Add(new Line3D(area.Origin, position));
            }
        }

        private Vector3 GetFanPoint(VisionArea area, Vector3 origin, Vector3 direction, Vector3 right, float angle, ISceneObject[] occluders)
        {
            Vector3 rayDirection = direction * MathF.Cos(angle) + right * MathF.Sin(angle);
            VisionRayHit hit = VisionSystem.CastRay(Scene, origin, rayDirection, area.Distance, occluders);

            Vector3 point = hit.Hit ? hit.Position : origin + rayDirection * area.Distance;
            (hit.Hit ? passRayHit : passRayMiss).Add(new Line3D(origin, point));
            if (hit.Terrain)
            {
                return point;
            }
            // Project object hits onto the terrain so the fan stays over the ground
            if (Scene.FindTopGroundPosition<Triangle>(point.X, point.Z, out var ground))
            {
                return ground.Position;
            }
            return point;
        }
    }
}