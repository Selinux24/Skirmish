using Engine;
using Engine.Animation;
using Engine.BuiltIn.Components.Geometry;
using Engine.BuiltIn.Components.Ground;
using Engine.BuiltIn.Components.Models;
using Engine.BuiltIn.Components.Skies;
using Engine.BuiltIn.Drawers.PostProcess;
using Engine.BuiltIn.UI;
using Engine.Common;
using Engine.Content;
using Engine.Content.FmtCollada;
using Engine.Mathematics;
using Engine.PathFinding;
using Engine.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace TerrainSamples.SceneGroups
{
    public class GroupsScene : WalkableScene
    {
        private const string resourceCursor = "Common/UI/Cursor/target.png";
        private const string resourceSkybox = "Common/Skyboxes/sunset.dds";
        private const string resourceTankFolder = "Common/Agents/Leopard/";
        private const string resourceTankFile = "leopard.json";
        private const string resourceTerrainFolder = "Common/Terrain/Basic/";
        private const string resourceTerrainFile = "terrain.json";
        private const string resourceTreesFolder = "Common/Trees/Birch/";
        private const string resourceTreeBirchAFile = "birch_a.json";
        private const string resourceTreeBirchBFile = "birch_b.json";

        private const int MaxGridDrawer = 10000;

        /// <summary>
        /// Tank movement tuning. Steering lives in TankManipulatorController, the group only computes routes.
        /// </summary>
        private const float TankSpeedBoost = 1.25f; // +25% over the default agent speed
        private const float ArriveRadiusFactor = 1.5f; // arrival tolerance, in agent radii
        private const float SlowDownRadiusFactor = 2f; // slow-down radius near the goal, in agent radii
        private const float GroundNormalInterpolation = 0.2f; // terrain normal smoothing, per frame

        private const float near = 0.1f;
        private const float far = 1000f;

        private UITextArea title = null;
        private UITextArea help = null;
        private Sprite upperPanel = null;

        private AgentType tankAgentType = null;
        private readonly List<GameAgent<AgentType, TankManipulatorController>> tankAgents = [];
        /// <summary>
        /// Last valid ground position per tank (null until the first successful pick).
        /// </summary>
        private readonly List<Vector3?> tankGroundPositions = [];
        /// <summary>
        /// Previous (interpolated) terrain normal per tank, null until the first pick.
        /// </summary>
        private readonly List<Vector3?> tankGroundNormals = [];
        /// <summary>
        /// Last route version followed by each tank, used to re-follow when the group computes a new route.
        /// </summary>
        private readonly List<int> routeVersions = [];

        private readonly GroupManager groupManager = new();
        private IGroupCustom pathGroup = null;

        private Model tree = null;
        private ModelInstanced trees = null;

        private GeometryColorDrawer<Line3D> lineDrawer = null;
        private GeometryColorDrawer<Triangle> terrainGraphDrawer = null;

        private readonly List<Line3D> pathLines = [];
        private readonly List<Line3D> arriveAreaLines = [];
        private readonly List<Line3D> slowDownAreaLines = [];

        private readonly Dictionary<string, AnimationPlan> animations = [];

        private bool objectsReady = false;
        private bool gameReady = false;
        private bool groupMoving = false;
        // Set when the group arrival event fired: the per-tank debug routes stop being
        // drawn until the next move request.
        private bool pathsHidden = false;

        private readonly BuiltInPostProcessState postProcessingState = BuiltInPostProcessState.Empty;

        public GroupsScene(Game game)
            : base(game)
        {
            Game.VisibleMouse = false;
            Game.LockMouse = false;
        }

        public override void Initialize()
        {
            base.Initialize();

            InitializeUIComponents();
        }

        private void InitializeUIComponents()
        {
            var group = LoadResourceGroup.FromTasks(
                [
                    InitializeCursor,
                    InitializeUI,
                ],
                InitializeUIComponentsComplete);

            LoadResources(group);
        }
        private async Task InitializeCursor()
        {
            var desc = UICursorDescription.Default(resourceCursor, 15, 15, true);

            await AddComponentCursor<UICursor, UICursorDescription>("Cursor", "Cursor", desc);
        }
        private async Task InitializeUI()
        {
            var defaultFont18 = FontDescription.FromFamily("Tahoma", 18);
            var defaultFont12 = FontDescription.FromFamily("Tahoma", 12);
            var defaultFont10 = FontDescription.FromFamily("Tahoma", 10);
            defaultFont18.LineAdjust = true;
            defaultFont12.LineAdjust = true;
            defaultFont10.LineAdjust = true;

            var dTitle = new UITextAreaDescription { Font = defaultFont18, TextForeColor = Color.White };
            var dHelp = new UITextAreaDescription { Font = defaultFont12, TextForeColor = Color.Yellow, MaxTextLength = 128 };

            title = await AddComponentUI<UITextArea, UITextAreaDescription>("Title", "Title", dTitle);
            help = await AddComponentUI<UITextArea, UITextAreaDescription>("Help", "Help", dHelp);

            upperPanel = await AddComponentUI<Sprite, SpriteDescription>("Upperpanel", "Upperpanel", SpriteDescription.Default(new Color4(0, 0, 0, 0.75f)), LayerUI - 1);
        }
        private void InitializeUIComponentsComplete(LoadResourcesResult res)
        {
            if (!res.Completed)
            {
                res.ThrowExceptions();
            }

            title.Text = "Crowds";
            help.Text = "Loading...";

            UpdateLayout();

            InitializeSceneComponents();
        }

        private void InitializeSceneComponents()
        {
            var group = LoadResourceGroup.FromTasks(
                [
                    InitializeSkydom,
                    InitializeTanks,
                    InitializeTerrain,
                    InitializeTrees,
                    InitializeDebug,
                ],
                InitializeSceneComponentsCompleted);

            LoadResources(group);
        }
        private async Task InitializeSkydom()
        {
            var desc = SkydomDescription.Sphere(resourceSkybox, far);

            await AddComponentSky<Skydom, SkydomDescription>("Sky", "Sky", desc);
        }
        private async Task InitializeTanks()
        {
            var desc = new ModelInstancedDescription()
            {
                CastShadow = ShadowCastingAlgorihtms.All,
                Content = ContentDescription.FromFile(resourceTankFolder, resourceTankFile),
                Instances = 5,
            };
            var tanks = await AddComponentAgent<ModelInstanced, ModelInstancedDescription>("Tanks", "Tanks", desc);

            tanks[0].Manipulator.SetScaling(0.2f);
            var tankbbox = tanks[0].GetBoundingBox();

            tankAgentType = new AgentType()
            {
                Height = tankbbox.Height,
                Radius = MathF.Max(tankbbox.Width, tankbbox.Depth) * 0.5f,
                MaxClimb = tankbbox.Height * 0.55f,
                PathFilter = new GroupQueryFilter(),
            };

            for (int i = 0; i < tanks.InstanceCount; i++)
            {
                InitializeTank(tanks[i]);
            }
        }
        private void InitializeTank(ModelInstance tank)
        {
            tank.Manipulator.SetScaling(0.2f);

            var tankController = new TankManipulatorController()
            {
                MaximumSpeed = 7.5f * TankSpeedBoost,
                ArriveRadius = tankAgentType.Radius * ArriveRadiusFactor,
                SlowDownRadius = tankAgentType.Radius * SlowDownRadiusFactor,
            };

            var tankAgent = new GameAgent<AgentType, TankManipulatorController>(
                this,
                $"tankAgent.{tank.Id}",
                $"tankAgent",
                tankAgentType,
                tankController,
                tank);

            // Report the arrival back to the group so the next move request starts from
            // the real position instead of the stale route origin.
            tankController.PathEnd += (s, e) =>
            {
                pathGroup?.NotifyArrived(tankAgent.CrowdAgentId, tankAgent.Manipulator.Position);
            };

            tankAgents.Add(tankAgent);

            Lights.AddRange(tankAgent.Lights);
        }
        private async Task InitializeTerrain()
        {
            var desc = SceneryDescription.FromFile(resourceTerrainFolder, resourceTerrainFile, 2);

            await AddComponentGround<Scenery, SceneryDescription>("Terrain", "Terrain", desc);
        }
        private async Task InitializeTrees()
        {
            var desc1 = new ModelDescription()
            {
                CastShadow = ShadowCastingAlgorihtms.All,
                BlendMode = BlendModes.OpaqueTransparent,
                PathFindingHull = PickingHullTypes.Hull,
                Content = ContentDescription.FromFile(resourceTreesFolder, resourceTreeBirchAFile),
            };
            tree = await AddComponentGround<Model, ModelDescription>("Lonely tree", "Lonely tree", desc1);

            var desc2 = new ModelInstancedDescription()
            {
                CastShadow = ShadowCastingAlgorihtms.All,
                BlendMode = BlendModes.OpaqueTransparent,
                Instances = 10,
                PathFindingHull = PickingHullTypes.Hull,
                Content = ContentDescription.FromFile(resourceTreesFolder, resourceTreeBirchBFile),
            };
            trees = await AddComponentGround<ModelInstanced, ModelInstancedDescription>("Bunch of trees", "Bunch of trees", desc2);
        }
        private async Task InitializeDebug()
        {
            var lineDrawerDesc = new GeometryColorDrawerDescription<Line3D>()
            {
                Count = 1000,
                BlendMode = BlendModes.Alpha,
                StartsVisible = true,
            };
            lineDrawer = await AddComponentEffect<GeometryColorDrawer<Line3D>, GeometryColorDrawerDescription<Line3D>>("DEBUG++ Lines", "DEBUG++ Lines", lineDrawerDesc);

            var terrainGraphDrawerDesc = new GeometryColorDrawerDescription<Triangle>()
            {
                Count = MaxGridDrawer,
                BlendMode = BlendModes.Alpha,
                StartsVisible = false,
            };
            terrainGraphDrawer = await AddComponentEffect<GeometryColorDrawer<Triangle>, GeometryColorDrawerDescription<Triangle>>("DEBUG++ Terrain Graph", "DEBUG++ Terrain Graph", terrainGraphDrawerDesc);
        }
        private void InitializeSceneComponentsCompleted(LoadResourcesResult res)
        {
            if (!res.Completed)
            {
                help.Text = res.GetErrorMessage();

                return;
            }

            postProcessingState.AddToneMapping(BuiltInToneMappingTones.Uncharted2);
            Renderer.ClearPostProcessingEffects();
            Renderer.PostProcessingObjectsEffects = postProcessingState;

            StartAnimations();
            StartTerrain();
            StartItems(out Vector3 cameraPosition, out int modelCount);

            objectsReady = true;

            cameraPosition /= modelCount;
            Camera.Goto(cameraPosition + new Vector3(-30, 30, -30));
            Camera.LookTo(cameraPosition + Vector3.Up);
            Camera.NearPlaneDistance = near;
            Camera.FarPlaneDistance = far;

            var nmsettings = GamePathFinderManager.Current.CreateSettings();
            nmsettings.Set("CellSize", 0.5f);
            nmsettings.Set("CellHeight", 1f);
            nmsettings.Set("PartitionType", "Layers");
            nmsettings.Set("EdgeMaxError", 1.0f);
            nmsettings.Set("BuildMode", "Tiled");
            nmsettings.Set("TileSize", 16f);

            PathFinderDescription = new(nmsettings, GamePathFinderManager.Current.CreateGeometryInput(GetTrianglesForNavigationGraph), [tankAgentType]);

            EnqueueNavigationGraphUpdate(
                (loaded) =>
                {
                    if (!loaded) return;

                    NavigationGraphLoaded();
                },
                (progress) =>
                {
                    help.Text = $"Loading navigation mesh {progress:0.0%}...";
                });
        }
        private void StartAnimations()
        {
            var ap = new AnimationPath();
            ap.AddLoop("roll");
            animations.Add("default", new AnimationPlan(ap));
        }
        private void StartTerrain()
        {
            if (FindTopGroundPosition<Triangle>(20, -20, out var treePos))
            {
                tree.Manipulator.SetTransform(treePos.Position, Quaternion.Identity, 0.5f);
            }

            for (int i = 0; i < trees.InstanceCount; i++)
            {
                if (FindTopGroundPosition<Triangle>((i * 10) - 35, 17, out var pos))
                {
                    trees[i].Manipulator.SetTransform(pos.Position, Vector3.Up, i, 0.5f);
                }
            }
        }
        private void StartItems(out Vector3 cameraPosition, out int modelCount)
        {
            cameraPosition = Vector3.Zero;
            modelCount = 0;
            tankGroundPositions.Clear();
            tankGroundNormals.Clear();
            routeVersions.Clear();

            for (int i = 0; i < tankAgents.Count; i++)
            {
                tankGroundPositions.Add(null);
                tankGroundNormals.Add(null);
                routeVersions.Add(0);

                if (FindTopGroundPosition<Triangle>((i * 10) - (tankAgents.Count * 10 / 2), 40, out var t1Pos))
                {
                    tankGroundPositions[i] = t1Pos.Position;
                    tankGroundNormals[i] = t1Pos.Primitive.Normal;
                    tankAgents[i].Manipulator.SetPosition(t1Pos.Position);
                    tankAgents[i].Manipulator.SetNormal(t1Pos.Primitive.Normal);
                    cameraPosition += t1Pos.Position;
                    modelCount++;
                }
            }
        }

        public override void Update(IGameTime gameTime)
        {
            base.Update(gameTime);

            if (Game.Input.KeyJustReleased(Keys.Escape))
            {
                Game.SetScene<SceneStart.StartScene>();
            }

            if (!objectsReady)
            {
                return;
            }

            if (Game.Input.KeyJustReleased(Keys.R))
            {
                SetRenderMode(GetRenderMode() == SceneModes.ForwardLigthning ?
                    SceneModes.DeferredLightning :
                    SceneModes.ForwardLigthning);
            }

            UpdateInputCamera(gameTime);

            if (!gameReady)
            {
                return;
            }

            groupManager.Update(gameTime);

            if (pathGroup.IsMoving != groupMoving)
            {
                groupMoving = pathGroup.IsMoving;
                help.Text = groupMoving ?
                    "Moving the group..." :
                    "Group arrived. Point & click to move again.";
            }

            UpdateInputMouse();
            UpdateInputDebug();

            UpdateAgents(gameTime);
            UpdateDebugPaths();
            UpdateDebugTargetAreas();
        }
        private void UpdateInputCamera(IGameTime gameTime)
        {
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

            if (Game.Input.KeyPressed(Keys.A))
            {
                Camera.MoveLeft(gameTime, Game.Input.ShiftPressed);
            }

            if (Game.Input.KeyPressed(Keys.D))
            {
                Camera.MoveRight(gameTime, Game.Input.ShiftPressed);
            }

            if (Game.Input.KeyPressed(Keys.W))
            {
                Camera.MoveForward(gameTime, Game.Input.ShiftPressed);
            }

            if (Game.Input.KeyPressed(Keys.S))
            {
                Camera.MoveBackward(gameTime, Game.Input.ShiftPressed);
            }

            if (Game.Input.KeyPressed(Keys.C))
            {
                Camera.MoveDown(gameTime, Game.Input.ShiftPressed);
            }

            if (Game.Input.KeyPressed(Keys.Space))
            {
                Camera.MoveUp(gameTime, Game.Input.ShiftPressed);
            }
        }
        private void UpdateInputMouse()
        {
            if (!Game.Input.MouseButtonJustReleased(MouseButtons.Left))
            {
                return;
            }

            var pRay = GetPickingRay(PickingHullTypes.Perfect);

            if (!this.PickNearest<Triangle>(in pRay, SceneObjectUsages.None, out var r))
            {
                return;
            }

            var tri = Line3D.CreateTriangle(r.PickingResult.Primitive);
            var cross = Line3D.CreateCross(r.PickingResult.Position, 0.25f);

            lineDrawer.SetPrimitives(Color.White, tri);
            lineDrawer.SetPrimitives(Color.Red, cross);

            if (Game.Input.ShiftPressed)
            {
                pathGroup.RequestMove(tankAgents[0].CrowdAgentId, r.PickingResult.Position);
            }
            else
            {
                pathGroup.RequestMove(r.PickingResult.Position);
            }

            // The next move cycle draws its routes again.
            pathsHidden = false;
        }
        private void UpdateInputDebug()
        {
            if (Game.Input.KeyJustReleased(Keys.F1))
            {
                terrainGraphDrawer.Visible = !terrainGraphDrawer.Visible;
            }
        }

        private void UpdateAgents(IGameTime gameTime)
        {
            if (pathGroup == null)
            {
                return;
            }

            // Hand the freshly computed routes to the tank controllers: re-follow only
            // when the route version changed.
            for (int i = 0; i < tankAgents.Count; i++)
            {
                var agent = tankAgents[i];
                if (!pathGroup.TryGetRoutePath(agent.CrowdAgentId, out var route, out int version))
                {
                    continue;
                }

                if (version != routeVersions[i])
                {
                    routeVersions[i] = version;
                    agent.Follow(route);
                }
            }

            tankAgents.ForEach(a => a.Update(new UpdateContext() { GameTime = gameTime }));

            for (int i = 0; i < tankAgents.Count; i++)
            {
                // The controller moves the tank along the route in XZ only; the scene owns
                // the ground height: pick the terrain at the tank XZ and keep that XZ.
                // A failed pick yields no valid position (Vector3.Zero), so fall back to
                // the last valid ground position and never snap to the navmesh Y.
                var pos = tankAgents[i].Manipulator.Position;
                Vector3? triangleNormal = null;
                if (FindTopGroundPosition<Triangle>(pos.X, pos.Z, out var groundPos))
                {
                    pos.Y = groundPos.Position.Y;
                    tankGroundPositions[i] = pos;
                    triangleNormal = groundPos.Primitive.Normal;
                }
                else if (tankGroundPositions[i] is Vector3 lastGround)
                {
                    pos = lastGround;
                }
                else
                {
                    continue;
                }

                tankAgents[i].Manipulator.SetPosition(pos);

                // Keep the group's area queries and formations on the live position.
                if (tankAgents[i].CrowdAgentId >= 0)
                {
                    pathGroup.NotifyPosition(tankAgents[i].CrowdAgentId, pos);
                }

                // Rest the hull on the terrain: interpolate the triangle normal with the
                // previous one for continuity across triangle edges, then align the model
                // up to it with SetNormal. It runs after the controller's yaw so the tilt
                // is applied last and kept.
                if (triangleNormal is Vector3 normal)
                {
                    var up = Vector3.Normalize(Vector3.Lerp(tankGroundNormals[i] ?? Vector3.Up, normal, GroundNormalInterpolation));
                    tankGroundNormals[i] = up;
                    tankAgents[i].Manipulator.SetNormal(up);
                }
            }
        }
        private void UpdateDebugPaths()
        {
            pathLines.Clear();

            // Once the group arrival event fired the routes stop being drawn; the next
            // move request re-arms them.
            if (pathGroup == null || pathsHidden)
            {
                lineDrawer.SetPrimitives(Color.Cyan, pathLines);
                return;
            }

            foreach (var tank in tankAgents)
            {
                if (!pathGroup.TryGetRoute(tank.CrowdAgentId, out var start, out var corners, out var target))
                {
                    continue;
                }

                // Draw the route from start to end: its fixed start point (where the tank
                // stood when the route was requested, not the live tank position), its
                // straight path corners and the route target, on the picked ground
                // position. A point without valid ground (failed pick = Vector3.Zero)
                // skips the whole route.
                var points = new List<Vector3>(corners.Count + 2) { start };
                for (int i = 0; i < corners.Count; i++)
                {
                    points.Add(corners[i]);
                }
                points.Add(target);

                bool grounded = true;
                for (int i = 0; i < points.Count; i++)
                {
                    if (!FindTopGroundPosition<Triangle>(points[i].X, points[i].Z, out var ground))
                    {
                        grounded = false;
                        break;
                    }
                    points[i] = ground.Position;
                }

                if (!grounded)
                {
                    continue;
                }

                for (int i = 1; i < points.Count; i++)
                {
                    pathLines.Add(new Line3D(points[i - 1], points[i]));
                }
            }

            lineDrawer.SetPrimitives(Color.Cyan, pathLines);
        }
        private void UpdateDebugTargetAreas()
        {
            arriveAreaLines.Clear();
            slowDownAreaLines.Clear();

            if (pathGroup != null)
            {
                // Per-agent arrival (green) and slow-down start (yellow) circles around
                // each agent's own route target: the areas are optional, so only agents
                // with configured radii draw their areas.
                foreach (var tank in tankAgents)
                {
                    if (tank.CrowdAgentId < 0 ||
                        !pathGroup.TryGetRoute(tank.CrowdAgentId, out _, out _, out var target) ||
                        !pathGroup.TryGetAreas(tank.CrowdAgentId, out float arriveRadius, out float slowDownRadius) ||
                        !FindFirstGroundPosition<Triangle>(target.X, target.Z, out var ground))
                    {
                        continue;
                    }

                    if (arriveRadius > 0f)
                    {
                        Line3D.AddCircle(arriveAreaLines, ground.Position, arriveRadius, 32);
                    }
                    if (slowDownRadius > 0f)
                    {
                        Line3D.AddCircle(slowDownAreaLines, ground.Position, slowDownRadius, 32);
                    }
                }
            }

            lineDrawer.SetPrimitives(Color.Green, arriveAreaLines);
            lineDrawer.SetPrimitives(Color.Yellow, slowDownAreaLines);
        }

        public override void GameGraphicsResized()
        {
            base.GameGraphicsResized();

            UpdateLayout();
        }
        private void UpdateLayout()
        {
            title.SetPosition(Vector2.Zero);
            help.SetPosition(new Vector2(0, title.Top + title.Height + 2));

            upperPanel.Width = Game.Form.RenderWidth;
            upperPanel.Height = help.Top + help.Height + 3;
        }

        public void NavigationGraphLoaded()
        {
            help.Text = "Point & click over terrain to move the group (Shift & click moves a single tank). Press F1 to show the Navigation mesh.";

            UpdateGraphNodes(tankAgentType);

            pathGroup = GamePathFinderManager.Current.CreateGroupCustom(NavigationGraph, tankAgentType, tankAgents.Count);

            for (int i = 0; i < tankAgents.Count; i++)
            {
                // Seed the group agent from the picked ground position. A tank that never
                // got a valid pick would seed the agent at the model default (Vector3.Zero,
                // out of scene), and a failed add must not alias agent 0: use id -1 so the
                // route lookups skip it.
                if (tankGroundPositions[i] is not Vector3 pos || !pathGroup.TryAddAgent(pos, out int agentId))
                {
                    tankAgents[i].CrowdAgentId = -1;
                    continue;
                }

                tankAgents[i].CrowdAgentId = agentId;

                // Optional per-agent arrival and slow-down areas (same tuning as the
                // controller): the group owns them so the queries and the debug
                // drawing agree on one source of truth.
                pathGroup.SetAreas(agentId, tankAgentType.Radius * ArriveRadiusFactor, tankAgentType.Radius * SlowDownRadiusFactor);
            }

            // Completion feedback: the arrival event fires once every tank is inside its
            // arrival area, the stopped event once every tank has come to rest. The
            // arrival hides the per-tank debug routes until the next move request.
            pathGroup.Arrived += (s, e) =>
            {
                help.Text = "All tanks inside their arrival areas.";
                pathsHidden = true;
            };
            pathGroup.Stopped += (s, e) => help.Text = "All tanks stopped. Point & click to move again.";

            groupManager.Add(pathGroup);

            gameReady = true;
        }
        private void UpdateGraphNodes(AgentType agent)
        {
            terrainGraphDrawer.Clear();

            var nodes = GetNodes(agent).ToArray();
            if (nodes.Length == 0)
            {
                return;
            }

            foreach (var node in nodes)
            {
                var color = Color4.IntToCol(node.Id, 128);
                terrainGraphDrawer.AddPrimitives(color, TrianglesFromPoints(node.GetPoints()));
            }
        }
        private static Triangle[] TrianglesFromPoints(Vector3[] points)
        {
            // GetPoints returns three vertices per triangle; rebuild the triangle list.
            var triangles = new Triangle[points.Length / 3];
            for (int i = 0; i < triangles.Length; i++)
            {
                triangles[i] = new Triangle(points[i * 3], points[i * 3 + 1], points[i * 3 + 2]);
            }
            return triangles;
        }
    }
}
