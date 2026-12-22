using Engine;
using Engine.BuiltIn.Components.Geometry;
using Engine.BuiltIn.Components.Models;
using Engine.BuiltIn.UI;
using Engine.Common;
using Engine.Content;
using Engine.Content.FmtCollada;
using Engine.InputMapping;
using Engine.Mathematics;
using Engine.PathFinding;
using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour;
using Engine.PathFinding.RecastNavigation.Detour.Crowds;
using Engine.Tween;
using Engine.UI;
using Engine.UI.Tween;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using TerrainSamples.Common.Dialogs;
using TerrainSamples.SceneStart;

namespace TerrainSamples.SceneNavMeshTest
{
    /// <summary>
    /// Navigation mesh test scene
    /// </summary>
    class NavmeshTestScene : WalkableScene
    {
        private const string resourcesUIFolder = "Common/UI/Fonts/";
        private const string resourcesUIControls = "Common/UI/Controls/";
        private const string resourcesFont = "Tahoma";
        private const string resourcesButtonFonts = "Verdana, Consolas";
        private const string agentFileName = "agentState.json";
        private const string buildSettingsFileName = "buildSettingsState.json";
        private const string groupSettingsFileName = "groupSettingsState.json";
        private const int dialogWidth = 600;
        private const int dialogHeight = 350;
        private const int dialogItemsPerPage = 10;

        private readonly InputMapper inputMapper;

        public InputEntry GameWindowedLook { get; set; }
        public InputEntry GameExit { get; set; }
        public InputEntry GameHelp { get; set; }
        public InputEntry CamLeft { get; set; }
        public InputEntry CamRight { get; set; }
        public InputEntry CamFwd { get; set; }
        public InputEntry CamBwd { get; set; }
        public InputEntry CamUp { get; set; }
        public InputEntry CamDown { get; set; }
        public InputEntry NmRndPointCircle { get; set; }
        public InputEntry NmRndPoint { get; set; }
        public InputEntry GContac1Point { get; set; }
        public InputEntry GContac2Point { get; set; }

        private UIControlTweener uiTweener;
        private Sprite panel = null;
        private UITextArea title = null;
        private UITextArea debug = null;
        private UITextArea help = null;
        private UITextArea message = null;

        private UIPanel mainPanel = null;
        private UIPanel meshPanel = null;
        private UIPanel groupPanel = null;
        private UIPanel debugPanel = null;

        private readonly Color4 sceneButtonColor = Color4.AdjustSaturation(Color.CornflowerBlue, 1.5f);
        private readonly Color4 sceneButtonTextColor = Color.WhiteSmoke;
        private readonly Color4 sceneBackgroundColor = Color.CornflowerBlue;

        private GeometryColorDrawer<Line3D> lineDrawer = null;
        private GeometryColorDrawer<Triangle> triangleDrawer = null;

        private Model inputGeometry = null;
        private Model debugGeometry = null;
        private InputGeometry nminput = null;
        private readonly Player agent = new();
        private readonly BuildSettings nmsettings = BuildSettings.CreateDefault();

        private readonly GroupManager<CrowdAgentSettings> crowdManager = new();
        private Crowd crowd;
        private CrowdAgentSettings crowdAgentSettings;
        private readonly Color4 groupColor = new Color(125, 97, 255, 255);
        private readonly Color4 groupTargetColor = new Color(125, 197, 255, 255);

        private float? lastElapsedSeconds = null;
        private TimeSpan enqueueTime = TimeSpan.Zero;
        private string loadState = null;

        private bool uiReady = false;
        private bool gameReady = false;
        private readonly StateManager stateManager = new();

        private readonly Color4 pointColor = new(Color.White, 1f);
        private readonly Color4 walkableColor = new(Color.Green, 0.75f);
        private readonly Color4 unwalkableColor = new(Color.Red, 0.75f);

        private readonly Color4 rndColor = new(Color.White, 0.5f);
        private readonly Color4 circleColor = new(Color.Orange, 0.5f);
        private readonly Color4 pickInColor = new(Color.LightGreen, 0.5f);
        private readonly Color4 pickOutColor = new(Color.Pink, 0.5f);
        private readonly Color4 obsColor = new(Color.Yellow, 0.15f);
        private readonly Color4 obsStrongColor = new(Color.Yellow, 0.35f);
        private readonly Color4 areaColor = new(Color.GreenYellow, 0.1f);
        private readonly Color4 areaStrongColor = new(Color.GreenYellow, 0.15f);

        private readonly List<ObstacleMarker> obstacles = [];
        private readonly List<IAreaMarker> areas = [];
        private readonly List<ConnectionMarker> connections = [];
        private GraphDebugTypes debugType = GraphDebugTypes.NavMesh;

        private string pathFinderStartMessage = null;
        private string pathFinderHelpMessage = null;
        private Vector3 lastPosition = Vector3.Zero;
        private Vector3? pathFindingStart = null;
        private Vector3? pathFindingEnd = null;
        private readonly Color4 pathFindingColorPath = new Color(128, 0, 255, 255);
        private readonly Color4 pathFindingColorStart = new Color(97, 0, 255, 255);
        private readonly Color4 pathFindingColorEnd = new Color(0, 97, 255, 255);
        private string addConnectionStartMessage = null;
        private Vector3? addConnectionStart = null;
        private readonly Color4 connectionColor = Color.LightPink;
        private readonly Color4 connectionColorStart = Color.Pink;
        private readonly Color4 connectionColorEnd = Color.DeepPink;

        private bool mapSelected = false;
        private string mapResourcesFolder;
        private string mapFileName;
        private Stopwatch swUpdateGraph = Stopwatch.StartNew();

        private bool dialogVisible = false;
        private string dialogFolder = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        private UIOpenFileDialog loadMapDialog = null;
        private UIOpenFileDialog loadGraphDialog = null;
        private UISaveFileDialog saveGraphDialog = null;
        private const string mapFilesSearchPattern = "*.obj";
        private const string graphFilesSearchPattern = "*.grf";
        private const string graphDefaultFile = "test.grf";

        private readonly AgentEditor agentEditor;
        private readonly BuildSettingsEditor navMeshEditor;
        private readonly GroupEditor groupEditor;

        public NavmeshTestScene(Game game) : base(game)
        {
            inputMapper = new InputMapper(Game);

            agentEditor = new(this);
            navMeshEditor = new(this);
            groupEditor = new(this);

            GameEnvironment.Background = new(0.09f, 0.09f, 0.09f, 1f);

            Game.VisibleMouse = true;
            Game.LockMouse = false;
        }

        public override void Initialize()
        {
            base.Initialize();

            InitializeUI();
        }

