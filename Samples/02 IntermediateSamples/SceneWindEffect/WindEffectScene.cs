using Engine;
using Engine.BuiltIn.Components.Foliage;
using Engine.BuiltIn.Components.Geometry;
using Engine.BuiltIn.Components.Ground;
using Engine.BuiltIn.UI;
using Engine.Common;
using Engine.Mathematics;
using Engine.UI;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace IntermediateSamples.SceneWindEffect
{
    /// <summary>
    /// Perlin noise terrain scene populated with foliage, used to tune the wind effect
    /// </summary>
    public class WindEffectScene : Scene
    {
        private const uint noiseMapSize = 257;
        private const float noiseScale = 20f;
        private const int noiseOctaves = 5;
        private const int noiseSeed = 1337;

        private const float cellSize = 2f;
        private const float maximumHeight = 20f;
        private const float terrainSize = cellSize * (noiseMapSize - 1);

        private const string resourceGroundString = "Common/Foliage/";
        private const string resourceGroundDiffuseFile = "dirt002.dds";
        private const string resourceGroundNormalFile = "normal001.dds";
        private const string resourceFoliageString = "Common/Foliage/";
        private const string resourceFoliageDiffuse1File = "grass_v0.dds";
        private const string resourceFoliageDiffuse2File = "grass_d0.dds";
        private const string resourceFoliageNormal2File = "grass_n0.dds";
        private const string resourceFoliageDiffuse3File = "grass_p0.png";

        private const float grassStartRadius = 5f;
        private const float grassEndRadius = 340f;
        private const float grassNodeSize = 64f;
        private const float plantingSize = terrainSize * 0.5f - 20f;

        private const float maxWindStrength = 15f;
        private const float windRotationSpeed = 1.5f;
        private const float windStrengthSpeed = 2f;
        //Wind arrow floats just above the tallest grass blades (3-5 units)
        private const float windArrowHeight = 7f;

        private const float cameraGroundMargin = 1.5f;

        private const string noHelpText = "Press F1 for help.";
        private const string helpText = @"
F1        - Hide this help.
Left/Right- Rotate the wind direction.
+/-       - Wind strength up/down.
P         - Toggle the wind parameters panel.
WASD,Space,C - Move camera. Right mouse button to rotate.
ESC       - Back to start scene.";

        private float[,] heightData = null;
        private Foliage grass = null;
        private GeometryColorDrawer<Triangle> windArrow = null;

        private readonly Color4 windArrowColor = new(Color.Yellow, 1f);

        private float windAngle = 0.7853982f;
        private float windStrength = 4f;

        private UITextArea title = null;
        private UITextArea wind = null;
        private UITextArea help = null;
        private Sprite backPanel = null;
        private WindEditor windEditor = null;
        private readonly WindParameters windParams = new()
        {
            // Wide gust wave preset: still grass outside the band, full sway inside it.
            GustDepth = 1f,
            GustWaveLength = 0.015f,
            GustSpeed = 0.3f,
        };

        private bool showHelp = false;

        private bool uiReady = false;
        private bool gameReady = false;

        public WindEffectScene(Game game) : base(game)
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
            var defaultFont18 = FontDescription.FromFamily("Consolas", 18);
            var defaultFont15 = FontDescription.FromFamily("Consolas", 15);

            title = await AddComponentUI<UITextArea, UITextAreaDescription>("Title", "Title", new UITextAreaDescription { Font = defaultFont18, TextForeColor = Color.White });
            wind = await AddComponentUI<UITextArea, UITextAreaDescription>("Wind", "Wind", new UITextAreaDescription { Font = defaultFont15, TextForeColor = Color.Yellow, MaxTextLength = 256 });
            help = await AddComponentUI<UITextArea, UITextAreaDescription>("Help", "Help", new UITextAreaDescription { Font = defaultFont15, TextForeColor = Color.Orange, MaxTextLength = 256 });

            title.Text = "Wind Effect";
            wind.Text = "";
            help.Text = "";

            backPanel = await AddComponentUI<Sprite, SpriteDescription>("Backpanel", "Backpanel", SpriteDescription.Default(new Color4(0, 0, 0, 0.75f)), LayerUI - 1);

            windEditor = new WindEditor(this);
            await windEditor.Initialize(defaultFont15, windParams, windAngle * (180f / MathF.PI), windStrength, SetWindAngleDegrees, SetWindStrength);

            uiReady = true;
        }
        private void InitializeUICompleted(LoadResourcesResult res)
        {
            if (!res.Completed)
            {
                res.ThrowExceptions();
            }

            UpdateLayout();

            InitializeComponents();
        }

        private void InitializeComponents()
        {
            //Terrain must be registered before the grass is added: foliage planting is one-shot,
            //so seeding before the ground picking quadtree exists would leave a permanent empty patch
            var group = LoadResourceGroup.FromTasks(
                async () =>
                {
                    await InitializeTerrain();
                    await InitializeGrass();
                    await InitializeWindArrow();
                },
                InitializeComponentsCompleted);

            LoadResources(group);
        }
        private async Task InitializeTerrain()
        {
            NoiseMap noiseMap = await Task.Run(() => NoiseMap.CreateNoiseMap(new NoiseMapDescriptor
            {
                MapWidth = noiseMapSize,
                MapHeight = noiseMapSize,
                Scale = noiseScale,
                Octaves = noiseOctaves,
                Persistance = 0.5f,
                Lacunarity = 2f,
                Seed = noiseSeed,
            }));

            heightData = noiseMap.Map;

            var heightCurve = new Curve();
            heightCurve.Keys.Add(new CurveKey(0f, 0f));
            heightCurve.Keys.Add(new CurveKey(1f, 1f));

            var textures = new HeightmapTexturesDescription()
            {
                ContentPath = resourceGroundString.TrimEnd('/'),
                TexturesLR = [resourceGroundDiffuseFile],
                NormalMaps = [resourceGroundNormalFile],
                //UVs span [0,1] over the whole terrain and are divided by this scale,
                //so 0.02 yields ~50 tiles over the 512-unit terrain (~10 units per tile)
                Scale = 0.02f,
            };

            var desc = SceneryDescription.FromHeightmap(noiseMap, cellSize, maximumHeight, heightCurve, textures);
            var terrain = await AddComponentGround<Scenery, SceneryDescription>("Terrain", "Terrain", desc);
        }
        private async Task InitializeGrass()
        {
            var vDesc = new FoliageDescription()
            {
                ContentPath = resourceFoliageString,
                PlantingArea = new(new(-plantingSize, -maximumHeight, -plantingSize), new(plantingSize, maximumHeight * 2f, plantingSize)),
                BlendMode = BlendModes.Opaque,
                ColliderType = ColliderTypes.None,
                PathFindingHull = PickingHullTypes.None,
                PickingHull = PickingHullTypes.None,
                CullingVolumeType = CullingVolumeTypes.None,
                CastShadow = ShadowCastingAlgorihtms.None,
                NodeSize = grassNodeSize,

                ChannelRed = new FoliageDescription.Channel()
                {
                    Seed = 1,
                    Instances = GroundGardenerPatchInstances.Default,
                    StartRadius = grassStartRadius,
                    EndRadius = grassEndRadius,
                    WindEffect = 0.5f,
                    WindStiffness = 0.6f,
                    MinSize = new(3f, 3f),
                    MaxSize = new(5f, 5f),
                    Density = 0.5f,
                    VegetationTextures = [resourceFoliageDiffuse1File],
                    Enabled = true,
                },
                ChannelGreen = new FoliageDescription.Channel()
                {
                    Seed = 2,
                    Instances = GroundGardenerPatchInstances.Default,
                    StartRadius = grassStartRadius,
                    EndRadius = grassEndRadius,
                    WindEffect = 0.75f,
                    WindStiffness = 0.3f,
                    MinSize = new(3f, 3f),
                    MaxSize = new(5f, 5f),
                    Density = 0.5f,
                    VegetationTextures = [resourceFoliageDiffuse2File],
                    VegetationNormalMaps = [resourceFoliageNormal2File],
                    Enabled = true,
                },
                ChannelBlue = new FoliageDescription.Channel()
                {
                    Seed = 3,
                    Instances = GroundGardenerPatchInstances.Default,
                    StartRadius = grassStartRadius,
                    EndRadius = grassEndRadius,
                    WindEffect = 1f,
                    WindStiffness = 0f,
                    MinSize = new(3f, 3f),
                    MaxSize = new(5f, 5f),
                    Density = 0.5f,
                    VegetationTextures = [resourceFoliageDiffuse3File],
                    Enabled = true,
                },
            };
            grass = await AddComponentEffect<Foliage, FoliageDescription>("Grass", "Grass", vDesc);
            grass.Visible = true;
        }
        private async Task InitializeWindArrow()
        {
            var desc = new GeometryColorDrawerDescription<Triangle>()
            {
                Count = 64,
                //The description defaults to DepthEnabled=false, which would let the terrain
                //and grass drawn afterwards overwrite the arrow
                DepthEnabled = true,
            };
            windArrow = await AddComponent<GeometryColorDrawer<Triangle>, GeometryColorDrawerDescription<Triangle>>("WindArrow", "Wind arrow", desc);
        }
        private void InitializeComponentsCompleted(LoadResourcesResult res)
        {
            if (!res.Completed)
            {
                res.ThrowExceptions();
            }

            InitializeEnvironment();

            gameReady = true;
        }

        private void InitializeEnvironment()
        {
            Lights.KeyLight.CastShadow = true;
            Lights.KeyLight.Direction = Vector3.Normalize(new Vector3(-0.1f, -1, 1));
            Lights.KeyLight.Enabled = true;
            Lights.BackLight.Enabled = false;
            Lights.FillLight.Enabled = false;
            Lights.HemisphericLigth = new SceneLightHemispheric("Ambient", Color.Gray, Color.White, true);

            Camera.NearPlaneDistance = 0.1f;
            Camera.FarPlaneDistance = 1000;
            Camera.Goto(0, 40f, -terrainSize * 0.3f);
            Camera.LookTo(0, maximumHeight * 0.5f, 0);
            Camera.MovementDelta = 40f;
            Camera.SlowMovementDelta = 10f;
        }

        public override void Update(IGameTime gameTime)
        {
            base.Update(gameTime);

            if (Game.Input.KeyJustReleased(Keys.Escape))
            {
                Game.SetScene<SceneStart.StartScene>();
            }

            if (!uiReady)
            {
                return;
            }

            if (Game.Input.KeyJustReleased(Keys.F1))
            {
                showHelp = !showHelp;
            }

            if (Game.Input.KeyJustReleased(Keys.P))
            {
                windEditor.Visible = !windEditor.Visible;
            }

            if (!gameReady)
            {
                return;
            }

            UpdateInputCamera(gameTime);
            UpdateWind(gameTime);
            UpdateHelp();
        }
        private void UpdateInputCamera(IGameTime gameTime)
        {
            var camera = Camera;
            var input = Game.Input;
            bool slow = input.ShiftPressed;

            if (input.MouseButtonPressed(MouseButtons.Right))
            {
                camera.RotateMouse(
                    gameTime,
                    input.MouseXDelta,
                    input.MouseYDelta);
            }

            if (input.KeyPressed(Keys.A))
            {
                camera.MoveLeft(gameTime, slow);
            }

            if (input.KeyPressed(Keys.D))
            {
                camera.MoveRight(gameTime, slow);
            }

            if (input.KeyPressed(Keys.W))
            {
                camera.MoveForward(gameTime, slow);
            }

            if (input.KeyPressed(Keys.S))
            {
                camera.MoveBackward(gameTime, slow);
            }

            if (input.KeyPressed(Keys.Space))
            {
                camera.MoveUp(gameTime, slow);
            }

            if (input.KeyPressed(Keys.C))
            {
                camera.MoveDown(gameTime, slow);
            }

            float minY = SampleTerrainHeight(camera.Position.X, camera.Position.Z) + cameraGroundMargin;
            if (camera.Position.Y < minY)
            {
                camera.Goto(camera.Position.X, minY, camera.Position.Z);
            }
        }
        /// <summary>
        /// Bilinearly samples the terrain height at a world position
        /// </summary>
        private float SampleTerrainHeight(float x, float z)
        {
            //HeightMap.BuildVertex maps the first map dimension to X and the second to Z
            float fx = (x + terrainSize * 0.5f) / cellSize;
            float fz = (z + terrainSize * 0.5f) / cellSize;

            int ix = Math.Clamp((int)MathF.Floor(fx), 0, (int)noiseMapSize - 2);
            int iz = Math.Clamp((int)MathF.Floor(fz), 0, (int)noiseMapSize - 2);

            float tx = Math.Clamp(fx - ix, 0f, 1f);
            float tz = Math.Clamp(fz - iz, 0f, 1f);

            float h00 = heightData[ix, iz];
            float h10 = heightData[ix + 1, iz];
            float h01 = heightData[ix, iz + 1];
            float h11 = heightData[ix + 1, iz + 1];

            float lerpX0 = h00 + (h10 - h00) * tx;
            float lerpX1 = h01 + (h11 - h01) * tx;
            float h = lerpX0 + (lerpX1 - lerpX0) * tz;

            return h * maximumHeight;
        }
        private void UpdateWind(IGameTime gameTime)
        {
            float delta = gameTime.ElapsedSeconds;

            if (Game.Input.KeyPressed(Keys.Left))
            {
                windAngle -= delta * windRotationSpeed;
            }

            if (Game.Input.KeyPressed(Keys.Right))
            {
                windAngle += delta * windRotationSpeed;
            }

            if (Game.Input.KeyPressed(Keys.Add))
            {
                windStrength += delta * windStrengthSpeed;
            }

            if (Game.Input.KeyPressed(Keys.Subtract))
            {
                windStrength -= delta * windStrengthSpeed;
            }

            windAngle %= MathUtils.TwoPi;
            if (windAngle < 0f)
            {
                windAngle += MathUtils.TwoPi;
            }

            windStrength = Math.Clamp(windStrength, 0f, maxWindStrength);

            var direction = new Vector3(MathF.Cos(windAngle), 0f, MathF.Sin(windAngle));

            float degrees = windAngle * (180f / MathF.PI);

            GameEnvironment.WindDirection = direction;
            GameEnvironment.WindStrength = windStrength;
            GameEnvironment.WindShape = windParams;

            windEditor.SyncBase(degrees, windStrength);

            UpdateWindArrow(direction);

            wind.Text = $"Wind direction: {degrees:F0} degrees. Wind strength: {windStrength:F2}.";
        }
        /// <summary>
        /// Updates the 3D arrow, fixed above the terrain center, pointing downwind, matching the direction the grass is pushed
        /// </summary>
        private void UpdateWindArrow(Vector3 sourceDirection)
        {
            if (windArrow == null || !windArrow.BuffersReady)
            {
                return;
            }

            var origin = new Vector3(0f, SampleTerrainHeight(0f, 0f) + windArrowHeight, 0f);
            windArrow.SetPrimitives(windArrowColor, CreateWindArrow(origin, -sourceDirection));
        }
        /// <summary>
        /// Builds a 3D arrow (GeometryUtil cylinder shaft plus cone head) pointing along the given direction
        /// </summary>
        private static List<Triangle> CreateWindArrow(Vector3 origin, Vector3 direction)
        {
            const int slices = 8;
            const float shaftLength = 8f;
            const float shaftRadius = 0.35f;
            const float headLength = 3f;
            const float headRadius = 1.2f;

            var axis = Vector3.Normalize(direction);

            //Shaft: cylinder from origin to origin + axis * shaftLength
            var shaftGeometry = GeometryUtil.CreateCylinder(Topology.TriangleList, origin, origin + axis * shaftLength, shaftRadius, slices);
            var tris = new List<Triangle>(GeometryUtil.ComputeTriangleList(shaftGeometry));

            //Head: cone with the apex at the tip and the base placed at the shaft end.
            //The cone is built along -Y with the apex at the origin, so CreateWorld with
            //forward=UnitY and up=axis maps local +Y onto axis and the apex onto the tip
            var tip = origin + axis * (shaftLength + headLength);
            var coneGeometry = GeometryUtil.CreateConeBaseRadius(Topology.TriangleList, headRadius, headLength, slices);
            var coneTransform = Matrix4x4.CreateWorld(tip, Vector3.UnitY, axis);

            tris.AddRange(Triangle.Transform(GeometryUtil.ComputeTriangleList(coneGeometry), coneTransform));

            return tris;
        }
        private void SetWindAngleDegrees(float degrees)
        {
            windAngle = degrees * (MathF.PI / 180f);
        }
        private void SetWindStrength(float strength)
        {
            windStrength = Math.Clamp(strength, 0f, maxWindStrength);
        }
        private void UpdateHelp()
        {
            help.Text = showHelp ? helpText : noHelpText;

            UpdateLayout();
        }

        public override void GameGraphicsResized()
        {
            base.GameGraphicsResized();

            UpdateLayout();
        }
        private void UpdateLayout()
        {
            if (!uiReady)
            {
                return;
            }

            title.SetPosition(Vector2.Zero);
            wind.SetPosition(new Vector2(5, title.AbsoluteRectangle.Bottom + 3));
            help.SetPosition(new Vector2(5, wind.AbsoluteRectangle.Bottom + 3));

            backPanel.Width = Game.Form.RenderWidth;
            backPanel.Height = help.AbsoluteRectangle.Top + 3 + (help.Height + 3);

            var editorPosition = windEditor.Position;
            editorPosition.Y = backPanel.Height;
            windEditor.Position = editorPosition;
            windEditor.UpdateLayout();
        }
    }
}