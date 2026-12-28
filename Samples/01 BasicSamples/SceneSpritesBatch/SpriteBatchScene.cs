using Engine;
using Engine.BuiltIn.Components.Sprites;
using Engine.BuiltIn.UI;
using Engine.Mathematics;
using Engine.UI;
using System;
using System.Threading.Tasks;

namespace BasicSamples.SceneSpritesBatch
{
    class SpriteBatchScene : Scene
    {
        private const string ResourceFolder = "SceneTest/Particles";
        private readonly string[] ResourceTextures = ["fire.png", "smoke.png", "floor.png"];

        private const int GridSide = 8;
        private const int BatchCapacity = GridSide * GridSide;
        private const int ColorStripCount = 16;
        private const float SpriteFill = 0.85f;

        private static readonly Color4[] SpriteColors =
        [
            new Color4(1f, 0.85f, 0.35f, 1f),
            new Color4(0.45f, 0.9f, 0.5f, 1f),
            new Color4(0.45f, 0.75f, 1f, 1f),
            new Color4(1f, 0.5f, 0.45f, 1f),
        ];

        private UITextArea windowText = null;
        private UITextArea statusText = null;

        private Sprite helpPanel = null;
        private UITextArea help = null;

        private SpriteBatch batch = null;
        private SpriteBatch colorBatch = null;

        private float cellSize = 1f;
        private float spriteSize = 1f;
        private float gridLeft = 0f;
        private float gridTop = 0f;

        private float colorStripSize = 1f;
        private float colorStripLeft = 0f;
        private float colorStripTop = 0f;

        private bool gameReady = false;

        public SpriteBatchScene(Game game) : base(game)
        {
            Game.VisibleMouse = false;
            Game.LockMouse = false;

            GameEnvironment.Background = Color.Black;
        }

        public override void Initialize()
        {
            base.Initialize();

            InitializeComponents();
        }

        private void InitializeComponents()
        {
            var group = LoadResourceGroup.FromTasks(
                [
                    InitializeTexts,
                    InitializeBatch,
                    InitializeColorBatch,
                ],
                InitializeComponentsCompleted);

            LoadResources(group);
        }
        private async Task InitializeTexts()
        {
            var defaultFont11 = FontDescription.FromFamily("Arial", 11);

            //In windowed mode the window title is already visible, so the scene draws it only in fullscreen
            windowText = await AddComponentUI<UITextArea, UITextAreaDescription>("WindowTitle", "Window title", new UITextAreaDescription { Font = defaultFont11, TextForeColor = Color.Gold, MaxTextLength = 256 });
            statusText = await AddComponentUI<UITextArea, UITextAreaDescription>("Status", "Status", new UITextAreaDescription { Font = defaultFont11, TextForeColor = Color.Yellow, MaxTextLength = 256 });

            windowText.Text = Game.Form.Text;
            statusText.Text = "";

            var spDesc = SpriteDescription.Default(new Color4(0, 0, 0, 0.66f));
            helpPanel = await AddComponentUI<Sprite, SpriteDescription>("HelpPanel", "Help panel", spDesc, LayerUI - 1);
            helpPanel.Visible = false;

            help = await AddComponentUI<UITextArea, UITextAreaDescription>("Help", "Help", new UITextAreaDescription { Font = defaultFont11, TextForeColor = Color.Yellow, MaxTextLength = 256 });
            help.Visible = false;

            Color d = Color.Gray;
            Color h = Color.White;
            help.Text = $"{d}Every sprite of the grid is drawn using a single instanced draw call.{Environment.NewLine}" +
                $"{d}The color strip is drawn by a second batch without textures.{Environment.NewLine}" +
                $"{d}Reset the sprites using {h}R{d}.{Environment.NewLine}" +
                $"{d}Clear the batches using {h}C{d}.{Environment.NewLine}" +
                $"{d}Return to the menu using {h}Escape{d}.";
        }
        private async Task InitializeBatch()
        {
            var batchDesc = SpriteBatchDescription.Default(ResourceTextures, BatchCapacity);
            batchDesc.ContentPath = ResourceFolder;

            batch = await AddComponent<SpriteBatch, SpriteBatchDescription>("Batch", "Batch", batchDesc);

            ResetGrid();
        }
        private async Task InitializeColorBatch()
        {
            //A batch without textures draws colored sprites only
            var colorDesc = SpriteBatchDescription.Default(ColorStripCount);

            colorBatch = await AddComponent<SpriteBatch, SpriteBatchDescription>("ColorBatch", "Color batch", colorDesc);

            ResetColorStrip();
        }
        private void InitializeComponentsCompleted(LoadResourcesResult res)
        {
            if (!res.Completed)
            {
                res.ThrowExceptions();
            }

            UpdateLayout();

            gameReady = true;
        }

