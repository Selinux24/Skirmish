using Engine;
using Engine.BuiltIn.Components.Models;
using Engine.BuiltIn.UI;
using Engine.Content;
using Engine.Mathematics;
using Engine.Tween;
using Engine.UI;
using Engine.UI.Tween;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace BasicSamples.SceneStart
{
    class StartScene : Scene
    {
        private SoundEffectsManager soundEffectsManager;
        private UIControlTweener uiTweener;

        private Model backGround = null;
        private UITextArea title = null;

        private readonly List<UIButton> sceneButtons = [];
        private readonly List<(char Key, Type SceneType)> sceneButtonsChars = [];
        private UIPanel buttonPanel = null;

        private readonly string titleFonts = "Showcard Gothic, Verdana, Consolas";
        private readonly string buttonFonts = "Verdana, Consolas";
        private readonly Color3 sceneButtonColor = Color3.AdjustSaturation(Color.CornflowerBlue, 1.5f);
        private readonly Color3 exitButtonColor = Color3.AdjustSaturation(Color.Orange, 1.5f);

        private bool sceneReady = false;

        public StartScene(Game game) : base(game)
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
                    InitializeTweener,
                    InitializeCursor,
                    InitializeBackground,
                    InitializeTitle,
                    InitializeButtonPanel,
                    InitializeMusic,
                ],
                InitializeComponentsCompleted);

            LoadResources(group);
        }
        private async Task InitializeTweener()
        {
            await AddComponent(new Tweener(this, "Tweener", "Tweener"), SceneObjectUsages.None, 0);

            uiTweener = this.AddUIControlTweener();
        }
        private async Task InitializeCursor()
        {
            var cursorDesc = UICursorDescription.Default("Common/pointer.png", 48, 48, false, new Vector2(-14f, -7f));

            await AddComponentCursor<UICursor, UICursorDescription>("Cursor", "Cursor", cursorDesc);
        }
        private async Task InitializeBackground()
        {
            var backGroundDesc = new ModelDescription()
            {
                StartsVisible = false,
                Content = ContentDescription.FromFile("SceneStart", "SkyPlane.json"),
            };

            backGround = await AddComponent<Model, ModelDescription>("Background", "Background", backGroundDesc);
        }
        private async Task InitializeTitle()
        {
            var titleFont = FontDescription.FromFamily(titleFonts, 72, FontMapStyles.Bold, true);

            var titleDesc = UITextAreaDescription.Default(titleFont);
            titleDesc.StartsVisible = false;
            titleDesc.TextForeColor = Color.Gold;
            titleDesc.TextShadowColor = new(Color.LightYellow, 0.25f);
            titleDesc.TextShadowDelta = new Vector2(4, 4);
            titleDesc.TextHorizontalAlign = TextHorizontalAlign.Center;
            titleDesc.TextVerticalAlign = TextVerticalAlign.Middle;

            title = await AddComponentUI<UITextArea, UITextAreaDescription>("Title", "Title", titleDesc);
            title.GrowControlWithText = false;
        }
        private async Task InitializeButtonPanel()
        {
            const int cols = 4;

            buttonPanel = await AddComponentUI<UIPanel, UIPanelDescription>("ButtonPanel", "ButtonPanel", UIPanelDescription.Default(Color.Transparent));
            buttonPanel.SetGridLayout(GridLayout.FixedColumns(cols));
            buttonPanel.Spacing = 40;
            buttonPanel.EventsEnabled = true;

            var buttonsFont = FontDescription.FromFamily(buttonFonts, 20, FontMapStyles.Bold, true);

            var startButtonDesc = UIButtonDescription.DefaultTwoStateButton(buttonsFont, "common/buttons.png", new Vector4(44, 30, 556, 136) / 600f, new Vector4(44, 30, 556, 136) / 600f);
            startButtonDesc.ColorReleased = new(sceneButtonColor, 0.8f);
            startButtonDesc.ColorPressed = new(sceneButtonColor * 1.2f, 0.9f);
            startButtonDesc.TextHorizontalAlign = TextHorizontalAlign.Center;
            startButtonDesc.TextVerticalAlign = TextVerticalAlign.Middle;
            startButtonDesc.StartsVisible = false;

            await CreateButton("ButtonSpriteBatches", startButtonDesc, "Sprite Batches", 'B', typeof(SceneSpritesBatch.SpriteBatchScene), SceneButtonClick<SceneSpritesBatch.SpriteBatchScene>);
            await CreateButton("ButtonCascadedShadows", startButtonDesc, "Cascaded", 'C', typeof(SceneCascadedShadows.CascadedShadowsScene), SceneButtonClick<SceneCascadedShadows.CascadedShadowsScene>);
            await CreateButton("ButtonLights", startButtonDesc, "Lights", 'L', typeof(SceneLighting.LightingScene), SceneButtonClick<SceneLighting.LightingScene>);
            await CreateButton("ButtonMaterials", startButtonDesc, "Materials", 'M', typeof(SceneMaterials.MaterialsScene), SceneButtonClick<SceneMaterials.MaterialsScene>);
            await CreateButton("ButtonNormalMap", startButtonDesc, "Normal Maps", 'N', typeof(SceneNormalMap.NormalMapScene), SceneButtonClick<SceneNormalMap.NormalMapScene>);
            await CreateButton("ButtonParallax", startButtonDesc, "Parallax", 'x', typeof(SceneParallax.ParallaxScene), SceneButtonClick<SceneParallax.ParallaxScene>);
            await CreateButton("ButtonParticles", startButtonDesc, "Particles", 'P', typeof(SceneParticles.ParticlesScene), SceneButtonClick<SceneParticles.ParticlesScene>);
            await CreateButton("ButtonStencilPass", startButtonDesc, "Stencil Pass", 'S', typeof(SceneStencilPass.StencilPassScene), SceneButtonClick<SceneStencilPass.StencilPassScene>);
            await CreateButton("ButtonTest", startButtonDesc, "Test Scene", 'T', typeof(SceneTest.TestScene), SceneButtonClick<SceneTest.TestScene>);
            await CreateButton("ButtonUI", startButtonDesc, "User Interface", 'U', typeof(SceneUI.UIScene), SceneButtonClick<SceneUI.UIScene>);
            await CreateButton("ButtonWater", startButtonDesc, "Water", 'W', typeof(SceneWater.WaterScene), SceneButtonClick<SceneWater.WaterScene>);

            var exitButtonDesc = UIButtonDescription.DefaultTwoStateButton(buttonsFont, "common/buttons.png", new Vector4(44, 30, 556, 136) / 600f, new Vector4(44, 30, 556, 136) / 600f);
            exitButtonDesc.ColorReleased = new(exitButtonColor, 0.8f);
            exitButtonDesc.ColorPressed = new(exitButtonColor * 1.2f, 0.9f);
            exitButtonDesc.TextHorizontalAlign = TextHorizontalAlign.Center;
            exitButtonDesc.TextVerticalAlign = TextVerticalAlign.Middle;
            exitButtonDesc.StartsVisible = false;

            await CreateButton("ButtonExit", exitButtonDesc, "Exit", 'E', null, ExitButtonClick);
            buttonPanel.AddChildren([.. sceneButtons]);
        }
        private async Task<UIButton> CreateButton(string name, UIButtonDescription desc, string title, char keyChar, Type sceneType, MouseEventHandler onClick)
        {
            var button = await CreateComponent<UIButton, UIButtonDescription>(name, name, desc);
            button.Caption.SetTextWithKeyChar(title, keyChar, Color.Gold, Color.Red);

            button.MouseClick += onClick;
            button.MouseEnter += SceneButtonMouseEnter;
            button.MouseLeave += SceneButtonMouseLeave;

            sceneButtons.Add(button);

            if (sceneType != null)
            {
                sceneButtonsChars.Add((keyChar, sceneType));
            }

            return button;
        }
        private async Task InitializeMusic()
        {
            soundEffectsManager = await AddComponent<SoundEffectsManager>("audioManager", "audioManager");
            soundEffectsManager.InitializeAudio("SceneStart");
        }
        private void InitializeComponentsCompleted(LoadResourcesResult res)
        {
            if (!res.Completed)
            {
                res.ThrowExceptions();
            }

            Lights.KeyLight.Direction = Vector3.ForwardLH;

            soundEffectsManager.Start(1f);
            soundEffectsManager.Play();

            backGround.Manipulator.SetScaling(1.5f, 1.25f, 1.5f);

            Color shadow = new(0f, 0f, 0f, 0.5f);
            title.Text = $"{Color.Red}|{shadow}B{Color.Cyan}a{Color.Red}s{Color.Cyan}i{Color.Red}c {Color.Green}S{Color.Orange}a{Color.Green}m{Color.Orange}p{Color.Green}l{Color.Orange}e{Color.Green}s";

            // Only show the components once every resource has loaded correctly
            sceneReady = true;
            backGround.Visible = true;
            title.Visible = true;
            UpdateLayout();
        }

        public override void Update(IGameTime gameTime)
        {
            base.Update(gameTime);

            UpdateCamera();
            UpdateInput();
        }
        private void UpdateCamera()
        {
            float xmouse = ((Game.Input.MouseX / (float)Game.Form.RenderWidth) - 0.5f) * 2f;
            float ymouse = ((Game.Input.MouseY / (float)Game.Form.RenderHeight) - 0.5f) * 2f;

            float d = 0.25f;
            float vx = 0.5f;
            float vy = 0.25f;

            Vector3 position = Vector3.Zero;
            position.X = +((xmouse * d) + (0.2f * MathF.Cos(vx * Game.GameTime.TotalSeconds)));
            position.Y = -((ymouse * d) + (0.1f * MathF.Sin(vy * Game.GameTime.TotalSeconds)));

            Camera.SetPosition(0, 0, -5f);
            Camera.LookTo(position);
        }
        private void UpdateInput()
        {
            if (Game.Input.KeyJustReleased(Keys.E) || Game.Input.KeyJustReleased(Keys.Escape))
            {
                Game.Exit();
                return;
            }

            foreach (var (Key, SceneType) in sceneButtonsChars)
            {
                if (Game.Input.KeyJustReleased(Key))
                {
                    Game.SetScene(SceneType);
                    return;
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
            var rect = Game.Form.RenderRectangle;
            rect.Top = 0;
            rect.Height /= 2;
            title.SetRectangle(rect);
            title.Anchor = Anchors.HorizontalCenter;

            int h = 8;
            int hv = h - 1;
            int rows = buttonPanel.Rows;

            buttonPanel.Width = Game.Form.RenderWidth * 0.9f;
            buttonPanel.Height = 85 * rows;
            buttonPanel.Anchor = Anchors.HorizontalCenter;
            buttonPanel.Top = Game.Form.RenderHeight / h * hv - buttonPanel.Height;

            // Resizes during loading must not reveal the buttons before loading completes
            if (sceneReady)
            {
                sceneButtons.ForEach(button => button.Visible = true);
            }
        }

        private void SceneButtonMouseEnter(IUIControl sender, MouseEventArgs e)
        {
            sender.PivotAnchor = PivotAnchors.Center;
            uiTweener.ScaleInScaleOut(sender, 1.0f, 1.10f, 250);
        }
        private void SceneButtonMouseLeave(IUIControl sender, MouseEventArgs e)
        {
            uiTweener.ClearTween(sender);
            uiTweener.TweenScale(sender, sender.Scale, 1.0f, 500, ScaleFuncs.Linear);
        }
        private void SceneButtonClick<T>(IUIControl sender, MouseEventArgs e) where T : Scene
        {
            if (!sceneReady)
            {
                return;
            }

            if (!e.Buttons.HasFlag(MouseButtons.Left))
            {
                return;
            }

            Game.SetScene<T>();
        }
        private void ExitButtonClick(IUIControl sender, MouseEventArgs e)
        {
            if (!sceneReady)
            {
                return;
            }

            if (!e.Buttons.HasFlag(MouseButtons.Left))
            {
                return;
            }

            Game.Exit();
        }
    }
}