        private void InitializeUI()
        {
            var group = LoadResourceGroup.FromTasks(
                [
                    InitializeTweener,
                    InitializeTexts,
                    InitializeDebugButtons,
                    InitializeAgentEditor,
                    InitializeNavMeshEditor,
                    InitializeGroupEditor,
                    InitializeLoadMapDialog,
                    InitializeLoadGraphDialog,
                    InitializeSaveGraphDialog,
                    InitializeDebugDrawers,
                ],
                InitializeComponentsCompleted);

            LoadResources(group);
        }
        private async Task InitializeTweener()
        {
            await AddComponent(new Tweener(this, "Tweener", "Tweener"), SceneObjectUsages.None, 0);

            uiTweener = this.AddUIControlTweener();
        }
        private async Task InitializeTexts()
        {
            var defaultFont18 = FontDescription.FromFamily(resourcesFont, 18);
            var defaultFont12 = FontDescription.FromFamily(resourcesFont, 12);
            defaultFont18.LineAdjust = true;
            defaultFont12.LineAdjust = true;

            var titleDesc = new UITextAreaDescription
            {
                Font = defaultFont18,
                Text = "Navigation Mesh Test Scene",
                TextForeColor = Color.White
            };
            title = await AddComponentUI<UITextArea, UITextAreaDescription>("Title", "Title", titleDesc);

            var debugDesc = new UITextAreaDescription
            {
                Font = defaultFont12,
                TextForeColor = Color.Green
            };
            debug = await AddComponentUI<UITextArea, UITextAreaDescription>("Debug", "Debug", debugDesc);

            var helpDesc = new UITextAreaDescription
            {
                Font = defaultFont12,
                MaxTextLength = 256,
                TextForeColor = Color.Yellow,
                StartsVisible = false,
            };
            help = await AddComponentUI<UITextArea, UITextAreaDescription>("Help", "Help", helpDesc);

            var messageDesc = new UITextAreaDescription
            {
                Font = defaultFont12,
                MaxTextLength = 256,
                TextForeColor = Color.Orange,
                GrowControlWithText = false,
                TextHorizontalAlign = TextHorizontalAlign.Right,
                StartsVisible = false,
            };
            message = await AddComponentUI<UITextArea, UITextAreaDescription>("Message", "Message", messageDesc);

            var spDesc = SpriteDescription.Default(new Color4(0, 0, 0, 0.75f));
            panel = await AddComponentUI<Sprite, SpriteDescription>("Backpanel", "Backpanel", spDesc, LayerUI - 1);
        }
        private async Task InitializeDebugButtons()
        {
            var btnFont = FontDescription.FromFamily(resourcesButtonFonts, 10, FontMapStyles.Regular);
            btnFont.ContentPath = resourcesUIFolder;

            var btnDesc = UIButtonDescription.DefaultTwoStateButton(btnFont, "buttons.png", new Vector4(55, 171, 545, 270) / 600f, new Vector4(55, 171, 545, 270) / 600f);
            btnDesc.ContentPath = resourcesUIControls;
            btnDesc.ColorReleased = new((Color3)sceneButtonColor, 0.8f);
            btnDesc.ColorPressed = new((Color3)sceneButtonColor * 1.2f, 0.9f);
            btnDesc.TextForeColor = Color.Gold;
            btnDesc.TextHorizontalAlign = TextHorizontalAlign.Center;
            btnDesc.TextVerticalAlign = TextVerticalAlign.Middle;
            btnDesc.StartsVisible = false;

            var btnMesh = await InitializeButton("btnMesh", "Mesh", btnDesc, () => stateManager.StartState(States.Mesh));
            var btnRasterizer = await InitializeButton("btnRasterizer", "Rasterizer", btnDesc, () => stateManager.StartState(States.Rasterizer));
            var btnTiles = await InitializeButton("btnTiles", "Tiles", btnDesc, () => stateManager.StartState(States.Tiles));
            var btnObstacle = await InitializeButton("btnObstacle", "Obstacles", btnDesc, () =>
            {
                if (!nmsettings.UseTileCache)
                {
                    ShowMessage("Tile cache must be enabled.");

                    return;
                }

                stateManager.StartState(States.AddObstacle);
            });
            var btnArea = await InitializeButton("btnArea", "Areas", btnDesc, () => stateManager.StartState(States.AddArea));
            var btnConn = await InitializeButton("btnConn", "Connections", btnDesc, () => stateManager.StartState(States.AddConnection));
            var btnPathFinding = await InitializeButton("btnPathFinding", "Path Finding", btnDesc, () => stateManager.StartState(States.PathFinding));
            var btnGroups = await InitializeButton("btnGroups", "Groups", btnDesc, () => stateManager.StartState(States.Group));
            var btnDebug = await InitializeButton("btnDebug", "Debug", btnDesc, () => stateManager.StartState(States.Debug));

            UIButton[] mainBtns = [btnMesh, btnRasterizer, btnTiles, btnObstacle, btnArea, btnConn, btnPathFinding, btnGroups, btnDebug];

            var panDesc = UIPanelDescription.Default(Color.Transparent);
            mainPanel = await AddComponentUI<UIPanel, UIPanelDescription>("MainPanel", "MainPanel", panDesc);
            mainPanel.Spacing = 10;
            mainPanel.Padding = 15;
            mainPanel.SetGridLayout(GridLayout.FixedColumns(mainBtns.Length));
            mainPanel.Visible = false;

            foreach (var b in mainBtns)
            {
                mainPanel.AddChild(b);
            }

            await InitializeMeshPanel(btnDesc);

            await InitializeGroupsPanel(btnDesc);

            await InitializeDebugPanel(btnDesc);
        }
        private async Task<UIButton> InitializeButton(string name, string caption, UIButtonDescription desc, Action clickAction = null)
        {
            var button = await AddComponentUI<UIButton, UIButtonDescription>(name, name, desc, LayerUI);
            button.Caption.Text = caption;

            if (clickAction == null)
            {
                return button;
            }

            button.MouseClick += async (ctrl, args) =>
            {
                if (!gameReady)
                {
                    return;
                }

                if (!args.Buttons.HasFlag(MouseButtons.Left))
                {
                    return;
                }

                await Task.Delay(100);

                clickAction();
            };

            return button;
        }
        private async Task InitializeMeshPanel(UIButtonDescription btnDesc)
        {
            var btnModel = await InitializeButton("btnMeshModel", "Load Model", btnDesc, SelectMap);
            var btnAgent = await InitializeButton("btnMeshAgent", "Agent", btnDesc, () =>
            {
                stateManager.StartState(States.MeshAgent);
            });
            var btnNavMesh = await InitializeButton("btnMeshNavmesh", "Navmesh", btnDesc, () =>
            {
                stateManager.StartState(States.MeshNavMesh);
            });
            var btnBuild = await InitializeButton("btnMeshBuild", "Build", btnDesc, EnqueueGraph);
            var btnSave = await InitializeButton("btnMeshSave", "Save Navmesh", btnDesc, SaveNavmeshToFile);
            var btnLoad = await InitializeButton("btnMeshLoad", "Load Navmesh", btnDesc, LoadNavmeshFromFile);
            var btnBack = await InitializeButton("btnMeshBack", "Back", btnDesc, () =>
            {
                stateManager.StartState(States.Default);
            });

            UIButton[] btnList = [btnModel, btnAgent, btnNavMesh, btnBuild, btnSave, btnLoad, btnBack];

            var desc = UIPanelDescription.Default(Color.Transparent);
            meshPanel = await AddComponentUI<UIPanel, UIPanelDescription>("MeshPanel", "MeshPanel", desc);
            meshPanel.Spacing = 10;
            meshPanel.Padding = 15;
            meshPanel.SetGridLayout(GridLayout.FixedRows(btnList.Length));
            meshPanel.Visible = false;

            meshPanel.AddChildren(btnList);
        }
        private async Task InitializeGroupsPanel(UIButtonDescription btnDesc)
        {
            var btnSettings = await InitializeButton("btnGroupSettings", "Group Settings", btnDesc, () =>
            {
                stateManager.StartState(States.GroupSettings);
            });
            var btnAddAgents = await InitializeButton("btnGroupAddAgents", "Add Agents", btnDesc, () =>
            {
                stateManager.StartState(States.GroupAddAgents);
            });
            var btnMoveTarget = await InitializeButton("btnGroupMoveTarget", "Move Target", btnDesc, () =>
            {
                stateManager.StartState(States.GroupMoveTarget);
            });
            var btnBack = await InitializeButton("btnGroupBack", "Back", btnDesc, () =>
            {
                stateManager.StartState(States.Default);

                ClearGroupData();
            });

            UIButton[] btnList = [btnSettings, btnAddAgents, btnMoveTarget, btnBack];

            var desc = UIPanelDescription.Default(Color.Transparent);
            groupPanel = await AddComponentUI<UIPanel, UIPanelDescription>("GroupPanel", "GroupPanel", desc);
            groupPanel.Spacing = 10;
            groupPanel.Padding = 15;
            groupPanel.SetGridLayout(GridLayout.FixedRows(btnList.Length));
            groupPanel.Visible = false;

            groupPanel.AddChildren(btnList);
        }
        private async Task InitializeDebugPanel(UIButtonDescription btnDesc)
        {
            List<UIButton> btnList = [];

            var enumValues = Enum.GetValues<GraphDebugTypes>();
            foreach (var dType in enumValues)
            {
                var btn = await InitializeButton($"btnDebug{dType}", $"{dType}", btnDesc, async () =>
                {
                    if (debugType == dType)
                    {
                        return;
                    }

                    await Task.Delay(100);

                    debugType = dType;

                    DrawGraphNodes(agent);
                });
                btnList.Add(btn);
            }

            var btnBack = await InitializeButton("btnDebugBack", "Back", btnDesc, () =>
            {
                stateManager.StartState(States.Default);
            });
            btnList.Add(btnBack);

            var desc = UIPanelDescription.Default(Color.Transparent);
            debugPanel = await AddComponentUI<UIPanel, UIPanelDescription>("DebugPanel", "DebugPanel", desc);
            debugPanel.Spacing = 10;
            debugPanel.Padding = 15;
            debugPanel.SetGridLayout(GridLayout.FixedRows(btnList.Count));
            debugPanel.Visible = false;

            debugPanel.AddChildren([.. btnList]);
        }
        private async Task InitializeAgentEditor()
        {
            var defaultFont18 = FontDescription.FromFamily(resourcesFont, 18);
            var defaultFont12 = FontDescription.FromFamily(resourcesFont, 12);
            defaultFont18.LineAdjust = true;
            defaultFont12.LineAdjust = true;

            agentEditor.CloseCallback += (accept) =>
            {
                if (accept)
                {
                    agentEditor.UpdateAgent(agent);

                    SerializationHelper.SerializeToFile(agent, agentFileName);
                }

                agentEditor.Visible = false;

                stateManager.StartState(States.Mesh);
            };

            await agentEditor.Initialize(defaultFont18, defaultFont12);
        }
        private async Task InitializeNavMeshEditor()
        {
            var defaultFont18 = FontDescription.FromFamily(resourcesFont, 18);
            var defaultFont12 = FontDescription.FromFamily(resourcesFont, 12);
            defaultFont18.LineAdjust = true;
            defaultFont12.LineAdjust = true;

            navMeshEditor.CloseCallback += (accept) =>
            {
                if (accept)
                {
                    navMeshEditor.UpdateSettings(nmsettings);

                    SerializationHelper.SerializeToFile(nmsettings, buildSettingsFileName);
                }

                navMeshEditor.Visible = false;

                stateManager.StartState(States.Mesh);
            };

            await navMeshEditor.Initialize(defaultFont18, defaultFont12);
        }
        private async Task InitializeGroupEditor()
        {
            var defaultFont18 = FontDescription.FromFamily(resourcesFont, 18);
            var defaultFont12 = FontDescription.FromFamily(resourcesFont, 12);
            defaultFont18.LineAdjust = true;
            defaultFont12.LineAdjust = true;

            groupEditor.CloseCallback += (accept) =>
            {
                if (accept)
                {
                    groupEditor.UpdateSettings(ref crowdAgentSettings);

                    crowd.UpdateSettings(crowdAgentSettings);

                    SerializationHelper.SerializeToFile(crowdAgentSettings, groupSettingsFileName);
                }

                groupEditor.Visible = false;

                stateManager.StartState(States.Group);
            };

            await groupEditor.Initialize(defaultFont18, defaultFont12);
        }
        private async Task InitializeLoadMapDialog()
        {
            loadMapDialog = new(this, nameof(loadMapDialog), dialogWidth, dialogHeight, dialogItemsPerPage, LayerUI)
            {
                ButtonColor = sceneButtonColor,
                ButtonTextColor = sceneButtonTextColor,
                BackgroundColor = sceneBackgroundColor,
            };

            loadMapDialog.OnAcceptHandler += (sender, args) =>
            {
                dialogVisible = false;

                string fileName = loadMapDialog.SelectedFileName;
                if (string.IsNullOrWhiteSpace(fileName))
                {
                    return;
                }
                dialogFolder = Path.GetDirectoryName(fileName);

                if (debugGeometry != null)
                {
                    debugGeometry.Active = false;
                    debugGeometry.Visible = false;
                }

                mapSelected = false;
                mapResourcesFolder = dialogFolder;
                mapFileName = Path.GetFileName(fileName);
                mapSelected = true;

                InitializeMapData();
            };
            loadMapDialog.OnCancelHandler += (sender, args) =>
            {
                dialogVisible = false;
            };

            await loadMapDialog.Initialize(dialogFolder, resourcesButtonFonts);
        }
        private async Task InitializeLoadGraphDialog()
        {
            loadGraphDialog = new(this, nameof(loadGraphDialog), dialogWidth, dialogHeight, dialogItemsPerPage, LayerUI)
            {
                ButtonColor = sceneButtonColor,
                ButtonTextColor = sceneButtonTextColor,
                BackgroundColor = sceneBackgroundColor,
            };

            loadGraphDialog.OnAcceptHandler += (sender, args) =>
            {
                dialogVisible = false;

                string fileName = loadGraphDialog.SelectedFileName;
                if (string.IsNullOrWhiteSpace(fileName))
                {
                    return;
                }
                dialogFolder = Path.GetDirectoryName(fileName);

                LoadNavigationGraphFromFile(fileName);
            };
            loadGraphDialog.OnCancelHandler += (sender, args) =>
            {
                dialogVisible = false;
            };

            await loadGraphDialog.Initialize(dialogFolder, resourcesButtonFonts);
        }
        private async Task InitializeSaveGraphDialog()
        {
            saveGraphDialog = new(this, nameof(saveGraphDialog), dialogWidth, dialogHeight, dialogItemsPerPage)
            {
                ButtonColor = sceneButtonColor,
                ButtonTextColor = sceneButtonTextColor,
                BackgroundColor = sceneBackgroundColor,
            };

            saveGraphDialog.OnAcceptHandler += (sender, args) =>
            {
                dialogVisible = false;

                string fileName = saveGraphDialog.SelectedFileName;
                if (string.IsNullOrWhiteSpace(fileName))
                {
                    return;
                }
                dialogFolder = Path.GetDirectoryName(fileName);

                PathFinderDescription.Save(fileName, NavigationGraph);
            };
            saveGraphDialog.OnCancelHandler += (sender, args) =>
            {
                dialogVisible = false;
            };

            await saveGraphDialog.Initialize(dialogFolder, resourcesButtonFonts);
        }
        private async Task InitializeDebugDrawers()
        {
            var markDrawerDesc = new GeometryColorDrawerDescription<Triangle>()
            {
                Count = 100000,
                DepthEnabled = true,
                BlendMode = BlendModes.Alpha,
            };
            triangleDrawer = await AddComponentEffect<GeometryColorDrawer<Triangle>, GeometryColorDrawerDescription<Triangle>>("DEBUG++ Marks", "DEBUG++ Marks", markDrawerDesc);

            var volumesDrawerDesc = new GeometryColorDrawerDescription<Line3D>()
            {
                Count = 100000,
                DepthEnabled = false,
                BlendMode = BlendModes.Alpha,
            };
            lineDrawer = await AddComponentEffect<GeometryColorDrawer<Line3D>, GeometryColorDrawerDescription<Line3D>>("DEBUG++ Volumes", "DEBUG++ Volumes", volumesDrawerDesc, LayerEffects + 1);
        }
        private void InitializeComponentsCompleted(LoadResourcesResult resUi)
        {
            resUi.ThrowExceptions();

            UpdateLayout();

            ConfigureStateManager();
            ConfigureInputMapping();
            ConfigureLights();

            Camera.NearPlaneDistance = 0.01f;
            Camera.FarPlaneDistance *= 2;

            uiReady = true;

            mapSelected = false;
        }
        private void ConfigureStateManager()
        {
            stateManager.InitializeState(States.Default, StartDefaultState, UpdateGameStateDefault);

            stateManager.InitializeState(States.Mesh, StartMeshState, null);
            stateManager.InitializeState(States.MeshAgent, StartAgentState, null);
            stateManager.InitializeState(States.MeshNavMesh, StartNavMeshState, null);

            stateManager.InitializeState(States.Rasterizer, StartRasterizerState, UpdateGameStateRasterizer);

            stateManager.InitializeState(States.Tiles, StartTilesState, UpdateGameStateTiles);

            stateManager.InitializeState(States.AddObstacle, StartAddObstacleState, UpdateGameStateAddObstacle);

            stateManager.InitializeState(States.AddArea, StartAddAreaState, UpdateGameStateAddArea);

            stateManager.InitializeState(States.AddConnection, StartAddConnectionState, UpdateGameStateAddConnection);

            stateManager.InitializeState(States.PathFinding, StartPathFindingState, UpdateGameStatePathFinding);

            stateManager.InitializeState(States.Group, StartGroupState, UpdateGameStateGroup);
            stateManager.InitializeState(States.GroupSettings, StartGroupSettingsState, null);
            stateManager.InitializeState(States.GroupAddAgents, StartGroupAddAgentsState, UpdateGameStateGroupAddAgent);
            stateManager.InitializeState(States.GroupMoveTarget, StartGroupMoveTargetState, UpdateGameStateGroupMoveTarget);

            stateManager.InitializeState(States.Debug, StartDebugState, UpdateGameStateDebug);
        }
        private void ConfigureInputMapping()
        {
            InputMapperDescription mapperDescription = new()
            {
                InputEntries =
                [
                    new("GameWindowedLook", MouseButtons.Right),
                    new("GameExit", Keys.Escape),
                    new("GameHelp", Keys.F1),
                    new("CamLeft", Keys.A),
                    new("CamRight", Keys.D),
                    new("CamFwd", Keys.W),
                    new("CamBwd", Keys.S),
                    new("CamUp", Keys.Space),
                    new("CamDown", Keys.C),
                    new("NmRndPointCircle", MouseButtons.Middle),
                    new("NmRndPoint", Keys.R),
                    new("GContac1Point", MouseButtons.Left),
                    new("GContac2Point", MouseButtons.Right),
                ]
            };

            if (!inputMapper.LoadMapping(mapperDescription, out string errorMessage))
            {
                ShowMessage($"Error configuring key mapping: {errorMessage}. Press Escape to exit.", 15000);

                GameExit = new(Game, Keys.Escape);

                return;
            }

            GameWindowedLook = inputMapper.Get("GameWindowedLook");
            GameExit = inputMapper.Get("GameExit");
            GameHelp = inputMapper.Get("GameHelp");
            CamLeft = inputMapper.Get("CamLeft");
            CamRight = inputMapper.Get("CamRight");
            CamFwd = inputMapper.Get("CamFwd");
            CamBwd = inputMapper.Get("CamBwd");
            CamUp = inputMapper.Get("CamUp");
            CamDown = inputMapper.Get("CamDown");
            NmRndPointCircle = inputMapper.Get("NmRndPointCircle");
            NmRndPoint = inputMapper.Get("NmRndPoint");
            GContac1Point = inputMapper.Get("GContac1Point");
            GContac2Point = inputMapper.Get("GContac2Point");

            help.Text = GetHelpText();

            pathFinderStartMessage = $"Press {GContac1Point} to add the start point. Then, press {GContac1Point} to add the end point.";
            pathFinderHelpMessage = $"Press {GContac1Point} to add the end point. {GContac2Point} to change the start point. {GameExit} to close the path finding tool.";

            addConnectionStartMessage = $"Press {GContac1Point} to add the start point. Then, press {GContac1Point} to add the end point.";
        }
        private void ConfigureLights()
        {
            Lights.KeyLight.CastShadow = false;
            Lights.BackLight.Enabled = true;
            Lights.FillLight.Enabled = true;
        }