        public override void Update(IGameTime gameTime)
        {
            base.Update(gameTime);

            if (Game.Input.KeyJustReleased(Keys.Escape))
            {
                Game.SetScene<SceneStart.StartScene>();
            }

            if (Game.Input.KeyJustReleased(Keys.F1))
            {
                bool helpVisible = !helpPanel.Visible;

                help.Visible = helpVisible;
                helpPanel.Visible = helpVisible;
            }

            if (!gameReady)
            {
                return;
            }

            if (Game.Input.KeyJustReleased(Keys.R))
            {
                ResetGrid();
                ResetColorStrip();
            }

            if (Game.Input.KeyJustReleased(Keys.C))
            {
                batch.Clear();
                colorBatch.Clear();
            }

            UpdateBatch(Game.GameTime.TotalSeconds);
            UpdateColorStrip(Game.GameTime.TotalSeconds);

            int drawCalls = (batch.Count > 0 && batch.BuffersReady ? 1 : 0) + (colorBatch.Count > 0 && colorBatch.BuffersReady ? 1 : 0);
            statusText.Text = $"Sprites: {batch.Count} of {batch.Capacity}. Texture slices: {ResourceTextures.Length}. Color sprites: {colorBatch.Count}. Draw calls: {drawCalls}. Press F1 for Help.";
            windowText.Text = Game.Form.Text;
            UpdateInfoLayout();
        }
        private void UpdateBatch(float timeSeconds)
        {
            if (batch.Count == 0)
            {
                return;
            }

            float wobble = cellSize * 0.1f;

            for (int i = 0; i < batch.Count; i++)
            {
                float phase = i * 0.35f;
                float pulse = SpriteFill * (0.85f + 0.15f * MathF.Sin(timeSeconds * 2f + phase));
                float size = cellSize * pulse;

                batch.SetRotation(i, timeSeconds * (0.4f + 0.1f * (i % 4)) + i * 0.1f);
                batch.SetSize(i, new Vector2(size, size));
                batch.SetPosition(i, new Vector2(
                    gridLeft + (i % GridSide) * cellSize + wobble * MathF.Sin(timeSeconds * 1.3f + phase),
                    gridTop + (i / GridSide) * cellSize + wobble * MathF.Cos(timeSeconds * 1.1f + phase)));
            }
        }
        /// <summary>
        /// Animates the color strip sprites
        /// </summary>
        private void UpdateColorStrip(float timeSeconds)
        {
            if (colorBatch.Count == 0)
            {
                return;
            }

            for (int i = 0; i < colorBatch.Count; i++)
            {
                float phase = i * 0.4f;
                float pulse = 0.7f + 0.3f * MathF.Sin(timeSeconds * 2.5f + phase);
                float size = colorStripSize * pulse;
                float pad = (colorStripSize - size) * 0.5f;

                colorBatch.SetRotation(i, timeSeconds * 0.6f + i * 0.2f);
                colorBatch.SetSize(i, new Vector2(size, size));
                colorBatch.SetPosition(i, new Vector2(colorStripLeft + i * colorStripSize + pad, colorStripTop + pad));
            }
        }
        /// <summary>
        /// Fills the color batch with the color strip
        /// </summary>
        private void ResetColorStrip()
        {
            colorBatch.Clear();

            for (int i = 0; i < ColorStripCount; i++)
            {
                float size = colorStripSize * 0.7f;
                float pad = (colorStripSize - size) * 0.5f;

                colorBatch.Add(
                    new Vector2(colorStripLeft + i * colorStripSize + pad, colorStripTop + pad),
                    new Vector2(size, size),
                    0,
                    HueColor((float)i / ColorStripCount));
            }
        }
        /// <summary>
        /// Gets a fully saturated color for the hue parameter, from 0 to 1
        /// </summary>
        private static Color4 HueColor(float hue)
        {
            float phase = hue * 6f;

            float r = Math.Clamp(MathF.Abs(phase - 3f) - 1f, 0f, 1f);
            float g = Math.Clamp(2f - MathF.Abs(phase - 2f), 0f, 1f);
            float b = Math.Clamp(2f - MathF.Abs(phase - 4f), 0f, 1f);

            return new Color4(r, g, b, 1f);
        }
        /// <summary>
        /// Fills the batch with the sprite grid
        /// </summary>
        private void ResetGrid()
        {
            batch.Clear();

            for (int y = 0; y < GridSide; y++)
            {
                for (int x = 0; x < GridSide; x++)
                {
                    float pad = (cellSize - spriteSize) * 0.5f;

                    batch.Add(
                        new Vector2(gridLeft + x * cellSize + pad, gridTop + y * cellSize + pad),
                        new Vector2(spriteSize, spriteSize),
                        (uint)((x + y) % ResourceTextures.Length),
                        SpriteColors[(x + y * 2) % SpriteColors.Length]);
                }
            }
        }

        public override void GameGraphicsResized()
        {
            base.GameGraphicsResized();

            UpdateLayout();
        }
        private void UpdateLayout()
        {
            float minSide = Math.Min(Game.Form.RenderWidth, Game.Form.RenderHeight);
            cellSize = minSide * 0.7f / GridSide;
            spriteSize = cellSize * SpriteFill;
            gridLeft = (Game.Form.RenderWidth - cellSize * GridSide) * 0.5f;
            gridTop = (Game.Form.RenderHeight - cellSize * GridSide) * 0.5f;

            colorStripSize = cellSize * 0.5f;
            colorStripLeft = (Game.Form.RenderWidth - colorStripSize * ColorStripCount) * 0.5f;
            colorStripTop = gridTop - colorStripSize * 1.6f;

            UpdateInfoLayout();

            help.SetPosition(5, Game.Form.RenderHeight - help.Height - 10);
            helpPanel.SetPosition(0, Game.Form.RenderHeight - help.Height - 15);
            helpPanel.Width = Game.Form.RenderWidth;
            helpPanel.Height = help.Height + 15;
        }
        /// <summary>
        /// Positions the information lines
        /// </summary>
        /// <remarks>
        /// The window title is hidden in windowed mode, where the window already shows it
        /// </remarks>
        private void UpdateInfoLayout()
        {
            bool windowTitleVisible = Game.Form.IsFullscreen;

            windowText.Visible = windowTitleVisible;
            windowText.SetPosition(Vector2.Zero);

            statusText.SetPosition(new Vector2(5, windowTitleVisible ? windowText.Top + windowText.Height + 3 : 0));
        }
    }
}