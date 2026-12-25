using Engine;
using Engine.BuiltIn.Components.Models;
using Engine.BuiltIn.Components.Skies;
using Engine.BuiltIn.Drawers.PostProcess;
using Engine.BuiltIn.UI;
using Engine.Common;
using Engine.Content;
using Engine.Mathematics;
using Engine.UI;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace IntermediateSamples.ScenePostProcessing
{
    class PostProcessingScene : Scene
    {
        private const string resourceGroundFolder = "Common/gravel/";
        private const string resourceGroundDiffuseTexture = resourceGroundFolder + "gravel_01_diffuse.jpg";
        private const string resourceGroundNormalMapTexture = resourceGroundFolder + "gravel_01_normal.jpg";

        private const string resourceBradleyFolder = "Common/Bradley/";
        private const string resourceBradleyFile = "Bradley.json";

        private const string resourceSkyboxFile = "Common/skyboxes/Sky_horiz_3_4096.jpg";

        private const float PanelWidth = 340f;
        private const float RowHeight = 26f;
        private const float ButtonWidth = 28f;
        private const float ButtonHeight = 20f;
        private const float ButtonSpacing = 4f;

        private static readonly BuiltInPostProcessEffects[] effectList =
        [
            BuiltInPostProcessEffects.Grayscale,
            BuiltInPostProcessEffects.Sepia,
            BuiltInPostProcessEffects.Vignette,
            BuiltInPostProcessEffects.Blur,
            BuiltInPostProcessEffects.BlurVignette,
            BuiltInPostProcessEffects.Bloom,
            BuiltInPostProcessEffects.Grain,
            BuiltInPostProcessEffects.ToneMapping,
            BuiltInPostProcessEffects.ColorRamp,
        ];

        private static readonly Dictionary<BuiltInPostProcessEffects, string> effectNames = new()
        {
            [BuiltInPostProcessEffects.Grayscale] = "Grayscale",
            [BuiltInPostProcessEffects.Sepia] = "Sepia",
            [BuiltInPostProcessEffects.Vignette] = "Vignette",
            [BuiltInPostProcessEffects.Blur] = "Blur",
            [BuiltInPostProcessEffects.BlurVignette] = "Blur + Vignette",
            [BuiltInPostProcessEffects.Bloom] = "Bloom",
            [BuiltInPostProcessEffects.Grain] = "Grain",
            [BuiltInPostProcessEffects.ToneMapping] = "Tone mapping",
            [BuiltInPostProcessEffects.ColorRamp] = "Color ramp",
        };

        // Display and application order of every effect. The up/down buttons reorder this list and the
        // panel rows are re-laid out to follow it.
        private readonly List<BuiltInPostProcessEffects> order = [.. effectList];
        // Row controls per effect. Reordering means re-adding these children to the panel in the new order.
        private readonly Dictionary<BuiltInPostProcessEffects, (UICheckbox Checkbox, UIButton Up, UIButton Down)> rows = [];
        // Ambient occlusion is a standalone flag (not a grid effect): its row is shown only when the renderer
        // supports AO, which today means the deferred renderer (it needs the g-buffer).
        private UICheckbox aoCheckbox = null;

        private bool aoEnabled = false;

        private BuiltInPostProcessState postProcessState = BuiltInPostProcessState.Empty;

        private UITextArea title = null;
        private UIPanel effectsPanel = null;

        private bool gameReady = false;

        public PostProcessingScene(Game game) : base(game)
        {
            Game.VisibleMouse = true;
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
                    InitializeEffectsPanel,
                    InitializeSky,
                    InitializeFloor,
                    InitializeBradley,
                ],
                InitializeComponentsCompleted);

            LoadResources(group);
        }
        private async Task InitializeTexts()
        {
            var font14 = FontDescription.FromFamily("Arial", 14);

            title = await AddComponentUI<UITextArea, UITextAreaDescription>("Title", "Title", new UITextAreaDescription { Font = font14, TextForeColor = Color.White, MaxTextLength = 512 });
            title.Text = "Post processing effects test. Check effects to apply them (multiple allowed). Use the arrow buttons to change the application order.";
        }
        private async Task InitializeEffectsPanel()
        {
            var font12 = FontDescription.FromFamily("Arial", 12);
            var font14 = FontDescription.FromFamily("Arial", 14);
            // Up/down arrow glyphs used by the order buttons (they are not part of the default font key set).
            font14.CustomKeycodes = ['\u2191', '\u2193'];

            effectsPanel = await AddComponentUI<UIPanel, UIPanelDescription>("EffectsPanel", "EffectsPanel", UIPanelDescription.Default(new Color4(0, 0, 0, 0.5f)));
            effectsPanel.Spacing = 4f;
            effectsPanel.Padding = 8f;
            // Rows are positioned manually (see RelayoutRows) so the arrow buttons can stay narrow
            effectsPanel.SetGridLayout(GridLayout.Default);
            effectsPanel.Anchor = Anchors.TopRight;
            effectsPanel.Width = PanelWidth;
            effectsPanel.Top = 60f;

            var checkboxDesc = UICheckboxDescription.Default(font12, Color.Lime, Color.Gray);
            checkboxDesc.TextForeColor = Color.White;

            var upDesc = UIButtonDescription.DefaultTwoStateButton(font14, Color.DimGray, Color.Gray);
            upDesc.TextForeColor = Color.White;
            var downDesc = UIButtonDescription.DefaultTwoStateButton(font14, Color.DimGray, Color.Gray);
            downDesc.TextForeColor = Color.White;

            // Ambient occlusion is not part of the effect chain: it is a standalone activation flag, so its
            // row has no order buttons and it is only laid out when the renderer supports AO (see RelayoutRows).
            aoCheckbox = await CreateComponent<UICheckbox, UICheckboxDescription>("EffectsPanel.Checkbox.AmbientOcclusion", "EffectsPanel.Checkbox.AmbientOcclusion", checkboxDesc);
            aoCheckbox.Caption.Text = "Ambient occlusion (deferred: R)";
            aoCheckbox.OnValueChanged = isChecked =>
            {
                aoEnabled = isChecked;
                RebuildEffects();
            };

            for (int i = 0; i < effectList.Length; i++)
            {
                BuiltInPostProcessEffects effect = effectList[i];

                var checkbox = await CreateComponent<UICheckbox, UICheckboxDescription>($"EffectsPanel.Checkbox.{effect}", $"EffectsPanel.Checkbox.{effect}", checkboxDesc);
                checkbox.Caption.Text = effectNames[effect];
                checkbox.OnValueChanged = isChecked => RebuildEffects();

                var up = await CreateComponent<UIButton, UIButtonDescription>($"EffectsPanel.Up.{effect}", $"EffectsPanel.Up.{effect}", upDesc);
                up.Width = ButtonWidth;
                up.Height = ButtonHeight;
                up.Caption.Text = "\u2191";
                up.MouseClick += (sender, args) =>
                {
                    if (!args.Buttons.HasFlag(MouseButtons.Left))
                    {
                        return;
                    }

                    MoveEffect(effect, -1);
                };

                var down = await CreateComponent<UIButton, UIButtonDescription>($"EffectsPanel.Down.{effect}", $"EffectsPanel.Down.{effect}", downDesc);
                down.Width = ButtonWidth;
                down.Height = ButtonHeight;
                down.Caption.Text = "\u2193";
                down.MouseClick += (sender, args) =>
                {
                    if (!args.Buttons.HasFlag(MouseButtons.Left))
                    {
                        return;
                    }

                    MoveEffect(effect, 1);
                };

                rows[effect] = (checkbox, up, down);
            }

            RelayoutRows();
        }
        private async Task InitializeSky()
        {
            var desc = SkydomDescription.Hemispheric([resourceSkyboxFile], Camera.FarPlaneDistance);

            await AddComponentSky<Skydom, SkydomDescription>("Sky", "Sky", desc);
        }
        private async Task InitializeFloor()
        {
            float l = 20f;
            uint side = 3;

            // One plane per tile: instances are spaced l * 2 apart, so each plane must be exactly that
            // size. A larger plane would overlap its neighbors and z-fight (horizontal stripes).
            var geo = GeometryUtil.CreatePlane(l * 2, 0f, Vector3.Up);

            var mat = MaterialBlinnPhongContent.Default;
            mat.DiffuseTexture = resourceGroundDiffuseTexture;
            mat.NormalMapTexture = resourceGroundNormalMapTexture;

            var desc = new ModelInstancedDescription()
            {
                CastShadow = ShadowCastingAlgorihtms.None,
                UseAnisotropicFiltering = true,
                Instances = side * side,
                Content = ContentDescription.FromContentData(geo, mat),
            };

            var floor = await AddComponent<ModelInstanced, ModelInstancedDescription>("Floor", "Floor", desc);

            float delta = l * (side - 1);
            int x = 0;
            int y = 0;
            for (int i = 0; i < floor.InstanceCount; i++)
            {
                floor[i].Manipulator.SetPosition(new Vector3(x * l * 2 - delta, 0, y * l * 2 - delta));

                if (++x < side)
                {
                    continue;
                }

                x = 0;
                y++;
            }
        }
        private async Task InitializeBradley()
        {
            var desc = new ModelInstancedDescription()
            {
                CastShadow = ShadowCastingAlgorihtms.All,
                UseAnisotropicFiltering = true,
                Instances = 1,
                Content = ContentDescription.FromFile(resourceBradleyFolder, resourceBradleyFile),
            };

            var bradley = await AddComponent<ModelInstanced, ModelInstancedDescription>("Bradley", "Bradley", desc);

            bradley[0].Manipulator.SetPosition(Vector3.Zero);
        }
        private void InitializeComponentsCompleted(LoadResourcesResult res)
        {
            if (!res.Completed)
            {
                res.ThrowExceptions();
            }

            // Key light defaults travel towards (-0.53, -0.57, -0.63); mirror Z so the camera-facing
            // (front) side of the Bradley receives the directional light.
            Lights.KeyLight.Direction = new Vector3(-0.53f, -0.57f, 0.63f);

            Camera.Goto(new Vector3(0f, 6f, -42f));
            Camera.LookTo(Vector3.Zero);
            Camera.FarPlaneDistance = 250;

            UpdateLayout();

            gameReady = true;
        }

        public override void Update(IGameTime gameTime)
        {
            base.Update(gameTime);

            if (Game.Input.KeyJustReleased(Keys.Escape))
            {
                Game.SetScene<SceneStart.StartScene>();
                return;
            }

            if (Game.Input.KeyJustReleased(Keys.R))
            {
                SetRenderMode(GetRenderMode() == SceneModes.ForwardLigthning ?
                    SceneModes.DeferredLightning :
                    SceneModes.ForwardLigthning);

                // The ambient occlusion row is only available in deferred mode, so refresh its visibility.
                RelayoutRows();
            }
        }

        public override void GameGraphicsResized()
        {
            base.GameGraphicsResized();

            UpdateLayout();
        }
        private void UpdateLayout()
        {
            title.SetPosition(new Vector2(10, 10));

            UpdatePanelHeight();
        }

        // Moves an effect row within the display order and re-lays out the whole panel so the row (with its
        // checkbox and buttons) visually moves with it. The application order follows the new display order.
        private void MoveEffect(BuiltInPostProcessEffects effect, int offset)
        {
            int index = order.IndexOf(effect);
            if (index < 0)
            {
                return;
            }

            int target = index + offset;
            if (target < 0 || target >= order.Count)
            {
                return;
            }

            order.RemoveAt(index);
            order.Insert(target, effect);

            RelayoutRows();
            RebuildEffects();
        }
        // Rebuilds the panel children and positions each row manually: the ambient occlusion row first
        // (only when the renderer supports AO), then one row per effect following the display order.
        // The panel grid is disabled so the arrow buttons can stay narrow on the right edge while the
        // caption keeps the whole remaining width.
        private void RelayoutRows()
        {
            if (aoCheckbox != null)
            {
                effectsPanel.RemoveChild(aoCheckbox);
            }

            foreach (var (Checkbox, Up, Down) in rows.Values)
            {
                effectsPanel.RemoveChild(Checkbox);
                effectsPanel.RemoveChild(Up);
                effectsPanel.RemoveChild(Down);
            }

            float right = effectsPanel.Width - effectsPanel.Padding.Right;
            float buttonY = (RowHeight - ButtonHeight) * 0.5f;
            // Hit testing only considers the control's own rectangle, so each checkbox must be sized to
            // cover its whole row (minus the arrow buttons) to stay clickable
            float checkboxWidth = right - 2 * ButtonWidth - ButtonSpacing - effectsPanel.Padding.Left - 4f;

            float rowIndex = 0;
            if (RendererSupportsAO)
            {
                aoCheckbox.SetPosition(effectsPanel.Padding.Left, effectsPanel.Padding.Top);
                aoCheckbox.Width = checkboxWidth;
                aoCheckbox.Height = RowHeight;
                effectsPanel.AddChild(aoCheckbox, false);
                rowIndex++;
            }

            foreach (BuiltInPostProcessEffects effect in order)
            {
                var (Checkbox, Up, Down) = rows[effect];
                float y = effectsPanel.Padding.Top + rowIndex * RowHeight;

                Checkbox.SetPosition(effectsPanel.Padding.Left, y);
                Checkbox.Width = checkboxWidth;
                Checkbox.Height = RowHeight;
                Up.SetPosition(right - 2 * ButtonWidth - ButtonSpacing, y + buttonY);
                Down.SetPosition(right - ButtonWidth, y + buttonY);

                effectsPanel.AddChild(Checkbox, false);
                effectsPanel.AddChild(Up, false);
                effectsPanel.AddChild(Down, false);

                rowIndex++;
            }

            UpdatePanelHeight();
        }
        private bool RendererSupportsAO
        {
            get
            {
                // Ambient occlusion needs the deferred g-buffer (position/normals), so only the deferred
                // renderer supports it today.
                return GetRenderMode() == SceneModes.DeferredLightning;
            }
        }
        private void UpdatePanelHeight()
        {
            int rowCount = order.Count + (RendererSupportsAO ? 1 : 0);
            effectsPanel.Height = rowCount * RowHeight + effectsPanel.Padding.Top + effectsPanel.Padding.Bottom;
        }
        private void RebuildEffects()
        {
            var state = BuiltInPostProcessState.Empty;

            // Note: the renderer always applies ambient occlusion in a dedicated early phase (it needs the
            // deferred g-buffer), independently of the effect order. The effects are applied in display order.
            if (aoEnabled)
            {
                state.AddAmbientOcclusion();
            }

            foreach (BuiltInPostProcessEffects effect in order)
            {
                if (!rows[effect].Checkbox.Checked)
                {
                    continue;
                }

                switch (effect)
                {
                    case BuiltInPostProcessEffects.Grayscale:
                        state.AddGrayScale();
                        break;
                    case BuiltInPostProcessEffects.Sepia:
                        state.AddSepia();
                        break;
                    case BuiltInPostProcessEffects.Vignette:
                        state.AddVignette();
                        break;
                    case BuiltInPostProcessEffects.Blur:
                        state.AddBlur();
                        break;
                    case BuiltInPostProcessEffects.BlurVignette:
                        state.AddBlurVignette();
                        break;
                    case BuiltInPostProcessEffects.Bloom:
                        state.AddBloom();
                        break;
                    case BuiltInPostProcessEffects.Grain:
                        state.AddGrain();
                        break;
                    case BuiltInPostProcessEffects.ToneMapping:
                        state.AddToneMapping(BuiltInToneMappingTones.LumaBasedReinhard);
                        break;
                    case BuiltInPostProcessEffects.ColorRamp:
                        state.AddColorRamp();
                        break;
                }
            }

            postProcessState = state;
            Renderer.PostProcessingObjectsEffects = state;
        }
    }
}