        private void SelectMap()
        {
            if (dialogVisible)
            {
                return;
            }

            loadMapDialog.ShowDialog("Please select a model to continue", dialogFolder, mapFilesSearchPattern);
            dialogVisible = true;
        }
        private void InitializeMapData()
        {
            var group = LoadResourceGroup.FromTasks(
                InitializeMesh,
                InitializeMapDataCompleted);

            LoadResources(group);
        }
        private async Task InitializeMesh()
        {
            var desc = new ModelDescription()
            {
                TextureIndex = 0,
                CastShadow = ShadowCastingAlgorihtms.All,
                UseAnisotropicFiltering = true,
                Content = new()
                {
                    ContentFolder = mapResourcesFolder,
                    ContentFilename = mapFileName,
                },
                PathFindingHull = PickingHullTypes.Perfect,
                StartsVisible = false,
            };

            if (inputGeometry != null)
            {
                inputGeometry.Active = false;
                inputGeometry.Visible = false;
                RemoveComponent(inputGeometry);
            }

            await Task.Delay(100);

            inputGeometry = await AddComponentGround<Model, ModelDescription>("NavMesh", "NavMesh", desc);

            var whiteRubber = MaterialCookTorrance.FromBuiltIn(BuiltInMaterials.WhiteRubber);
            whiteRubber.AmbientColor = Color.White;
            whiteRubber.DiffuseColor = Color.White;
            var meshMaterial = MeshMaterial.FromMaterial(whiteRubber);

            string[] materials = inputGeometry.GetMaterialNames();
            foreach (var mat in materials)
            {
                inputGeometry.ReplaceMaterial(mat, meshMaterial);
            }

            var pathFilter = new NavQueryFilter();
            pathFilter.SetAreaCost(NavAreaTypes.Rock, 1f);
            pathFilter.SetAreaCost(NavAreaTypes.Soil, 2f);
            pathFilter.SetAreaCost(NavAreaTypes.Grass, 5f);

            ConfigureAgent(pathFilter);

            ConfigureNavmeshSettings();

            ConfigureGroupSettings();

            nminput = new(GetTrianglesForNavigationGraph);

            PathFinderDescription = new(nmsettings, nminput, [agent]);
        }
        private void ConfigureAgent(NavQueryFilter pathFilter)
        {
            //Try to read from disk
            if (File.Exists(agentFileName))
            {
                var agentFile = SerializationHelper.DeserializeFromFile<Player>(agentFileName);

                agent.Name = agentFile.Name;
                agent.Height = agentFile.Height;
                agent.Radius = agentFile.Radius;
                agent.MaxClimb = agentFile.MaxClimb;
                agent.MaxSlope = agentFile.MaxSlope;
                agent.Velocity = agentFile.Velocity;
                agent.VelocitySlow = agentFile.VelocitySlow;

                agent.PathFilter = pathFilter;

                return;
            }

            agent.Name = "Player";
            agent.Height = 2.4f;
            agent.Radius = 1.3f;
            agent.MaxClimb = 0.2f;
            agent.MaxSlope = 40f;
            agent.Velocity = 3f;
            agent.VelocitySlow = 1f;
            agent.PathFilter = pathFilter;
        }
        private void ConfigureNavmeshSettings()
        {
            //Try to read from disk
            if (File.Exists(buildSettingsFileName))
            {
                var settingsFile = SerializationHelper.DeserializeFromFile<BuildSettings>(buildSettingsFileName);

                nmsettings.CellSize = settingsFile.CellSize;
                nmsettings.CellHeight = settingsFile.CellHeight;
                nmsettings.RegionMinSize = settingsFile.RegionMinSize;
                nmsettings.RegionMergeSize = settingsFile.RegionMergeSize;
                nmsettings.PartitionType = settingsFile.PartitionType;
                nmsettings.FilterLedgeSpans = settingsFile.FilterLedgeSpans;
                nmsettings.FilterLowHangingObstacles = settingsFile.FilterLowHangingObstacles;
                nmsettings.FilterWalkableLowHeightSpans = settingsFile.FilterWalkableLowHeightSpans;
                nmsettings.EdgeMaxLength = settingsFile.EdgeMaxLength;
                nmsettings.EdgeMaxError = settingsFile.EdgeMaxError;
                nmsettings.VertsPerPoly = settingsFile.VertsPerPoly;
                nmsettings.DetailSampleDist = settingsFile.DetailSampleDist;
                nmsettings.DetailSampleMaxError = settingsFile.DetailSampleMaxError;
                nmsettings.BuildMode = settingsFile.BuildMode;
                nmsettings.TileSize = settingsFile.TileSize;
                nmsettings.BuildAllTiles = settingsFile.BuildAllTiles;
                nmsettings.UseTileCache = settingsFile.UseTileCache;

                nmsettings.EnableDebugInfo = true;

                return;
            }

            //Rasterization
            nmsettings.CellSize = 0.3f;
            nmsettings.CellHeight = 0.2f;

            //Region
            nmsettings.RegionMinSize = 8;
            nmsettings.RegionMergeSize = 20;

            //Partitioning
            nmsettings.PartitionType = SamplePartitionTypes.Watershed;

            //Filtering
            nmsettings.FilterLedgeSpans = true;
            nmsettings.FilterLowHangingObstacles = true;
            nmsettings.FilterWalkableLowHeightSpans = true;

            //Polygonization
            nmsettings.EdgeMaxLength = 12f;
            nmsettings.EdgeMaxError = 1.3f;
            nmsettings.VertsPerPoly = 6;

            //Detail mesh
            nmsettings.DetailSampleDist = 6;
            nmsettings.DetailSampleMaxError = 1;

            //Tiling
            nmsettings.BuildMode = BuildModes.Tiled;
            nmsettings.TileSize = 32;
            nmsettings.BuildAllTiles = false;

            //Debugging
            nmsettings.EnableDebugInfo = true;
        }
        private void ConfigureGroupSettings()
        {
            //Try to read from disk
            if (File.Exists(groupSettingsFileName))
            {
                var settingsFile = SerializationHelper.DeserializeFromFile<CrowdAgentSettings>(groupSettingsFileName);

                crowdAgentSettings.Radius = settingsFile.Radius;
                crowdAgentSettings.Height = settingsFile.Height;

                crowdAgentSettings.MaxAcceleration = settingsFile.MaxAcceleration;
                crowdAgentSettings.MaxSpeed = settingsFile.MaxSpeed;
                crowdAgentSettings.SlowDownRadiusFactor = settingsFile.SlowDownRadiusFactor;

                crowdAgentSettings.CollisionQueryRange = settingsFile.CollisionQueryRange;
                crowdAgentSettings.PathOptimizationRange = settingsFile.PathOptimizationRange;
                crowdAgentSettings.QueryFilterTypeIndex = settingsFile.QueryFilterTypeIndex;

                crowdAgentSettings.ObstacleAvoidance = settingsFile.ObstacleAvoidance;
                crowdAgentSettings.AvoidanceQuality = settingsFile.AvoidanceQuality;
                crowdAgentSettings.Separation = settingsFile.Separation;
                crowdAgentSettings.SeparationWeight = settingsFile.SeparationWeight;

                crowdAgentSettings.OptimizeVisibility = settingsFile.OptimizeVisibility;
                crowdAgentSettings.OptimizeTopology = settingsFile.OptimizeTopology;
                crowdAgentSettings.AnticipateTurns = settingsFile.AnticipateTurns;

                return;
            }

            crowdAgentSettings = CrowdAgentSettings.FromAgent(agent);
        }
        private void InitializeMapDataCompleted(LoadResourcesResult res)
        {
            if (!res.Completed)
            {
                ShowMessage(res.GetErrorMessage());

                return;
            }

            var bbox = inputGeometry.GetBoundingBox();
            var center = bbox.Center;
            float maxD = MathF.Max(MathF.Max(bbox.Width, bbox.Height), bbox.Depth);

            Camera.SetInterest(center);
            Camera.SetPosition(center + new Vector3(1f, 1.2f, 1f) * maxD * 0.8f);
            Camera.FarPlaneDistance = maxD * 2.2f;
            Camera.MovementDelta = maxD;
            Camera.SlowMovementDelta = maxD * 0.1f;

            inputGeometry.Visible = true;

            EnqueueGraph();
        }

