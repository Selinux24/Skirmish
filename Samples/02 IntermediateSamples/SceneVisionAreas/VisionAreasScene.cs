using Engine;
using Engine.Animation;
using Engine.BuiltIn.Components.Geometry;
using Engine.BuiltIn.Components.Models;
using Engine.BuiltIn.UI;
using Engine.Common;
using Engine.Content;
using Engine.Mathematics;
using Engine.PathFinding;
using Engine.PathFinding.RecastNavigation;
using Engine.UI;
using Engine.Vision;
using IntermediateSamples.SceneVisionAreas.AI;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace IntermediateSamples.SceneVisionAreas
{
    /// <summary>
    /// Hide-and-seek scene: the user moves one soldier with point and click, and the other soldiers
    /// are marked with a red circle when seen, a green circle when hidden and an orange circle while fleeing.
    /// Blocked soldiers also show a red ray toward the player for 30 seconds when the overlays (F3) are on
    /// </summary>
    public class VisionAreasScene : WalkableScene
    {
        private const string resourcesAsphaltFolder = "Common/Asphalt/";
        private const string resourcesAsphaltDiffuseFile = resourcesAsphaltFolder + "d_road_asphalt_stripes_diffuse.dds";
        private const string resourcesAsphaltNormalFile = resourcesAsphaltFolder + "d_road_asphalt_stripes_normal.dds";
        private const string resourcesAsphaltSpecularFile = resourcesAsphaltFolder + "d_road_asphalt_stripes_specular.dds";

        private const string SceneResource = "Common/";
        private const string SceneResourceSoldier = SceneResource + "Soldier/";
        private const string SceneResourceContainer = SceneResource + "Props/Container/";
        private const string SceneResourceBradley = SceneResource + "Bradley/";
        private const string SceneResourceLeopard = SceneResource + "Leopard/";

        private const float SoldierSpeed = 4f;
        private const float SoldierMinSeparation = 5f;
        private const float VisionDistance = 30f;
        private const float VisionAngleDegrees = 45f;
        private const float VisionEyeHeight = 1.6f;
        private const int VisionFanRays = 64;
        private const int VisionRaysPerFrame = 8;
        private const int MarkerSegments = 24;
        private const float MarkerRadius = 0.7f;
        private const float BlockedRayLifetime = 30f;

        private const float CameraDistance = 14f;
        private const float CameraHeight = 12f;
        private const float CameraLookHeight = 1.2f;
        private const float CameraLookAhead = 10f;

        private const float ContainerScale = 3f;

        private const string HelpTitle = "Left click: move soldier | Tab: free camera | V: vision | F1: help | F2: navigation area | F3: overlays | Esc: back";
        private const int NavDrawerCapacity = 120000;

        // Scene-specific vision layer masks
        private const int LayerUnit = 1 << 0;
        private const int LayerVehicle = 1 << 1;
        private const int LayerStructure = 1 << 2;

        private UITextArea helpText = null;
        private UITextArea helpMenu = null;

        private readonly List<Model> soldiers = [];
        private readonly List<Model> obstacles = [];
        private readonly List<HideSeekAgent> agents = [];
        // Expiry time in seconds of the red ray drawn toward each blocked soldier
        private readonly Dictionary<HideSeekAgent, float> blockedRayExpiries = [];
        private Model controlledSoldier = null;
        private PathFollower controlledFollower = null;

        private readonly GraphAgentType soldierAgentType = new()
        {
            Name = "Soldier",
            Height = 1.8f,
            Radius = 0.5f,
            MaxClimb = 0.5f,
            MaxSlope = 45f,
        };

        private GeometryColorDrawer<Line3D> markerDrawer = null;
        private VisionAreaDrawer visionDrawer = null;
        private bool visionVisible = true;
        private bool freeCamera = false;

        private GeometryColorDrawer<Triangle> navDrawer = null;
        private GeometryColorDrawer<Triangle> boundaryDrawer = null;
        private readonly Color4 boundaryColor = new(1.0f, 0.85f, 0.0f, 0.3f);
        // Overlays (boundaries and rays) start hidden and are toggled with F3
        private bool overlaysVisible = false;
        // The uncontrolled soldiers stay hidden until the navigation graph is ready
        private bool soldiersRevealed = false;
        private readonly Color4 navMeshColor = new(0.2f, 1.0f, 0.4f, 0.3f);

        private readonly VisionArea visionArea = new()
        {
            DetectionLayers = LayerUnit,
            OcclusionLayers = LayerStructure | LayerVehicle,
        };
        private readonly Color4 fanColor = new(0.0f, 0.6f, 1.0f, 0.3f);
        private readonly Color4 seenColor = new(Color.Red, 0.9f);
        private readonly Color4 hiddenColor = new(Color.Lime, 0.9f);
        private readonly Color4 fleeingColor = new(Color.Orange, 0.9f);
        private readonly Color4 blockedRayColor = new(Color.Red, 0.9f);

        private readonly AnimationPlan idlePlan = AnimationPlan.CreateLoop("idle1");
        private readonly AnimationPlan walkPlan = AnimationPlan.CreateLoop("walk");
        private readonly AnimationPlan runPlan = AnimationPlan.CreateLoop("run");

        private bool uiReady = false;
        private bool gameReady = false;

        public VisionAreasScene(Game game)
            : base(game)
        {
            Game.VisibleMouse = true;
            Game.LockMouse = false;

            GameEnvironment.Background = Color.CornflowerBlue;
        }

        public override void Initialize()
        {
            base.Initialize();

            InitializeUI();
        }

        private void InitializeUI()
        {
            var group = LoadResourceGroup.FromTasks(
                InitializeUITitle,
                InitializeUICompleted);

            LoadResources(group);
        }
        private async Task InitializeUITitle()
        {
            var font = FontDescription.FromFamily("Consolas", 15);

            // LayerUIEffects keeps the help UI on top of the vision fan (LayerUI) and the debug overlays
            helpText = await AddComponentUI<UITextArea, UITextAreaDescription>("Help", "Help", new UITextAreaDescription { Font = font, TextForeColor = Color.White, StartsVisible = false, MaxTextLength = 160 }, LayerUIEffects);
            helpText.Text = HelpTitle;

            helpMenu = await AddComponentUI<UITextArea, UITextAreaDescription>("HelpMenu", "Help Menu", new UITextAreaDescription
            {
                Font = font,
                TextForeColor = Color.White,
                StartsVisible = false,
                MaxTextLength = 512,
            }, LayerUIEffects);
            helpMenu.Text = "=== Help ===\n\n" +
                "Left click: move soldier\n" +
                "Tab: toggle free camera\n" +
                "    W A S D: move | Space: up | C: down | Shift: slow\n" +
                "V: toggle vision area\n" +
                "Soldiers you spot will flee to a random point (orange circle while fleeing)\n" +
                "F2: show navigation area\n" +
                "F3: show or hide debug overlays (boundaries and vision rays)\n" +
                "F1: show or hide this help\n" +
                "Esc: back to the scene menu";
            helpMenu.SetPosition(new Vector2(10f, 30f));

            uiReady = true;
        }
        private void InitializeUICompleted(LoadResourcesResult res)
        {
            if (!res.Completed)
            {
                res.ThrowExceptions();
            }

            InitializeComponents();
        }

        private void InitializeComponents()
        {
            var group = LoadResourceGroup.FromTasks(
                [
                    InitializeFloor,
                    InitializeContainers,
                    InitializeVehicles,
                    InitializeSoldiers,
                    InitializeVision,
                ],
                InitializeComponentsCompleted);

            LoadResources(group);
        }
        private async Task InitializeFloor()
        {
            float l = 135f;

            var geo = GeometryUtil.CreatePlane(l * 2, 0f, Vector3.Up);

            var mat = MaterialBlinnPhongContent.Default;
            mat.DiffuseTexture = resourcesAsphaltDiffuseFile;
            mat.NormalMapTexture = resourcesAsphaltNormalFile;
            mat.SpecularTexture = resourcesAsphaltSpecularFile;

            var desc = new ModelDescription()
            {
                CastShadow = ShadowCastingAlgorihtms.All,
                UseAnisotropicFiltering = true,
                StartsVisible = false,
                PathFindingHull = PickingHullTypes.Hull,
                Content = ContentDescription.FromContentData(geo, mat),
            };

            await AddComponentGround<Model, ModelDescription>("Floor", "Floor", desc);
        }
        private async Task InitializeContainers()
        {
            // Rows of containers covering the terrain, leaving wide passages and the
            // central band open so the soldier can walk around
            (float x, float z, float yaw)[] placements =
            [
                (-105f, -105f, 0f), (-75f, -105f, 0f), (-45f, -105f, 0f), (-15f, -105f, 0f),
                (15f, -105f, 0f), (45f, -105f, 0f), (75f, -105f, 0f), (105f, -105f, 0f),

                (-90f, -75f, 0f), (-60f, -75f, 0f), (-30f, -75f, 0f),
                (30f, -75f, 0f), (60f, -75f, 0f), (90f, -75f, 0f),

                (-105f, -45f, 0f), (-75f, -45f, 0f), (-45f, -45f, 0f),
                (45f, -45f, 0f), (75f, -45f, 0f), (105f, -45f, 0f),

                (-105f, 45f, 0f), (-75f, 45f, 0f), (-45f, 45f, 0f), (-15f, 45f, 0f),
                (15f, 45f, 0f), (45f, 45f, 0f), (75f, 45f, 0f), (105f, 45f, 0f),

                (-90f, 75f, 0f), (-60f, 75f, 0f), (-30f, 75f, 0f),
                (30f, 75f, 0f), (60f, 75f, 0f), (90f, 75f, 0f),

                (-105f, 105f, 0f), (-75f, 105f, 0f), (-45f, 105f, 0f), (-15f, 105f, 0f),
                (15f, 105f, 0f), (45f, 105f, 0f), (75f, 105f, 0f), (105f, 105f, 0f),
            ];

            for (int i = 0; i < placements.Length; i++)
            {
                var desc = new ModelDescription()
                {
                    CastShadow = ShadowCastingAlgorihtms.All,
                    UseAnisotropicFiltering = true,
                    VisionLayers = LayerStructure,
                    StartsVisible = false,
                    PathFindingHull = PickingHullTypes.Hull,
                    Content = ContentDescription.FromFile(SceneResourceContainer, "container.json"),
                };

                Model container = await AddComponent<Model, ModelDescription>($"Container{i}", $"Container {i}", desc, SceneObjectUsages.Object);
                container.Manipulator.SetPosition(placements[i].x, 0f, placements[i].z);
                container.Manipulator.SetRotation(placements[i].yaw, 0f, 0f);
                container.Manipulator.SetScaling(ContainerScale);
                obstacles.Add(container);
            }
        }
        private async Task InitializeVehicles()
        {
            var bradleyDesc = new ModelDescription()
            {
                CastShadow = ShadowCastingAlgorihtms.All,
                UseAnisotropicFiltering = true,
                VisionLayers = LayerVehicle,
                StartsVisible = false,
                PathFindingHull = PickingHullTypes.Hull,
                Content = ContentDescription.FromFile(SceneResourceBradley, "Bradley.json"),
            };
            Model bradley = await AddComponent<Model, ModelDescription>("Bradley", "Bradley", bradleyDesc, SceneObjectUsages.Object);
            bradley.Manipulator.SetPosition(-2f, 0f, -24f);
            bradley.Manipulator.SetRotation(MathUtils.Pi / 6f, 0f, 0f);
            obstacles.Add(bradley);

            var leopardDesc = new ModelDescription()
            {
                CastShadow = ShadowCastingAlgorihtms.All,
                UseAnisotropicFiltering = true,
                VisionLayers = LayerVehicle,
                StartsVisible = false,
                PathFindingHull = PickingHullTypes.Hull,
                Content = ContentDescription.FromFile(SceneResourceLeopard, "Leopard.json"),
            };
            Model leopard = await AddComponent<Model, ModelDescription>("Leopard", "Leopard", leopardDesc, SceneObjectUsages.Object);
            leopard.Manipulator.SetPosition(28f, 0f, 24f);
            leopard.Manipulator.SetRotation(-MathUtils.PiOver4, 0f, 0f);
            obstacles.Add(leopard);
        }
        private async Task InitializeSoldiers()
        {
            (float x, float z)[] placements =
            [
                (0f, -2f),
                (-17f, -8f),
                (12f, -12f),
                (16f, 6f),
                (-6f, 18f),
                (22f, 2f),
                (4f, 26f),
                (-22f, -20f),
            ];

            for (int i = 0; i < placements.Length; i++)
            {
                var desc = new ModelDescription()
                {
                    CastShadow = ShadowCastingAlgorihtms.All,
                    UseAnisotropicFiltering = true,
                    VisionLayers = LayerUnit,
                    StartsVisible = false,
                    Content = ContentDescription.FromFile(SceneResourceSoldier, "soldier_anim2.json"),
                };

                Model soldier = await AddComponent<Model, ModelDescription>($"Soldier{i}", $"Soldier {i}", desc, SceneObjectUsages.Object);
                soldier.Manipulator.SetPosition(placements[i].x, 0f, placements[i].z);
                soldier.AnimationController.Start(idlePlan);
                soldiers.Add(soldier);
            }

            controlledSoldier = soldiers[0];
            controlledFollower = new PathFollower(controlledSoldier, SoldierSpeed);

            // agents[i - 1] matches soldiers[i]: the controlled soldier is soldiers[0]
            foreach (Model soldier in soldiers.GetRange(1, soldiers.Count - 1))
            {
                agents.Add(new HideSeekAgent(soldier, this, soldierAgentType, controlledSoldier, idlePlan, runPlan));
            }
        }
        private async Task InitializeVision()
        {
            visionDrawer = new VisionAreaDrawer(this, "VisionDrawer", "Vision Drawer");
            await visionDrawer.Initialize();

            // LayerUIEffects is drawn after the vision fan (LayerUI), so the circles stay on top
            markerDrawer = await AddComponentUI<GeometryColorDrawer<Line3D>, GeometryColorDrawerDescription<Line3D>>(
                "Markers",
                "Markers",
                new GeometryColorDrawerDescription<Line3D> { Count = 1024, StartsVisible = false },
                LayerUIEffects);

            // Navigation area overlay: above the ground (LayerEffects) but below the UI.
            // Alpha blend so the navmesh triangles do not hide the terrain below.
            // Starts visible as a loading curtain: it draws nothing until the navmesh arrives,
            // but keeps the renderer clearing the screen to the background color while loading.
            navDrawer = await AddComponentEffect<GeometryColorDrawer<Triangle>, GeometryColorDrawerDescription<Triangle>>(
                "NavigationArea",
                "Navigation Area",
                new GeometryColorDrawerDescription<Triangle> { Count = NavDrawerCapacity, StartsVisible = true, BlendMode = BlendModes.Alpha });

            // Visualization of the coarse picking boundaries (oriented bounding boxes)
            boundaryDrawer = await AddComponentUI<GeometryColorDrawer<Triangle>, GeometryColorDrawerDescription<Triangle>>(
                "CoarseBoundaries",
                "Coarse Boundaries",
                new GeometryColorDrawerDescription<Triangle> { Count = obstacles.Count * 12 },
                LayerUIEffects);
        }

        private void InitializeComponentsCompleted(LoadResourcesResult res)
        {
            if (!res.Completed)
            {
                res.ThrowExceptions();
            }

            Renderer.PostProcessingObjectsEffects.AddAmbientOcclusion();

            gameReady = true;

            // Reveal the scene once every component has finished loading
            foreach (IDrawable drawable in Components.Get<IDrawable>())
            {
                if (drawable != helpMenu && drawable != navDrawer)
                {
                    drawable.Visible = true;
                }
            }

            // The nav drawer was only the loading curtain; it is shown on demand with F2
            navDrawer.Visible = false;

            // The uncontrolled soldiers appear and run to their hiding positions once the
            // navigation graph is ready, so they stay hidden until then
            foreach (Model soldier in soldiers)
            {
                if (soldier != controlledSoldier)
                {
                    soldier.Visible = false;
                }
            }

            List<Triangle> boundaries = [];
            foreach (Model obstacle in obstacles)
            {
                obstacle.Manipulator.UpdateInternals(true);
                boundaries.AddRange(GeometryUtil.ComputeTriangleList(obstacle.GetOrientedBoundingBox()));
            }
            boundaryDrawer.SetPrimitives(boundaryColor, boundaries);
            boundaryDrawer.Visible = overlaysVisible;

            visionDrawer.SetVisible(visionVisible);
            visionDrawer.SetRaysVisible(overlaysVisible);
            // The scene draws its own blocked sight rays, with a lifetime and gated by F3
            visionDrawer.BlockedSightVisible = false;

            Camera.NearPlaneDistance = 0.1f;
            Camera.FarPlaneDistance = 500;

            UpdateCamera();

            StartPathFinding();
        }
        private void StartPathFinding()
        {
            PathFinderDescription = new(
                BuildSettings.CreateDefault(),
                new InputGeometry(GetTrianglesForNavigationGraph),
                [soldierAgentType]);

            EnqueueNavigationGraphUpdate(
                NavigationGraphLoaded,
                (progress) => helpText.Text = $"Loading navigation mesh {progress:0.0%}...");
        }
        public void NavigationGraphLoaded(bool loaded)
        {
            Game.Logger.WriteInformation(this, $"Navigation graph {(loaded ? "loaded" : "FAILED")}");
            helpText.Text = loaded ? HelpTitle : "Navigation graph failed to load";

            if (loaded)
            {
                FillNavigationDrawer();
                PlaceSoldiersRandomly();

                soldiersRevealed = true;
                foreach (HideSeekAgent agent in agents)
                {
                    agent.Soldier.Visible = true;
                }
            }
        }
        /// <summary>
        /// Ground triangles plus the containers and vehicles as navigation obstacles
        /// </summary>
        public override Triangle[] GetTrianglesForNavigationGraph()
        {
            var triangles = new List<Triangle>(base.GetTrianglesForNavigationGraph());

            foreach (Model obstacle in obstacles)
            {
                obstacle.Manipulator.UpdateInternals(true);
                triangles.AddRange(obstacle.GetGeometry(PickingMode.PathFinding));
            }

            Game.Logger.WriteInformation(this, $"Navigation input: {triangles.Count} triangles");

            return [.. triangles];
        }

        public override void Update(IGameTime gameTime)
        {
            base.Update(gameTime);

            if (Game.Input.KeyJustReleased(Keys.Escape))
            {
                Game.SetScene<SceneStart.StartScene>();
            }

            if (!uiReady || !gameReady)
            {
                return;
            }

            UpdateInput();
            UpdateControlledSoldier(gameTime);

            if (freeCamera)
            {
                UpdateFreeCamera(gameTime);
            }
            else
            {
                UpdateCamera();
            }

            UpdateMarkers(gameTime);
            UpdateAgents(gameTime);
            UpdateVisionFan();
        }

        private void UpdateInput()
        {
            if (Game.Input.KeyJustReleased(Keys.Tab))
            {
                freeCamera = !freeCamera;
            }

            if (Game.Input.KeyJustReleased(Keys.V))
            {
                visionVisible = !visionVisible;
                visionDrawer.SetVisible(visionVisible);
                if (!visionVisible)
                {
                    visionDrawer.Clear();
                }
            }

            if (Game.Input.KeyJustReleased(Keys.F1))
            {
                helpMenu.Visible = !helpMenu.Visible;
            }

            if (Game.Input.KeyJustReleased(Keys.F2))
            {
                navDrawer.Visible = !navDrawer.Visible;
            }

            if (Game.Input.KeyJustReleased(Keys.F3))
            {
                overlaysVisible = !overlaysVisible;
                boundaryDrawer.Visible = overlaysVisible;
                visionDrawer.SetRaysVisible(overlaysVisible);
            }

            if (Game.Input.MouseButtonJustReleased(MouseButtons.Left))
            {
                var ray = GetPickingRay();
                if (this.PickNearest<Triangle>(in ray, SceneObjectUsages.Ground, out ScenePickingResult<Triangle> ground))
                {
                    // The soldier only walks the navigation graph, so clicks inside obstacles are ignored
                    PathFindingPath path = FindPath(soldierAgentType, controlledSoldier.Manipulator.Position, ground.PickingResult.Position);

                    if (path != null)
                    {
                        controlledFollower.SetPath(path.GetPositions());
                        controlledSoldier.AnimationController.ReplacePlan(walkPlan);
                    }
                }
            }
        }
        private void UpdateControlledSoldier(IGameTime gameTime)
        {
            bool moving = !controlledFollower.Idle;
            controlledFollower.Update(gameTime);
            if (moving && controlledFollower.Idle)
            {
                controlledSoldier.AnimationController.ReplacePlan(idlePlan);
            }
        }
        /// <summary>
        /// Rigidly follows the controlled soldier from behind; a smoothed translation lags
        /// behind the soldier rotation and ends up too close to the model
        /// </summary>
        private void UpdateCamera()
        {
            Vector3 position = controlledSoldier.Manipulator.Position;
            Vector3 forward = controlledSoldier.Manipulator.Forward;

            Camera.SetPosition(position + forward * CameraDistance + Vector3.UnitY * CameraHeight);
            // The interest point is ahead of the soldier (vision faces -Forward) so the camera shows what is in front
            Camera.LookTo(position + Vector3.UnitY * CameraLookHeight - forward * CameraLookAhead);
        }
        /// <summary>
        /// Free navigation: mouse to look around, WASD to move, Space to go up and C to go down
        /// </summary>
        private void UpdateFreeCamera(IGameTime gameTime)
        {
            bool slow = Game.Input.ShiftPressed;

#if DEBUG
            if (Game.Input.MouseButtonPressed(MouseButtons.Right))
            {
                Camera.RotateMouse(
                    gameTime,
                    Game.Input.MouseXDelta,
                    Game.Input.MouseYDelta);
            }
#else
            Camera.RotateMouse(
                gameTime,
                Game.Input.MouseXDelta,
                Game.Input.MouseYDelta);
#endif

            if (Game.Input.KeyPressed(Keys.W))
            {
                Camera.MoveForward(gameTime, slow);
            }
            if (Game.Input.KeyPressed(Keys.S))
            {
                Camera.MoveBackward(gameTime, slow);
            }
            if (Game.Input.KeyPressed(Keys.A))
            {
                Camera.MoveLeft(gameTime, slow);
            }
            if (Game.Input.KeyPressed(Keys.D))
            {
                Camera.MoveRight(gameTime, slow);
            }
            if (Game.Input.KeyPressed(Keys.Space))
            {
                Camera.MoveUp(gameTime, slow);
            }
            if (Game.Input.KeyPressed(Keys.C))
            {
                Camera.MoveDown(gameTime, slow);
            }
        }
        /// <summary>
        /// Syncs the vision area with the controlled soldier manipulator
        /// </summary>
        private VisionArea SyncVisionArea()
        {
            visionArea.Sync(controlledSoldier.Manipulator);
            // The engine forward axis points to the model's rear; vision looks toward the visual front
            visionArea.Direction = Vector3.Normalize(-controlledSoldier.Manipulator.Forward);
            // Anchor the vision origin at the soldier's eyes, not at the feet
            visionArea.Origin = controlledSoldier.Manipulator.Position + Vector3.Up * VisionEyeHeight;
            visionArea.Distance = VisionDistance;
            visionArea.Angle = MathUtils.DegreesToRadians(VisionAngleDegrees);
            return visionArea;
        }
        private void UpdateVisionFan()
        {
            if (!visionVisible || visionDrawer == null)
            {
                return;
            }

            // Start a fresh pass only when the previous one has finished, so the ray casts
            // are spread across frames instead of spiking in a single frame.
            if (!visionDrawer.IsRendering)
            {
                visionDrawer.StartRender([SyncVisionArea()], [fanColor], rays: VisionFanRays, raysPerFrame: VisionRaysPerFrame);
            }

            visionDrawer.UpdatePass();
        }
        /// <summary>
        /// Updates the soldier markers and the blocked sight rays, which live BlockedRayLifetime
        /// seconds and are only drawn while the overlays (F3) are on
        /// </summary>
        private void UpdateMarkers(IGameTime gameTime)
        {
            if (markerDrawer == null || !soldiersRevealed)
            {
                return;
            }

            VisionArea area = SyncVisionArea();
            ISceneObject[] occluders = VisionSystem.CollectOccluders(this, area.OcclusionLayers);

            List<Line3D> seen = [];
            List<Line3D> hidden = [];
            List<Line3D> fleeing = [];
            List<Line3D> blockedRays = [];
            Vector3 playerPosition = controlledSoldier.Manipulator.Position;
            for (int i = 0; i < soldiers.Count; i++)
            {
                Model soldier = soldiers[i];
                if (soldier == controlledSoldier)
                {
                    continue;
                }

                Vector3 position = soldier.Manipulator.Position;
                bool visible = area.Contains(position) && VisionSystem.HasLineOfSight(this, area.Origin, position, occluders);

                // agents[i - 1] matches soldiers[i]: the controlled soldier is soldiers[0]
                HideSeekAgent agent = agents[i - 1];
                agent.PlayerSeesMe = visible;

                List<Line3D> marker;
                if (agent.IsFleeing) marker = fleeing;
                else if (visible) marker = seen;
                else marker = hidden;
                AddCircle(marker, position);

                // A blocked soldier keeps a red ray toward the player until it expires
                if (visible)
                {
                    blockedRayExpiries.Remove(agent);
                }
                else
                {
                    if (!blockedRayExpiries.TryGetValue(agent, out float value1))
                    {
                        value1 = gameTime.TotalSeconds + BlockedRayLifetime;
                        blockedRayExpiries[agent] = value1;
                    }

                    if (overlaysVisible && value1 > gameTime.TotalSeconds)
                    {
                        blockedRays.Add(new Line3D(position, playerPosition));
                    }
                }
            }

            markerDrawer.SetPrimitives(new Dictionary<Color4, IEnumerable<Line3D>>
            {
                [seenColor] = seen,
                [hiddenColor] = hidden,
                [fleeingColor] = fleeing,
                [blockedRayColor] = blockedRays,
            });
        }
        /// <summary>
        /// Advances the hide-and-seek agents
        /// </summary>
        private void UpdateAgents(IGameTime gameTime)
        {
            foreach (HideSeekAgent agent in agents)
            {
                agent.Update(gameTime);
            }
        }
        private static void AddCircle(List<Line3D> lines, Vector3 center)
        {
            Vector3 previous = center + new Vector3(MarkerRadius, 0.02f, 0f);
            for (int i = 1; i <= MarkerSegments; i++)
            {
                float angle = 2f * MathUtils.Pi * i / MarkerSegments;
                Vector3 point = center + new Vector3(MathF.Cos(angle) * MarkerRadius, 0.02f, MathF.Sin(angle) * MarkerRadius);
                lines.Add(new Line3D(previous, point));
                previous = point;
            }
        }
        /// <summary>
        /// Finds a random point over the navigation graph, avoiding obstacles
        /// </summary>
        /// <returns>A random navigable position, or null when the graph is not ready</returns>
        public Vector3? FindRandomNavigationPoint()
        {
            return NavigationGraph?.FindRandomPoint(soldierAgentType);
        }
        /// <summary>
        /// Sends the uncontrolled soldiers running to random navigation points, keeping them apart
        /// </summary>
        private void PlaceSoldiersRandomly()
        {
            List<Vector3> taken = [controlledSoldier.Manipulator.Position];
            foreach (HideSeekAgent agent in agents)
            {
                for (int attempt = 0; attempt < 50; attempt++)
                {
                    Vector3? candidate = FindRandomNavigationPoint();
                    if (candidate is null)
                    {
                        break;
                    }

                    bool farEnough = true;
                    foreach (Vector3 other in taken)
                    {
                        if (Vector3.DistanceSquared(candidate.Value, other) < SoldierMinSeparation * SoldierMinSeparation)
                        {
                            farEnough = false;
                            break;
                        }
                    }

                    if (farEnough)
                    {
                        agent.MoveTo(candidate.Value);
                        taken.Add(candidate.Value);
                        break;
                    }
                }
            }
        }
        /// <summary>
        /// Fills the navigation drawer with the whole navigation mesh once, so the
        /// overlay only toggles visibility with F2
        /// </summary>
        private void FillNavigationDrawer()
        {
            List<Triangle> triangles = [];

            foreach (IGraphNode node in GetNodes(soldierAgentType))
            {
                if (node is not GraphNode graphNode)
                {
                    continue;
                }

                foreach (Triangle triangle in graphNode.Triangles)
                {
                    // Lift the triangles slightly so they do not z-fight with the floor
                    Vector3 offset = Vector3.UnitY * 0.05f;
                    triangles.Add(new(triangle.Point1 + offset, triangle.Point2 + offset, triangle.Point3 + offset));
                }
            }

            navDrawer.SetPrimitives(navMeshColor, triangles);

            Game.Logger.WriteInformation(this, $"NavDrawer: {triangles.Count} triangles");
        }
    }
}