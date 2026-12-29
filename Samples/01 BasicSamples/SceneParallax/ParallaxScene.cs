using Engine;
using Engine.BuiltIn.Components.Sprites;
using Engine.BuiltIn.UI;
using Engine.Mathematics;
using Engine.UI;
using System;
using System.Threading.Tasks;

namespace BasicSamples.SceneParallax
{
    /// <summary>
    /// Parallax sample scene
    /// </summary>
    /// <remarks>
    /// Draws tiled cartoon mountain layers scrolling at different speeds, using a single instanced draw call,
    /// with a running character animated from a sprite sheet.
    /// Layer art: "Bevouliin Free Mountain Game Background" by bevouliin.com, CC0 license,
    /// from https://opengameart.org/content/bevouliin-free-mountain-game-background
    /// Character art: "Running and Jumping Boy Sprite Sheets" by bevouliin.com, CC0 license,
    /// from https://opengameart.org/content/running-and-jumping-boy-sprite-sheets
    /// </remarks>
    class ParallaxScene : Scene
    {
        private const string ResourceFolder = "SceneParallax/Resources";
        //The layer images are 3072x1536
        private const float ImageWidth = 3072f;
        private const float ImageHeight = 1536f;
        private const float ScrollSpeed = 60f;
        private const float KeyScrollSpeed = 240f;
        //The runner frames are cropped to the art bounding box, padded to even dimensions and 2 transparent rows added below (466x792)
        private const float RunnerFrameWidth = 466f;
        private const float RunnerFrameHeight = 792f;
        private const int RunnerFrameCount = 6;
        private const float RunnerFrameRate = 10f;
        //The ground strip starts at row 1328 of 1536 (0.8646); sink the feet slightly to avoid a seam
        private const float GroundLineFactor = 0.866f;

        private UITextArea windowText = null;
        private UITextArea statusText = null;
        private UITextArea creditText = null;

        private Sprite helpPanel = null;
        private UITextArea help = null;

        private Parallax parallax = null;
        private Sprite runner = null;

        private float scrollOffset = 0f;
        private float runAnimTime = 0f;

        private bool gameReady = false;

        public ParallaxScene(Game game) : base(game)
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
                    InitializeParallax,
                    InitializeRunner,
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

            //Foot of the screen credit for the art sources
            var smallFont10 = FontDescription.FromFamily("Arial", 10);
            creditText = await AddComponentUI<UITextArea, UITextAreaDescription>("Credit", "Credit", new UITextAreaDescription { Font = smallFont10, TextForeColor = Color.Gray, MaxTextLength = 256 });
            creditText.Text = "Art by bevouliin.com (CC0): mountains - opengameart.org/content/bevouliin-free-mountain-game-background, runner - opengameart.org/content/running-and-jumping-boy-sprite-sheets";

            var spDesc = SpriteDescription.Default(new Color4(0, 0, 0, 0.9f));
            helpPanel = await AddComponentUI<Sprite, SpriteDescription>("HelpPanel", "Help panel", spDesc, LayerUI - 1);
            helpPanel.Visible = false;

            help = await AddComponentUI<UITextArea, UITextAreaDescription>("Help", "Help", new UITextAreaDescription { Font = defaultFont11, TextForeColor = Color.Yellow, MaxTextLength = 256 });
            help.Visible = false;