        public override void Update(IGameTime gameTime)
        {
            base.Update(gameTime);

            if (!uiReady)
            {
                return;
            }

            UpdateUI();

            if (GameHelp.JustReleased)
            {
                help.Visible = !help.Visible;
            }

            UpdateCameraInput();

            UpdateLoadingText();

            if (!mapSelected)
            {
                SelectMap();
            }

            if (!gameReady)
            {
                return;
            }

            UpdateGameState();
        }
        private void UpdateUI()
        {
            if (agentEditor.Visible)
            {
                agentEditor.Update();
            }

            if (navMeshEditor.Visible)
            {
                navMeshEditor.Update();
            }

            if (groupEditor.Visible)
            {
                groupEditor.Update();
            }
        }
        private void UpdateCameraInput()
        {
            if (InputProcessedByUI)
            {
                return;
            }

            if (CamLeft.Pressed)
            {
                Camera.MoveLeft(Game.GameTime, Game.Input.ShiftPressed);
            }

            if (CamRight.Pressed)
            {
                Camera.MoveRight(Game.GameTime, Game.Input.ShiftPressed);
            }

            if (CamFwd.Pressed)
            {
                Camera.MoveForward(Game.GameTime, Game.Input.ShiftPressed);
            }

            if (CamBwd.Pressed)
            {
                Camera.MoveBackward(Game.GameTime, Game.Input.ShiftPressed);
            }

            if (CamUp.Pressed)
            {
                Camera.MoveUp(Game.GameTime, Game.Input.ShiftPressed);
            }

            if (CamDown.Pressed)
            {
                Camera.MoveDown(Game.GameTime, Game.Input.ShiftPressed);
            }

            if (Game.Input.MouseWheelDelta > 0)
            {
                Camera.MoveForward(Game.GameTime, Game.Input.ShiftPressed);
            }

            if (Game.Input.MouseWheelDelta < 0)
            {
                Camera.MoveBackward(Game.GameTime, Game.Input.ShiftPressed);
            }

            if (GameWindowedLook.Pressed)
            {
                Camera.RotateMouse(
                    Game.GameTime,
                    Game.Input.MouseXDelta,
                    Game.Input.MouseYDelta);
            }
        }
        private void UpdateLoadingText()
        {
            string partition = nmsettings.UseTileCache ? "Using TileCache" : $"Partition {nmsettings.PartitionType}";
            string loading = loadState ?? $"Build Time: {lastElapsedSeconds:0.00000} seconds.";
            debug.Text = $"Build {nmsettings.BuildMode} | {partition} => {loading}";
        }
        private void UpdateGameState()
        {
            if (InputProcessedByUI)
            {
                return;
            }

            stateManager.UpdateState();
        }

