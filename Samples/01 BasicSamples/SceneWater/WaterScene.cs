using Engine;
using Engine.BuiltIn.Components.Flares;
using Engine.BuiltIn.Components.Geometry;
using Engine.BuiltIn.Components.Ground;
using Engine.BuiltIn.Components.Skies;
using Engine.BuiltIn.Components.Water;
using Engine.BuiltIn.Format;
using Engine.BuiltIn.UI;
using Engine.Mathematics;
using Engine.Tween;
using Engine.UI;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace BasicSamples.SceneWater
{
    /// <summary>
    /// Water scene test
    /// </summary>
    public class WaterScene : Scene
    {
        private const string resourceFlare = "Common/lensFlare/";
        private const string resourceGlowString = "lfGlow.png";
        private const string resourceFlare1String = "lfFlare1.png";
        private const string resourceFlare2String = "lfFlare2.png";
        private const string resourceFlare3String = "lfFlare3.png";
        private const string resourceSand = "Common/floors/sand/";

        private const float fogStart = 150f;
        private const float fogRange = 200f;

        private const int mapSize = 256;
        private const float terrainSize = 1000f;
        private const float terrainHeight = 20;

        /// <summary>
        /// Days per second moved by the arrow keys when scrubbing the sun
        /// </summary>
        private const float sunScrubSpeed = 0.05f;

        private static readonly string helpTextString =
            "Press F1 to close this help." + Environment.NewLine +
            "Space: pause or resume the sun." + Environment.NewLine +
            "Left arrow: move the sun backward." + Environment.NewLine +
            "Right arrow: move the sun forward." + Environment.NewLine +
            "W/A/S/D: move the camera. Mouse: rotate the camera." + Environment.NewLine +
            "F: toggle fog. Esc: back to the start scene.";

        private bool gameReady = false;

        private UITextArea timeText;
        private UITextArea helpText;
        private Sprite helpPanel;

        public WaterScene(Game game)
            : base(game)
        {
#if DEBUG
            Game.VisibleMouse = false;
            Game.LockMouse = false;
#else
            Game.VisibleMouse = false;
            Game.LockMouse = true;
#endif

            Camera.NearPlaneDistance = 0.1f;
            Camera.FarPlaneDistance = 500;
            Camera.Goto(80, 10, 100f);
            Camera.LookTo(0, 0, 0);
        }

        public override void Initialize()
        {
            base.Initialize();

            Lights.BaseFogColor = Color.White;

            Renderer.PostProcessingObjectsEffects.AddBloomLow();

            GameEnvironment.TimeOfDay.BeginAnimation(5, 00, 00, 10f);

            InitializeComponents();
        }

        private void InitializeComponents()
        {
            var group = LoadResourceGroup.FromTasks(
            [
                InitializeLensFlare,
                InitializeSky,
                InitializeWater,
                InitializeSeaBottom,
                InitializeObelisks,
                InitializeUI,
            ],
            (res) =>
            {
                res.ThrowExceptions();

                gameReady = true;
            });

            LoadResources(group);
        }
        private async Task InitializeLensFlare()
        {
            var lfDesc = new LensFlareDescription()
            {
                ContentPath = resourceFlare,
                GlowTexture = resourceGlowString,
                Flares =
                [
                    new (-0.7f, 4.7f, new( 50, 100,  25), resourceFlare3String),
                    new (-0.5f, 2.7f, new( 50,  25,  50), resourceFlare1String),
                    new (-0.3f, 1.7f, new(200,  50,  50), resourceFlare2String),
                    new ( 0.1f, 1.6f, new( 25,  25,  25), resourceFlare3String),
                    new ( 0.3f, 1.7f, new(100, 255, 200), resourceFlare1String),
                    new ( 0.6f, 1.9f, new( 50, 100,  50), resourceFlare2String),
                    new ( 0.7f, 2.4f, new( 50, 200, 200), resourceFlare2String),
                    new ( 1.2f, 3.0f, new(100,  50,  50), resourceFlare1String),
                    new ( 1.5f, 4.5f, new( 50, 100,  50), resourceFlare1String),
                    new ( 2.0f, 6.4f, new( 25,  50, 100), resourceFlare3String),
                ]
            };

            await AddComponentEffect<LensFlare, LensFlareDescription>("Flares", "Flares", lfDesc);
        }
        private async Task InitializeSky()
        {
            var desc = new SkyScatteringDescription()
            {
                Resolution = SkyScatteringResolutions.High
            };

            await AddComponentSky<SkyScattering, SkyScatteringDescription>("Sky", "Sky", desc);
        }
        private async Task InitializeWater()
        {
            var desc = WaterDescription.CreateOcean(terrainSize, 0f);
            // The water component applies/restores the underwater effects automatically when the camera dives
            desc.UnderwaterEnabled = true;

            await AddComponentEffect<Water, WaterDescription>("Water", "Water", desc);
        }
        private async Task InitializeSeaBottom()
        {
            // Generates a random terrain using perlin noise
            var nmDesc = new NoiseMapDescriptor
            {
                MapWidth = mapSize,
                MapHeight = mapSize,
                Scale = 0.5f,
                Lacunarity = 2f,
                Persistance = 0.5f,
                Octaves = 4,
                Offset = Vector2.One,
                Seed = 150,
            };
            var noiseMap = NoiseMap.CreateNoiseMap(nmDesc);

            var heightCurve = new Curve();
            heightCurve.Keys.Add(0, 0);
            heightCurve.Keys.Add(0.4f, 0f);
            heightCurve.Keys.Add(1f, 1f);

            const float cellSize = terrainSize / mapSize;

            var textures = new HeightmapTexturesDescription
            {
                ContentPath = resourceSand,
                TexturesLR = ["Diffuse.jpg"],
                NormalMaps = ["Normal.jpg"],
                Scale = 0.0333f,
            };
            var groundDesc = SceneryDescription.FromHeightmap(noiseMap, cellSize, terrainHeight, heightCurve, textures, 2);
            groundDesc.Heightmap.UseFalloff = true;
            groundDesc.Heightmap.Transform = Matrix4x4.Translation(0, -terrainHeight * 0.99f, 0);

            await AddComponentGround<Scenery, SceneryDescription>("SeaBottom", "Sea Bottom", groundDesc);
        }
        private async Task InitializeObelisks()
        {
            // Two procedural stone obelisks (truncated prisms) resting on the sea floor, tilted 45°
            // from vertical (toward +X) and emerging above the water plane.
            const float baseHalfWidth = 2.4f;
            const float topHalfWidth = 1.0f;
            const float baseY = -terrainHeight * 0.99f;
            // The axial length is extended by 1/cos(tilt) so the tip keeps the same world height
            // as the vertical obelisk (base + 28); a strict 28-length tilt would leave the tip
            // exactly at the water plane (28*cos45 ≈ 19.8 = |baseY|) with nothing above water
            const float tilt = MathF.PI / 4f;
            float height = 28f / MathF.Cos(tilt);

            var vertices = new List<VertexPositionNormalColor>();
            AppendObelisk(vertices, new Vector3(-18f, baseY, -12f), baseHalfWidth, topHalfWidth, height, tilt);
            AppendObelisk(vertices, new Vector3(16f, baseY, 14f), baseHalfWidth, topHalfWidth, height, tilt);

            var desc = new GeometryDrawerDescription<VertexPositionNormalColor>
            {
                Vertices = [.. vertices],
                Topology = Topology.TriangleList,
                TintColor = Color4.White,
            };

            await AddComponentGround<GeometryDrawer<VertexPositionNormalColor>, GeometryDrawerDescription<VertexPositionNormalColor>>(
                "Obelisks", "Obelisks", desc);
        }
        /// <summary>
        /// Appends a truncated-prism obelisk (base on the floor, tip emerging) as per-face VertexPositionNormalColor triangles.
        /// The shaft is tilted <paramref name="tiltRad"/> from vertical toward +X, rotating about the base center.
        /// </summary>
        private static void AppendObelisk(
            List<VertexPositionNormalColor> vertices,
            Vector3 baseCenter,
            float baseHalfWidth,
            float topHalfWidth,
            float height,
            float tiltRad)
        {
            var stone = new Color4(0.70f, 0.66f, 0.60f, 1f);

            // Local (x, y, z) with y = axial distance from the base; the Y axis is rotated toward
            // +X by tiltRad (proper rotation, det +1, so the winding is preserved)
            float cosT = MathF.Cos(tiltRad);
            float sinT = MathF.Sin(tiltRad);

            Vector3 ToWorld(Vector3 local) => new(
                baseCenter.X + (local.X * cosT) + (local.Y * sinT),
                baseCenter.Y - (local.X * sinT) + (local.Y * cosT),
                baseCenter.Z + local.Z);

            var b0 = ToWorld(new Vector3(-baseHalfWidth, 0f, -baseHalfWidth));
            var b1 = ToWorld(new Vector3(baseHalfWidth, 0f, -baseHalfWidth));
            var b2 = ToWorld(new Vector3(baseHalfWidth, 0f, baseHalfWidth));
            var b3 = ToWorld(new Vector3(-baseHalfWidth, 0f, baseHalfWidth));

            var t0 = ToWorld(new Vector3(-topHalfWidth, height, -topHalfWidth));
            var t1 = ToWorld(new Vector3(topHalfWidth, height, -topHalfWidth));
            var t2 = ToWorld(new Vector3(topHalfWidth, height, topHalfWidth));
            var t3 = ToWorld(new Vector3(-topHalfWidth, height, topHalfWidth));

            var centroid = (b0 + b1 + b2 + b3 + t0 + t1 + t2 + t3) * (1f / 8f);

            void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                var normal = Vector3.Normalize(Vector3.Cross(b - a, c - a));
                var faceCenter = (a + b + c + d) * 0.25f;
                if (Vector3.Dot(normal, faceCenter - centroid) < 0f)
                {
                    normal = -normal;
                }

                vertices.Add(new VertexPositionNormalColor { Position = a, Normal = normal, Color = stone });
                vertices.Add(new VertexPositionNormalColor { Position = b, Normal = normal, Color = stone });
                vertices.Add(new VertexPositionNormalColor { Position = c, Normal = normal, Color = stone });
                vertices.Add(new VertexPositionNormalColor { Position = a, Normal = normal, Color = stone });
                vertices.Add(new VertexPositionNormalColor { Position = c, Normal = normal, Color = stone });
                vertices.Add(new VertexPositionNormalColor { Position = d, Normal = normal, Color = stone });
            }

            AddQuad(b0, b1, b2, b3); // bottom (buried in the sea floor)
            AddQuad(t0, t1, t2, t3); // top
            AddQuad(b0, b1, t1, t0); // side -Z
            AddQuad(b1, b2, t2, t1); // side +X
            AddQuad(b2, b3, t3, t2); // side +Z
            AddQuad(b3, b0, t0, t3); // side -X
        }
        private async Task InitializeUI()
        {
            var font = FontDescription.FromFamily("Arial", 12);

            timeText = await AddComponentUI<UITextArea, UITextAreaDescription>("TimeOfDay", "Time of day", new UITextAreaDescription
            {
                Font = font,
                TextForeColor = Color.White,
                TextShadowColor = Color.Black,
                MaxTextLength = 128,
            });
            timeText.SetPosition(8, 8);

            helpText = await AddComponentUI<UITextArea, UITextAreaDescription>("Help", "Help", new UITextAreaDescription
            {
                Font = font,
                TextForeColor = Color.Yellow,
                TextShadowColor = Color.Black,
                MaxTextLength = 512,
                Text = helpTextString,
                StartsVisible = false,
            });

            helpPanel = await AddComponentUI<Sprite, SpriteDescription>("HelpPanel", "Help panel", SpriteDescription.Default(new Color4(0, 0, 0, 0.66f)), LayerUI - 1);
            helpPanel.Visible = false;
        }

        public override void Update(IGameTime gameTime)
        {
            base.Update(gameTime);

            if (Game.Input.KeyJustReleased(Keys.Escape))
            {
                Game.SetScene<SceneStart.StartScene>();
            }

            if (!gameReady)
            {
                return;
            }

            if (Game.Input.KeyJustReleased(Keys.F))
            {
                ToggleFog();
            }

            UpdateSunInput(gameTime);
            UpdateSunText();

            UpdateCamera(gameTime);
        }
        private void UpdateSunInput(IGameTime gameTime)
        {
            if (Game.Input.KeyJustReleased(Keys.F1))
            {
                bool helpVisible = !helpText.Visible;

                helpText.Visible = helpVisible;
                helpPanel.Visible = helpVisible;
            }

            if (Game.Input.KeyJustReleased(Keys.Space))
            {
                if (GameEnvironment.TimeOfDay.Paused)
                {
                    GameEnvironment.TimeOfDay.Resume();
                }
                else
                {
                    GameEnvironment.TimeOfDay.Pause();
                }
            }

            float scrubDays = sunScrubSpeed * gameTime.ElapsedSeconds;

            if (Game.Input.KeyPressed(Keys.Left))
            {
                GameEnvironment.TimeOfDay.OffsetTimeOfDay(TimeSpan.FromDays(-scrubDays));
            }

            if (Game.Input.KeyPressed(Keys.Right))
            {
                GameEnvironment.TimeOfDay.OffsetTimeOfDay(TimeSpan.FromDays(scrubDays));
            }

            helpText.SetPosition(8, Game.Form.RenderHeight - helpText.Height - 12);
            helpPanel.SetPosition(0, Game.Form.RenderHeight - helpText.Height - 20);
            helpPanel.Width = Game.Form.RenderWidth;
            helpPanel.Height = helpText.Height + 28;
        }
        private void UpdateSunText()
        {
            var timeOfDay = GameEnvironment.TimeOfDay;
            string paused = timeOfDay.Paused ? " (paused)" : string.Empty;

            timeText.Text = $"Time: {timeOfDay.HourOfDay:hh\\:mm\\:ss}{paused}";
        }

        private void UpdateCamera(IGameTime gameTime)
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

            float gradient = (-Vector3.Dot(Lights.KeyLight.Direction, Camera.Direction) + 1f) * 0.5f;
            gradient = MathF.Min(0.5f, gradient);
            Renderer.PostProcessingObjectsEffects.BloomForce = ScaleFuncs.CubicEaseIn(gradient);
        }

        private void ToggleFog()
        {
            Lights.FogStart = MathUtils.IsZero(Lights.FogStart) ? fogStart : 0f;
            Lights.FogRange = MathUtils.IsZero(Lights.FogRange) ? fogRange : 0f;
        }
    }
}
