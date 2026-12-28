using Engine;
using Engine.BuiltIn.Components.Models;
using Engine.BuiltIn.UI;
using Engine.Common;
using Engine.Content;
using Engine.Mathematics;
using Engine.UI;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace IntermediateSamples.SceneDrawOrder
{
    class DrawOrderScene : Scene
    {
        private const float BoxSize = 2f;
        private const int MinLayer = 0;
        private const int MaxLayer = LayerUI - 1;

        private Sprite panel = null;
        private UITextArea title = null;
        private UITextArea runtimeText = null;
        private UITextArea info = null;

        private Sprite helpPanel = null;
        private UITextArea help = null;

        private Model[] boxes = null;
        private int selectedIndex = 0;

        private bool gameReady = false;

        public DrawOrderScene(Game game) : base(game)
        {
#if DEBUG
            Game.VisibleMouse = false;
            Game.LockMouse = false;
#else
            Game.VisibleMouse = false;
            Game.LockMouse = true;
#endif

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
                    InitializeGround,
                    InitializeBoxes,
                ],
                InitializeComponentsCompleted);

            LoadResources(group);
        }
        private async Task InitializeTexts()
        {
            var defaultFont18 = FontDescription.FromFamily("Arial", 18);
            var defaultFont11 = FontDescription.FromFamily("Arial", 11);

            title = await AddComponentUI<UITextArea, UITextAreaDescription>("Title", "Title", new UITextAreaDescription { Font = defaultFont18, TextForeColor = Color.White });
            runtimeText = await AddComponentUI<UITextArea, UITextAreaDescription>("RuntimeText", "RuntimeText", new UITextAreaDescription { Font = defaultFont11, TextForeColor = Color.Yellow, MaxTextLength = 256 });
            info = await AddComponentUI<UITextArea, UITextAreaDescription>("Information", "Information", new UITextAreaDescription { Font = defaultFont11, TextForeColor = Color.Yellow, MaxTextLength = 256 });

            title.Text = "Draw order by layer";
            runtimeText.Text = "";
            info.Text = "Press F1 for Help.";

            var spDesc = SpriteDescription.Default(new Color4(0, 0, 0, 0.66f));
            panel = await AddComponentUI<Sprite, SpriteDescription>("Panel", "Panel", spDesc, LayerUI - 1);

            help = await AddComponentUI<UITextArea, UITextAreaDescription>("Help", "Help", new UITextAreaDescription { Font = defaultFont11, TextForeColor = Color.Yellow, MaxTextLength = 1024 });
            help.Visible = false;
            helpPanel = await AddComponentUI<Sprite, SpriteDescription>("HelpPanel", "Help panel", spDesc, LayerUI - 1);
            helpPanel.Visible = false;

            Color d = Color.Gray;
            Color h = Color.White;
            help.Text = $"{d}Camera: {h}W{d}-{h}A{d}-{h}S{d}-{h}D{d}.{Environment.NewLine}" +
                $"{d}Select a box using {h}1{d} to {h}5{d} ({h}Red{d}, {h}Green{d}, {h}Blue{d}, {h}Yellow{d} and the opaque one).{Environment.NewLine}" +
                $"{d}Change the selected box layer using {h}Left{d} and {h}Right{d} arrows.{Environment.NewLine}" +
                $"{d}Lower layers are drawn first: opaques, then transparents.";
        }
        private async Task InitializeGround()
        {
            var geo = GeometryUtil.CreatePlane(30f, 0f, Vector3.Up);

            var mat = MaterialBlinnPhongContent.Default;
            mat.DiffuseColor = new Color4(0.5f, 0.5f, 0.55f, 1f);

            var desc = new ModelDescription()
            {
                Content = ContentDescription.FromContentData(geo, mat),
            };

            var ground = await AddComponent<Model, ModelDescription>("Ground", "Ground", desc);
            ground.Manipulator.SetPosition(Vector3.Zero);
        }
        private async Task InitializeBoxes()
        {
            boxes = new Model[5];

            //Four translucent boxes, each one on a different layer
            var translucent = new (string Name, Color4 Color, int ProcessingLayer)[]
            {
                ("Red", new Color4(0.9f, 0.15f, 0.15f, 0.5f), 10),
                ("Green", new Color4(0.15f, 0.85f, 0.15f, 0.5f), 20),
                ("Blue", new Color4(0.2f, 0.4f, 0.95f, 0.5f), 30),
                ("Yellow", new Color4(0.95f, 0.85f, 0.15f, 0.5f), 40),
            };

            for (int i = 0; i < translucent.Length; i++)
            {
                boxes[i] = await AddBox(translucent[i].Name, translucent[i].Color, translucent[i].ProcessingLayer, BlendModes.Alpha, (i - 1.5f) * BoxSize);
            }

            //One opaque box in the middle of the cluster
            boxes[4] = await AddBox("Opaque", new Color4(0.6f, 0.6f, 0.62f, 1f), Scene.LayerDefault, BlendModes.Opaque, 0f);
        }
        private async Task<Model> AddBox(string name, Color4 color, int layer, BlendModes blendMode, float x)
        {
            var geo = GeometryUtil.CreateBox(Topology.TriangleList, Vector3.Zero, BoxSize, BoxSize, BoxSize);

            var mat = MaterialBlinnPhongContent.Default;
            mat.DiffuseColor = color;
            mat.IsTransparent = blendMode.HasFlag(BlendModes.Alpha);

            var desc = new ModelDescription()
            {
                BlendMode = blendMode,
                Content = ContentDescription.FromContentData(geo, mat),
            };

            var box = await AddComponent<Model, ModelDescription>(name, name, desc, SceneObjectUsages.None, layer);

            box.Manipulator.SetPosition(new Vector3(x, BoxSize, 0f));

            return box;
        }
        private void InitializeComponentsCompleted(LoadResourcesResult res)
        {
            if (!res.Completed)
            {
                res.ThrowExceptions();
            }

            UpdateLayout();

            Camera.Goto(new Vector3(0f, 4f, -11f));
            Camera.LookTo(new Vector3(0f, BoxSize, 0f));
            Camera.FarPlaneDistance = 100;

            //Lighting setup: bright hemispheric ambient (the default up=0.1 is too dark) + key light with shadows
            Lights.KeyLight.Direction = Vector3.Normalize(new Vector3(-0.1f, -1f, 1f));
            Lights.BackLight.Enabled = false;
            Lights.FillLight.Enabled = false;
            Lights.HemisphericLigth = new SceneLightHemispheric("Ambient", Color.Gray, Color.White, true);

            gameReady = true;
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

            UpdateCamera(gameTime);

            UpdateSelection();

            UpdateSelectedLayer();

            if (Game.Input.KeyJustReleased(Keys.F1))
            {
                bool helpVisible = !helpPanel.Visible;

                help.Visible = helpVisible;
                helpPanel.Visible = helpVisible;
            }

            UpdateRuntimeText();
        }
        private void UpdateCamera(IGameTime gameTime)
        {
#if DEBUG
            if (Game.Input.MouseButtonPressed(MouseButtons.Right))
            {
                Camera.RotateMouse(
                    Game.GameTime,
                    Game.Input.MouseXDelta,
                    Game.Input.MouseYDelta);
            }
#else
            Camera.RotateMouse(
                Game.GameTime,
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
                var fwd = new Vector3(Camera.Forward.X, 0, Camera.Forward.Z);
                fwd.Normalize();
                Camera.Move(gameTime, fwd, Game.Input.ShiftPressed);
            }

            if (Game.Input.KeyPressed(Keys.S))
            {
                var bwd = new Vector3(Camera.Backward.X, 0, Camera.Backward.Z);
                bwd.Normalize();
                Camera.Move(gameTime, bwd, Game.Input.ShiftPressed);
            }
        }
        private void UpdateSelection()
        {
            if (Game.Input.KeyJustReleased(Keys.D1))
            {
                selectedIndex = 0;
            }

            if (Game.Input.KeyJustReleased(Keys.D2))
            {
                selectedIndex = 1;
            }

            if (Game.Input.KeyJustReleased(Keys.D3))
            {
                selectedIndex = 2;
            }

            if (Game.Input.KeyJustReleased(Keys.D4))
            {
                selectedIndex = 3;
            }

            if (Game.Input.KeyJustReleased(Keys.D5))
            {
                selectedIndex = 4;
            }
        }
        private void UpdateSelectedLayer()
        {
            var selected = boxes[selectedIndex];

            if (Game.Input.KeyJustReleased(Keys.Left))
            {
                selected.ProcessingLayer = Math.Max(MinLayer, selected.ProcessingLayer - 1);
            }

            if (Game.Input.KeyJustReleased(Keys.Right))
            {
                selected.ProcessingLayer = Math.Min(MaxLayer, selected.ProcessingLayer + 1);
            }
        }
        private void UpdateRuntimeText()
        {
            var order = new List<Model>(boxes);
            order.Sort((b1, b2) => b1.ProcessingLayer.CompareTo(b2.ProcessingLayer));

            var parts = new List<string>(order.Count);
            foreach (var box in order)
            {
                parts.Add($"{box.Name}:{box.ProcessingLayer}");
            }

            //Scene info only: the window title already shows the runtime stats (DEBUG), repeating them here wastes the text budget
            runtimeText.Text = $"Selected: {boxes[selectedIndex].Name} (layer {boxes[selectedIndex].ProcessingLayer}). Draw order: {string.Join(" -> ", parts)}.";
        }

        public override void GameGraphicsResized()
        {
            base.GameGraphicsResized();

            UpdateLayout();
        }
        private void UpdateLayout()
        {
            title.SetPosition(Vector2.Zero);
            runtimeText.SetPosition(new Vector2(5, title.Top + title.Height + 3));
            info.SetPosition(new Vector2(5, runtimeText.Top + (runtimeText.Height * 2) + 3));

            panel.Width = Game.Form.RenderWidth;
            panel.Height = info.Top + info.Height + 3;

            help.SetPosition(5, Game.Form.RenderHeight - help.Height - 10);
            helpPanel.SetPosition(0, Game.Form.RenderHeight - help.Height - 15);
            helpPanel.Width = Game.Form.RenderWidth;
            helpPanel.Height = help.Height + 15;
        }
    }
}