        private void UpdateGameStateDefault()
        {
            if (GameExit.JustReleased)
            {
                Game.SetScene<StartScene>();
            }

            UpdateNavmeshInput();
            UpdateGraphInput();
        }
        private void UpdateNavmeshInput()
        {
            if (NmRndPointCircle.JustReleased)
            {
                UpdateFindRandomPointCircleInput();
            }

            if (NmRndPoint.JustReleased)
            {
                UpdateFindRandomPointInput();
            }
        }
        private void UpdateFindRandomPointCircleInput()
        {
            lineDrawer.Clear(rndColor);
            lineDrawer.Clear(circleColor);
            lineDrawer.Clear(pickInColor);
            lineDrawer.Clear(pickOutColor);

            var pRay = GetPickingRay(PickingHullTypes.Perfect);

            if (!this.PickNearest(in pRay, SceneObjectUsages.None, out ScenePickingResult<Triangle> r))
            {
                return;
            }

            DrawPoint(r.PickingResult.Position, 0.25f, rndColor);
            DrawTriangle(r.PickingResult.Primitive, rndColor);

            float radius = 5;

            DrawCircle(r.PickingResult.Position, radius, circleColor);

            var pPos = r.PickingResult.Position;
            var pt = NavigationGraph.FindRandomPoint(agent, in pPos, radius);
            if (!pt.HasValue)
            {
                return;
            }

            float dist = Vector3.Distance(r.PickingResult.Position, pt.Value);
            var color = dist < radius ? pickInColor : pickOutColor;
            DrawPoint(pt.Value, 2.5f, color);
        }
        private void UpdateFindRandomPointInput()
        {
            lineDrawer.Clear(pickInColor);

            var pt = NavigationGraph.FindRandomPoint(agent);
            if (pt.HasValue)
            {
                DrawPoint(pt.Value, 2.5f, pickInColor);
            }
        }
        private void UpdateGraphInput()
        {
            if (GContac1Point.JustReleased)
            {
                UpdateContactInput();
            }
        }
        private void UpdateContactInput()
        {
            lineDrawer.Clear(walkableColor);
            lineDrawer.Clear(unwalkableColor);
            lineDrawer.Clear(pointColor);

            var pRay = GetPickingRay(PickingHullTypes.Perfect);

            if (!this.PickNearest(in pRay, SceneObjectUsages.None, out ScenePickingResult<Triangle> r))
            {
                return;
            }

            lastPosition = r.PickingResult.Position;

            bool walkable = IsWalkable(agent, lastPosition, agent.MaxClimb, out var nearest);
            var pColor = walkable ? walkableColor : unwalkableColor;

            if (nearest.HasValue)
            {
                DrawCircle(nearest.Value + new Vector3(0.02f), 0.1f, pointColor);
            }

            DrawPoint(lastPosition, 0.1f, pColor);
            DrawTriangle(r.PickingResult.Primitive, pColor);

            DrawGraphNodes(agent);
        }

        private void UpdateGameStateRasterizer()
        {
            if (GameExit.JustReleased)
            {
                stateManager.StartState(States.Default);
            }

            if (!GContac1Point.JustReleased)
            {
                return;
            }

            UpdateRasterization();
        }
        private void UpdateRasterization()
        {
            var pRay = GetPickingRay(PickingHullTypes.Perfect);
            if (!this.PickNearest(in pRay, SceneObjectUsages.None, out ScenePickingResult<Triangle> r))
            {
                return;
            }

            BoundingBox bounds;
            int width;
            int height;
            if (nmsettings.BuildMode == BuildModes.Solo)
            {
                Config.CalcGridSize(nminput.BoundingBox, nmsettings.CellSize, out width, out height);
                bounds = nminput.BoundingBox;
            }
            else
            {
                NavMesh.GetTileAtPosition(r.PickingResult.Position, nmsettings.TileCellSize, nminput.BoundingBox, out var tx, out var ty);
                var tiledCfg = TilesConfig.GetTilesConfig(nmsettings, agent, nminput.BoundingBox);

                width = tiledCfg.Width;
                height = tiledCfg.Height;
                bounds = tiledCfg.CalculateTileBounds(tx, ty);
            }

            int walkableClimb = (int)MathF.Floor(agent.MaxClimb / nmsettings.CellHeight);

            RasterizerSettings settings = new()
            {
                WalkableSlopeAngle = agent.MaxSlope,
                WalkableClimb = walkableClimb,
                Bounds = bounds,
                Width = width,
                Height = height,
                CellSize = nmsettings.CellSize,
                CellHeight = nmsettings.CellHeight,
            };

            triangleDrawer.Clear(Color.CornflowerBlue);
            triangleDrawer.Clear(Color.OrangeRed);
            triangleDrawer.Clear(Color.Yellow);
            triangleDrawer.Clear(Color.Blue);

            lineDrawer.Clear(Color.CornflowerBlue);
            lineDrawer.Clear(Color.OrangeRed);
            lineDrawer.Clear(Color.Yellow);
            lineDrawer.Clear(Color.Blue);

            var rData = Rasterizer.Rasterize([r.PickingResult.Primitive], settings).ToArray();
            if (rData.Length > 0)
            {
                DrawDividedPolys(Color.CornflowerBlue, Color.OrangeRed, Color.Yellow, Color.Blue);
            }
        }

        private void UpdateGameStateTiles()
        {
            if (GameExit.JustReleased)
            {
                stateManager.StartState(States.Default);
            }

            if (!GContac1Point.JustReleased)
            {
                return;
            }

            var pRay = GetPickingRay(PickingHullTypes.Perfect);

            if (!this.PickNearest(in pRay, SceneObjectUsages.None, out ScenePickingResult<Triangle> r))
            {
                return;
            }

            lastPosition = r.PickingResult.Position;

            ToggleTile(lastPosition);
        }
        private void ToggleTile(Vector3 tilePosition)
        {
            if (NavigationGraph == null)
            {
                return;
            }

            bool remove = Game.Input.ShiftPressed;
            bool create = Game.Input.ControlPressed;

            lastElapsedSeconds = null;
            loadState = $"Updating tile at {tilePosition}.";
            swUpdateGraph = Stopwatch.StartNew();

            if (create)
            {
                NavigationGraph.CreateAt(in tilePosition, NavigationGraphUpdated);
                return;
            }

            if (remove)
            {
                NavigationGraph.RemoveAt(in tilePosition, NavigationGraphUpdated);
                return;
            }

            NavigationGraph.UpdateAt(in tilePosition, NavigationGraphUpdated);
        }
        public void NavigationGraphUpdated(GraphUpdateStates state)
        {
            if (state != GraphUpdateStates.Updated)
            {
                return;
            }

            swUpdateGraph.Stop();
            lastElapsedSeconds = swUpdateGraph.ElapsedMilliseconds / 1000.0f;
            loadState = null;

            DrawGraphNodes(agent);
        }