            Color d = Color.Gray;
            Color h = Color.White;
            help.Text = $"{d}Each layer is a tiled texture scrolling at a different speed.{Environment.NewLine}" +
                $"{d}The whole scene is drawn using a single instanced draw call.{Environment.NewLine}" +
                $"{d}The runner cycles {h}6{d} animation frames.{Environment.NewLine}" +
                $"{d}Scroll the layers using {h}Left{d}/{h}Right{d}.{Environment.NewLine}" +
                $"{d}Return to the menu using {h}Escape{d}.{Environment.NewLine}" +
                $"{d}Art by bevouliin.com, CC0.{Environment.NewLine}";
        }
        private async Task InitializeParallax()
        {
            //Scale the layers to the screen height, keeping the image aspect
            float scale = Game.Form.RenderHeight / ImageHeight;
            var tileSize = new Vector2(ImageWidth * scale, Game.Form.RenderHeight);

            //Layers are ordered from far to near and move at different speeds
            var parallaxDesc = ParallaxDescription.Default([
                new ParallaxLayerDescription { Texture = "sky.png", Factor = new Vector2(0.1f, 0f), TileSize = tileSize },
                new ParallaxLayerDescription { Texture = "mountain.png", Factor = new Vector2(0.4f, 0f), TileSize = tileSize },
                new ParallaxLayerDescription { Texture = "ground.png", Factor = new Vector2(0.8f, 0f), TileSize = tileSize },
                //Trees sit on the ground line, so they scroll with the ground layer (factor 0.8)
                new ParallaxLayerDescription { Texture = "trees.png", Factor = new Vector2(0.8f, 0f), TileSize = tileSize },
            ]);
            parallaxDesc.ContentPath = ResourceFolder;

            parallax = await AddComponent<Parallax, ParallaxDescription>("Parallax", "Parallax", parallaxDesc);
        }
        private async Task InitializeRunner()
        {
            //The character runs in place while the parallax layers scroll behind it
            float charHeight = Game.Form.RenderHeight * 0.24f;
            float charWidth = charHeight * RunnerFrameWidth / RunnerFrameHeight;

            var spDesc = SpriteDescription.Default();
            spDesc.Textures = ["run_1.png", "run_2.png", "run_3.png", "run_4.png", "run_5.png", "run_6.png"];
            spDesc.ContentPath = ResourceFolder;
            spDesc.BaseColor = Color4.White;
            spDesc.Width = charWidth;
            spDesc.Height = charHeight;
            //Inset the UVs half a texel so bilinear filtering stays inside the frame
            spDesc.UVMap = new Vector4(
                0.5f / RunnerFrameWidth, 0.5f / RunnerFrameHeight,
                1f - 0.5f / RunnerFrameWidth, 1f - 0.5f / RunnerFrameHeight);

            //Below the help panel (LayerUI - 1) and above the parallax layers
            runner = await AddComponentUI<Sprite, SpriteDescription>("Runner", "Runner", spDesc, LayerUI - 2);

            float groundTop = Game.Form.RenderHeight * GroundLineFactor;
            runner.SetPosition(Game.Form.RenderWidth * 0.22f, groundTop - charHeight);
        }
        private void InitializeComponentsCompleted(LoadResourcesResult res)
        {
            if (!res.Completed)
            {
                res.ThrowExceptions();
            }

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

            float deltaTime = gameTime.ElapsedSeconds;

            if (Game.Input.KeyPressed(Keys.Left))
            {
                scrollOffset += KeyScrollSpeed * deltaTime;
            }

            if (Game.Input.KeyPressed(Keys.Right))
            {
                scrollOffset -= KeyScrollSpeed * deltaTime;
            }

            parallax.Reference = new Vector2(gameTime.TotalSeconds * ScrollSpeed + scrollOffset, 0f);

            //Cycle the runner animation frames
            runAnimTime += deltaTime;
            runner.TextureIndex = (uint)((int)(runAnimTime * RunnerFrameRate) % RunnerFrameCount);

            statusText.Text = $"Parallax layers: {parallax.LayerCount}. Tiles: {parallax.Count}. Draw calls: 1. Offset: {scrollOffset:F0}. Press F1 for Help.";
            windowText.Text = Game.Form.Text;
            UpdateInfoLayout();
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

            creditText.SetPosition(new Vector2(5, Game.Form.RenderHeight - creditText.Height - 3));

            //Place the help panel below the status line so it doesn't overlap the info text
            float helpX = 10f;
            float helpY = statusText.Top + statusText.Height + 8f;
            help.SetPosition(helpX, helpY);
            float pad = 8f;
            helpPanel.Width = help.Width + pad * 2f;
            helpPanel.Height = help.Height + pad * 2f;
            helpPanel.SetPosition(helpX - pad, helpY - pad);
        }
    }
}