        private void UpdateGameStateAddObstacle()
        {
            if (GameExit.JustReleased)
            {
                stateManager.StartState(States.Default);
            }

            if (!GContac1Point.JustReleased)
            {
                return;
            }

            bool remove = Game.Input.ShiftPressed;
            if (remove)
            {
                UpdateObstacleRemove();
            }
            else
            {
                UpdateObstacleAdd();
            }
        }
        private void UpdateObstacleAdd()
        {
            var pRay = GetPickingRay(PickingHullTypes.Perfect);
            if (!this.PickNearest(in pRay, SceneObjectUsages.None, out ScenePickingResult<Triangle> r))
            {
                return;
            }

            var p = r.PickingResult.Position;
            float h = 1f;
            var center = new Vector3(p.X, p.Y + (h * 0.5f), p.Z);
            var cy = new BoundingCylinder(center, 0.5f, h);
            int id = NavigationGraph.AddObstacle(in cy);
            NavigationGraph.UpdateObstacles((status) =>
            {
                if (status == GraphUpdateStates.Updated)
                {
                    obstacles.Add(new()
                    {
                        Id = id,
                        Obstacle = cy,
                    });

                    DrawGraphObstaclesAreasAndConnections();

                    stateManager.StartState(States.Default);
                }
            });
        }
        private void UpdateObstacleRemove()
        {
            Ray ray = GetPickingRay(PickingHullTypes.Perfect);

            foreach (var obs in obstacles)
            {
                if (obs.Bbox.Intersects(in ray))
                {
                    NavigationGraph.RemoveObstacle(obs.Id);
                    obstacles.Remove(obs);
                    DrawGraphObstaclesAreasAndConnections();

                    var center = obs.Obstacle.Center;
                    NavigationGraph.UpdateAt(in center);

                    stateManager.StartState(States.Default);
                    break;
                }
            }
        }

        private void UpdateGameStateAddArea()
        {
            if (GameExit.JustReleased)
            {
                stateManager.StartState(States.Default);
            }

            if (!GContac1Point.JustReleased)
            {
                return;
            }

            bool remove = Game.Input.ShiftPressed;
            if (remove)
            {
                UpdateAreaRemove();
            }
            else
            {
                UpdateAreaAdd();
            }
        }
        private void UpdateAreaAdd()
        {
            var pRay = GetPickingRay(PickingHullTypes.Perfect);
            if (!this.PickNearest(in pRay, SceneObjectUsages.None, out ScenePickingResult<Triangle> r))
            {
                return;
            }

            float hmin = -0.5f;
            float hmax = 1f;

            var center = r.PickingResult.Position;
            center.Y = 0;
            float radius = 2.5f;
            var circle = GeometryUtil.CreateCircle(Topology.LineList, center, radius, 12);
            Vector3[] verts = [.. circle.Vertices];

            GraphAreaPolygon p = new(verts, hmin, hmax);
            p.SetAreaType(NavAreaTypes.Grass);

            int id = PathFinderDescription.AddArea(p);
            areas.Add(new ConvexAreaMarker() { Id = id, Vertices = verts, MinH = hmin, MaxH = hmax });

            EnqueueGraph();

            stateManager.StartState(States.Default);
        }
        private void UpdateAreaRemove()
        {
            Ray ray = GetPickingRay(PickingHullTypes.Perfect);

            var area = areas.Find(a => a.IntersectsRay(in ray));
            if (area == null)
            {
                return;
            }

            PathFinderDescription.RemoveArea(area.Id);
            areas.Remove(area);

            EnqueueGraph();

            stateManager.StartState(States.Default);
        }

        private void UpdateGameStateAddConnection()
        {
            if (GameExit.JustReleased)
            {
                stateManager.StartState(States.Default);
            }

            if (!GContac1Point.JustReleased)
            {
                return;
            }

            bool remove = Game.Input.ShiftPressed;
            if (remove)
            {
                UpdateConnectionRemove();
            }
            else
            {
                UpdateConnectionAdd();
            }
        }
        private void UpdateConnectionAdd()
        {
            var pRay = GetPickingRay(PickingHullTypes.Perfect);
            if (!this.PickNearest(in pRay, SceneObjectUsages.None, out ScenePickingResult<Triangle> r))
            {
                return;
            }

            float rad = 0.5f;

            if (addConnectionStart == null)
            {
                addConnectionStart = r.PickingResult.Position;
                DrawCircle(addConnectionStart.Value, rad, connectionColorStart);

                return;
            }

            var addConnectionEnd = r.PickingResult.Position;
            DrawCircle(addConnectionEnd, rad, connectionColorEnd);

            bool bidir = Game.Input.ControlPressed;
            int id = PathFinderDescription.AddConnection(addConnectionStart.Value, addConnectionEnd, rad, bidir, NavAreaTypes.Rock, AgentActionTypes.Jump);
            connections.Add(new() { Id = id, From = addConnectionStart.Value, To = addConnectionEnd, Radius = rad, BiDirectional = bidir });

            EnqueueGraph();

            lineDrawer.Clear(connectionColorStart);
            lineDrawer.Clear(connectionColorEnd);

            stateManager.StartState(States.Default);
        }
        private void UpdateConnectionRemove()
        {
            Ray ray = GetPickingRay(PickingHullTypes.Perfect);

            foreach (var con in connections)
            {
                if (!con.IntersectsRay(in ray))
                {
                    continue;
                }

                PathFinderDescription.RemoveConnection(con.Id);
                connections.Remove(con);

                EnqueueGraph();

                stateManager.StartState(States.Default);
                break;
            }
        }

        private void UpdateGameStatePathFinding()
        {
            if (GameExit.JustReleased)
            {
                stateManager.StartState(States.Default);
            }

            if (!GContac1Point.JustReleased && !GContac2Point.JustReleased)
            {
                return;
            }

            var pRay = GetPickingRay(PickingHullTypes.Perfect);
            if (!this.PickNearest(in pRay, SceneObjectUsages.None, out ScenePickingResult<Triangle> r))
            {
                return;
            }

            if (GContac2Point.JustReleased || pathFindingStart == null)
            {
                pathFindingStart = r.PickingResult.Position;

                UpdatePathFindingData();

                return;
            }

            pathFindingEnd = r.PickingResult.Position;

            UpdatePathFindingData();
        }
        private void UpdatePathFindingData()
        {
            lineDrawer.Clear(pathFindingColorStart);
            lineDrawer.Clear(pathFindingColorEnd);
            lineDrawer.Clear(pathFindingColorPath);

            ShowMessage(pathFinderHelpMessage);

            var start = pathFindingStart;
            var end = pathFindingEnd;

            if (start != null)
            {
                DrawCircle(start.Value, agent.Radius * 2, pathFindingColorStart);
                DrawPlayer(agent, start.Value, pathFindingColorStart);
            }

            if (end != null)
            {
                DrawCircle(end.Value, agent.Radius * 2, pathFindingColorEnd);
                DrawPlayer(agent, end.Value, pathFindingColorEnd);
            }

            if (start != null && end != null)
            {
                var startP = start.Value;
                var endP = end.Value;
                var path = FindPath(agent, in startP, in endP, false);
                DrawPath(path, pathFindingColorPath);
            }
        }

        private void UpdateGameStateGroup()
        {
            if (crowdManager == null)
            {
                return;
            }

            crowdManager.Update(Game.GameTime);

            DrawGroup();
        }
        private void UpdateGameStateGroupAddAgent()
        {
            if (GameExit.JustReleased)
            {
                stateManager.StartState(States.Group);
            }

            crowdManager.Update(Game.GameTime);

            DrawGroup();

            if (!GContac1Point.JustReleased)
            {
                return;
            }

            UpdateGroupAddAgent();
        }
        private void UpdateGroupAddAgent()
        {
            var pRay = GetPickingRay(PickingHullTypes.Perfect);
            if (!this.PickNearest(in pRay, SceneObjectUsages.None, out ScenePickingResult<Triangle> r))
            {
                return;
            }

            ShowMessage($"Adding group agent at {r.PickingResult.Position}!.");

            crowd.TryAddAgent(r.PickingResult.Position, out _);
        }
        private void UpdateGameStateGroupMoveTarget()
        {
            if (GameExit.JustReleased)
            {
                stateManager.StartState(States.Group);
            }

            crowdManager.Update(Game.GameTime);

            DrawGroup();

            if (!GContac1Point.JustReleased)
            {
                return;
            }

            UpdateGroupMoveTarget();
        }
        private void UpdateGroupMoveTarget()
        {
            var pRay = GetPickingRay(PickingHullTypes.Perfect);
            if (!this.PickNearest(in pRay, SceneObjectUsages.None, out ScenePickingResult<Triangle> r))
            {
                return;
            }

            ShowMessage($"Move group target to {r.PickingResult.Position}!.");

            crowd.RequestMove(r.PickingResult.Position);
        }

        private void UpdateGameStateDebug()
        {
            if (GContac1Point.JustReleased)
            {
                UpdateContactInput();
            }
        }

        private void DrawPoint(Vector3 position, float size, Color4 color)
        {
            var cross = Line3D.CreateCross(position, size);
            lineDrawer.AddPrimitives(color, cross);
        }
        private void DrawTriangle(Triangle triangle, Color4 color)
        {
            var tri = Line3D.CreateTriangle(triangle);
            lineDrawer.AddPrimitives(color, tri);
        }
        private void DrawPolygon(Vector3[] points, Color4 color)
        {
            var poly = Line3D.CreatePolygon(points);
            lineDrawer.AddPrimitives(color, poly);
        }
        private void DrawPolygonFill(Vector3[] points, Color4 color)
        {
            var poly = GeometryUtil.CreatePolygon(Topology.TriangleList, points);
            triangleDrawer.AddPrimitives(color, GeometryUtil.ComputeTriangleList(poly.Vertices, poly.Indices));
        }
        private void DrawCircle(Vector3 position, float radius, Color4 color)
        {
            var circle = Line3D.CreateCircle(position, radius, 36);
            lineDrawer.AddPrimitives(color, circle);
        }
        private void DrawPlayer(Player ag, Vector3 position, Color4 color)
        {
            var basePosition = position;
            basePosition.Y += ag.Height * 0.5f;

            var cylinder = Line3D.CreateCylinder(basePosition, ag.Radius, ag.Height, 12);
            lineDrawer.AddPrimitives(color, cylinder);
        }
        private void DrawArea(IAreaMarker area, Color4 color, Color4 strongColor)
        {
            if (area is CylinderAreaMarker cylMarker)
            {
                var gt = GeometryUtil.CreateCylinder(Topology.TriangleList, cylMarker.Center, cylMarker.Radius, cylMarker.MaxH, 12);
                var gl = GeometryUtil.CreateCylinder(Topology.LineList, cylMarker.Center, cylMarker.Radius, cylMarker.MaxH, 12);

                triangleDrawer.AddPrimitives(color, GeometryUtil.ComputeTriangleList(gt.Vertices, gt.Indices));
                lineDrawer.AddPrimitives(strongColor, Line3D.CreateLineList(gl.Vertices));
            }
            else if (area is ConvexAreaMarker cvMarker)
            {
                foreach (var (poly, ccw) in cvMarker.GetPolygons())
                {
                    var gt = GeometryUtil.CreatePolygon(Topology.TriangleList, poly, ccw);
                    var gl = GeometryUtil.CreatePolygon(Topology.LineList, poly, ccw);

                    triangleDrawer.AddPrimitives(color, GeometryUtil.ComputeTriangleList(gt.Vertices, gt.Indices));
                    lineDrawer.AddPrimitives(strongColor, Line3D.CreateLineList(gl.Vertices));
                }
            }
        }
        private void DrawObstacle(ObstacleMarker obs, Color4 color, Color4 strongColor)
        {
            var gt = GeometryUtil.ComputeTriangleList(obs.Obstacle, 12);
            var gl = Line3D.CreateCylinder(obs.Obstacle, 12);

            triangleDrawer.AddPrimitives(color, gt);
            lineDrawer.AddPrimitives(strongColor, gl);
        }
        private void DrawConnection(ConnectionMarker con, Color4 color)
        {
            var dir = Vector3.Normalize(con.From - con.To);

            var gl = Line3D.CreateArc(con.From, con.To, 0.1f, 32);
            var glStart = Line3D.CreateCircle(con.From, con.Radius, 12);
            var glEnd = Line3D.CreateCircle(con.To, con.Radius, 12);
            var glArrow = Line3D.CreateArrow(con.To, -dir, Vector3.Up, 0.25f);
            lineDrawer.AddPrimitives(color, [.. gl, .. glStart, .. glEnd, .. glArrow]);

            if (con.BiDirectional)
            {
                var glArrowB = Line3D.CreateArrow(con.From, dir, Vector3.Up, 0.25f);
                lineDrawer.AddPrimitives(color, [.. glArrowB]);
            }
        }
        private void DrawPath(PathFindingPath path, Color4 color)
        {
            var pathLines = Line3D.CreateLineList(path?.GetPositions() ?? []);
            lineDrawer.AddPrimitives(color, pathLines);
        }
        private void DrawDividedPolys(Color4 color, Color4 srcColor, Color4 div1Color, Color4 div2Color)
        {
            const float delta = 0.05f;

            foreach (var dpoly in Rasterizer.DebugData)
            {
                float h = 0.01f;

                var triPoins = dpoly.Triangle.GetVertices();
                DrawPolygon(triPoins, color);

                foreach (var division in dpoly.Divisions.Where(d => d.SourcePoly.Length >= 3))
                {
                    h += delta;
                    var trn = Vector3.Up * h;

                    Vector3[] sourcePoly = new Vector3[division.SourcePoly.Length];
                    Vector3.Add(division.SourcePoly, in trn, sourcePoly);

                    DrawPolygon(sourcePoly, srcColor);

                    var dividedPolys = Array.FindAll(division.DividedPolys, dp => dp.Length >= 3);
                    for (int p = 0; p < dividedPolys.Length; p++)
                    {
                        var poly = dividedPolys[p];

                        Vector3[] divPoly = new Vector3[poly.Length];
                        Vector3.Add(poly, in trn, divPoly);

                        var col = p % 2 == 0 ? div1Color : div2Color;

                        DrawPolygonFill(divPoly, col);
                    }
                }
            }
        }
        private void DrawGraphNodes(AgentType agent)
        {
            var tmp = debugGeometry;

            var group = LoadResourceGroup.FromTasks(
                () => LoadDebugModel(agent, debugType),
                res =>
                {
                    if (!res.Completed)
                    {
                        return;
                    }

                    if (debugGeometry == null)
                    {
                        return;
                    }

                    debugGeometry.Visible = true;

                    if (tmp == null)
                    {
                        return;
                    }

                    tmp.Active = false;
                    tmp.Visible = false;
                    RemoveComponent(tmp);
                });

            LoadResources(group);
        }
        private void DrawGraphObstaclesAreasAndConnections()
        {
            triangleDrawer.Clear(areaColor);
            lineDrawer.Clear(areaStrongColor);

            foreach (var area in areas)
            {
                DrawArea(area, areaColor, areaStrongColor);
            }

            triangleDrawer.Clear(obsColor);
            lineDrawer.Clear(obsStrongColor);

            foreach (var obs in obstacles)
            {
                DrawObstacle(obs, obsColor, obsStrongColor);
            }

            lineDrawer.Clear(connectionColor);

            foreach (var con in connections)
            {
                DrawConnection(con, connectionColor);
            }
        }
        private void DrawGroup()
        {
            if (crowd == null)
            {
                return;
            }

            ClearGroupData();

            if (crowd.TryGetTarget(out var target))
            {
                DrawPoint(target, 0.25f, groupTargetColor);
            }

            var agPos = crowd.GetPositions();
            foreach (var (_, pos) in agPos)
            {
                DrawPlayer(agent, pos, groupColor);
            }
        }
        private async Task LoadDebugModel(AgentType agent, GraphDebugTypes debug)
        {
            await Task.Delay(100);

            var debugInfoList = GetDebugInfo(agent)?.GetInfo((int)debug, lastPosition)?.GetValues() ?? [];
            if (!debugInfoList.Any())
            {
                return;
            }

            var material = new MaterialPhongContent()
            {
                DiffuseColor = Color.White,
                EmissiveColor = MaterialConstants.EmissiveColor,
                AmbientColor = Color.White,
                SpecularColor = MaterialConstants.SpecularColor,
                Shininess = MaterialConstants.Shininess,
                IsTransparent = true,
            };

            ContentData content = new();

            int i = 0;
            foreach (var di in debugInfoList)
            {
                string matName = $"mat_{i++}";
                content.AddMaterialContent(matName, material);

                var geo = GenerateVertexData(di.Topology, matName, di.Data);
                if (geo != null)
                {
                    content.ImportMaterial(matName, matName, geo);
                }
            }

            var desc = new ModelDescription()
            {
                Content = ContentDescription.FromContentData(content),

                CastShadow = ShadowCastingAlgorihtms.None,
                PathFindingHull = PickingHullTypes.None,
                CullingVolumeType = CullingVolumeTypes.None,
                ColliderType = ColliderTypes.None,
                PickingHull = PickingHullTypes.None,

                BlendMode = BlendModes.Transparent,
                TextureIndex = 0,
                UseAnisotropicFiltering = false,
                Optimize = false,
                DepthEnabled = true,

                StartsVisible = false,
            };

            string id = $"debugGeometry_{DateTime.Now.Ticks}";
            debugGeometry = await AddComponentEffect<Model, ModelDescription>(id, "debugGeometry", desc);
        }
        private static SubMeshContent GenerateVertexData(Topology topology, string materialName, Dictionary<Color4, Vector3[]> data)
        {
            var trn = Matrix4x4.Translation(0f, 0.2f, 0f);

            if (topology == Topology.TriangleList)
            {
                List<VertexData> vertices = [];

                foreach (var color in data.Keys)
                {
                    Vector3[] dverts = [.. data[color]];

                    for (int i = 0; i < dverts.Length; i += 3)
                    {
                        Vector3[] verts = [dverts[i], dverts[i + 1], dverts[i + 2]];
                        Vector3.CalculateNormalLH(verts[0], verts[1], verts[2], out var norm);
                        Vector3.TransformCoordinate(verts, trn, verts);
                        var vData = verts.Select(v => new VertexData() { Color = color, Position = v, Normal = norm });
                        vertices.AddRange([.. vData]);
                    }
                }

                SubMeshContent geo = new(topology, materialName, false, false, Matrix4x4.Identity);
                geo.SetVertices([.. vertices]);
                return geo;
            }
            else if (topology == Topology.LineList)
            {
                List<VertexData> vertices = [];

                foreach (var color in data.Keys)
                {
                    Vector3[] dverts = data[color];

                    for (int i = 0; i < dverts.Length; i += 2)
                    {
                        Vector3[] verts = [dverts[i], dverts[i + 1]];
                        Vector3.TransformCoordinate(verts, trn, verts);
                        var vData = verts.Select(v => new VertexData() { Color = color, Position = v });
                        vertices.AddRange([.. vData]);
                    }
                }

                SubMeshContent geo = new(topology, materialName, false, false, Matrix4x4.Identity);
                geo.SetVertices([.. vertices]);
                return geo;
            }

            return null;
        }

        private void EnqueueGraph()
        {
            mainPanel.Visible = false;

            obstacles.Clear();

            lastElapsedSeconds = null;
            loadState = "Updating navigation graph.";

            enqueueTime = DateTime.Now.TimeOfDay;
            EnqueueNavigationGraphUpdate(NavigationGraphLoaded, NavigationGraphLoading);
        }
        public void NavigationGraphLoaded(bool loaded)
        {
            if (!loaded)
            {
                return;
            }

            if (crowd == null)
            {
                crowd = new((Graph)NavigationGraph, new(agent, 10));
                crowdManager.Add(crowd);
            }

            var mapTime = DateTime.Now.TimeOfDay;
            loadState = null;

            lastElapsedSeconds = (float)(mapTime - enqueueTime).TotalMilliseconds / 1000.0f;

            if (stateManager.GameState == States.Default)
            {
                mainPanel.Visible = true;
            }

            DrawGraphNodes(agent);

            DrawGraphObstaclesAreasAndConnections();

            gameReady = true;
        }
        public void NavigationGraphLoading(float progress)
        {
            loadState = $"Updating navigation graph. {progress:0%}";
        }

        private void SaveNavmeshToFile()
        {
            if (lastElapsedSeconds == null)
            {
                ShowOnGraphLoadingMessage();

                return;
            }

            string fileName = Path.Combine(dialogFolder, graphDefaultFile);

            saveGraphDialog.ShowDialog("Save Graph to file", fileName, graphFilesSearchPattern);
            dialogVisible = true;
        }
        private void LoadNavmeshFromFile()
        {
            if (lastElapsedSeconds == null)
            {
                ShowOnGraphLoadingMessage();

                return;
            }

            if (dialogVisible)
            {
                return;
            }

            loadGraphDialog.ShowDialog("Please select a graph to continue", dialogFolder, graphFilesSearchPattern);
            dialogVisible = true;
        }

        private void ShowMessage(string text, long duration = 5000)
        {
            message.Text = text;
            message.Visible = true;
            uiTweener.FadeOff(message, duration);
        }
        private void ShowOnGraphLoadingMessage()
        {
            ShowMessage("Graph already loading. Please wait for results.");
        }
        private string GetHelpText()
        {
            return @$"Camera: {CamFwd} {CamLeft} {CamBwd} {CamRight} {CamUp} & {CamDown} to move.
Mouse To look (Press {GameWindowedLook} in windowed mode). 
{NmRndPointCircle}: Finds random point around circle (5 units).
{NmRndPoint}: Finds random over navmesh";
        }

        private void StartDefaultState()
        {
            ShowMainPanel();

            Rasterizer.EnableDebug = false;
        }
        private void StartMeshState()
        {
            ShowMeshPanel();
        }
        private void StartAgentState()
        {
            HideAllPanels();

            agentEditor.InitializeAgentParameters(agent);
            agentEditor.Visible = true;
        }
        private void StartNavMeshState()
        {
            HideAllPanels();

            navMeshEditor.InitializeSettings(nmsettings);
            navMeshEditor.Visible = true;
        }
        private void StartGroupState()
        {
            ShowGroupPanel();
        }
        private void StartGroupSettingsState()
        {
            HideAllPanels();

            groupEditor.InitializeSettings(crowdAgentSettings);
            groupEditor.Visible = true;
        }
        private void StartGroupAddAgentsState()
        {
            HideAllPanels();

            ShowMessage($"Press {GContac1Point} to add a new agent to the group, at position.");
        }
        private void StartGroupMoveTargetState()
        {
            HideAllPanels();

            ShowMessage($"Press {GContac1Point} to move the group target position.");
        }
        private void StartRasterizerState()
        {
            HideAllPanels();

            Rasterizer.EnableDebug = true;

            ShowMessage($"Press {GContac1Point} to select a triangle to rasterize.");
        }
        private void StartTilesState()
        {
            HideAllPanels();

            ShowMessage($"Press {GContac1Point} to update a tile. SHIFT {GContac1Point} to remove a tile. CTRL {GContac1Point} to add a tile.");
        }
        private void StartAddObstacleState()
        {
            HideAllPanels();

            ShowMessage($"Press {GContac1Point} to add obstacle. SHIFT {GContac1Point} to remove.");
        }
        private void StartAddAreaState()
        {
            HideAllPanels();

            ShowMessage($"Press {GContac1Point} to add area. SHIFT {GContac1Point} to remove.");
        }
        private void StartAddConnectionState()
        {
            HideAllPanels();

            addConnectionStart = null;

            lineDrawer.Clear(connectionColorStart);
            lineDrawer.Clear(connectionColorEnd);

            ShowMessage(addConnectionStartMessage);
        }
        private void StartPathFindingState()
        {
            HideAllPanels();

            pathFindingStart = null;
            pathFindingEnd = null;

            lineDrawer.Clear(pathFindingColorPath);
            lineDrawer.Clear(pathFindingColorStart);
            lineDrawer.Clear(pathFindingColorEnd);

            ShowMessage(pathFinderStartMessage);
        }
        private void StartDebugState()
        {
            ShowDebugPanel();
        }

        private void ShowMainPanel()
        {
            mainPanel.Visible = true;
            meshPanel.Visible = false;
            groupPanel.Visible = false;
            debugPanel.Visible = false;
        }
        private void ShowMeshPanel()
        {
            mainPanel.Visible = false;
            meshPanel.Visible = true;
            groupPanel.Visible = false;
            debugPanel.Visible = false;
        }
        private void ShowDebugPanel()
        {
            mainPanel.Visible = false;
            meshPanel.Visible = false;
            groupPanel.Visible = false;
            debugPanel.Visible = true;
        }
        private void ShowGroupPanel()
        {
            mainPanel.Visible = false;
            meshPanel.Visible = false;
            groupPanel.Visible = true;
            debugPanel.Visible = false;
        }
        private void HideAllPanels()
        {
            mainPanel.Visible = false;
            meshPanel.Visible = false;
            groupPanel.Visible = false;
            debugPanel.Visible = false;
        }
        private void ClearGroupData()
        {
            lineDrawer.Clear(groupColor);
            lineDrawer.Clear(groupTargetColor);
        }

        public override void GameGraphicsResized()
        {
            base.GameGraphicsResized();
            UpdateLayout();
        }
        private void UpdateLayout()
        {
            title.SetPosition(Vector2.Zero);
            debug.SetPosition(new Vector2(0, title.Top + title.Height + 3));
            help.SetPosition(new Vector2(0, debug.Top + (debug.Height + 3) * 5));
            panel.Width = Game.Form.RenderWidth;
            panel.Height = debug.Top + debug.Height + 3;
            message.Width = Game.Form.RenderWidth;
            message.Anchor = Anchors.BottomRight;

            float cellH = MathF.Min(35, Game.Form.RenderHeight * 0.05f);
            float cellW = MathF.Min(180, Game.Form.RenderWidth * 0.1f);

            mainPanel.Height = cellH + mainPanel.Padding.Top;
            mainPanel.Width = cellW * mainPanel.GetGridLayout().Columns;
            mainPanel.Top = panel.Top + panel.Height;
            mainPanel.Anchor = Anchors.Right;

            meshPanel.Height = cellH * meshPanel.GetGridLayout().Rows;
            meshPanel.Width = cellW + meshPanel.Padding.Left;
            meshPanel.Top = panel.Top + panel.Height;
            meshPanel.Anchor = Anchors.Right;

            groupPanel.Height = cellH * groupPanel.GetGridLayout().Rows;
            groupPanel.Width = cellW + groupPanel.Padding.Left;
            groupPanel.Top = panel.Top + panel.Height;
            groupPanel.Anchor = Anchors.Right;

            debugPanel.Height = cellH * debugPanel.GetGridLayout().Rows;
            debugPanel.Width = cellW + debugPanel.Padding.Left;
            debugPanel.Top = panel.Top + panel.Height;
            debugPanel.Anchor = Anchors.Right;

            agentEditor.Width = 250;
            agentEditor.Position = new Vector2(15, panel.Height + 2);
            agentEditor.UpdateLayout();

            navMeshEditor.Width = 350;
            navMeshEditor.Position = new Vector2(15, panel.Height + 2);
            navMeshEditor.UpdateLayout();

            groupEditor.Width = 250;
            groupEditor.Position = new Vector2(15, panel.Height + 2);
            groupEditor.UpdateLayout();
        }
    }
}
