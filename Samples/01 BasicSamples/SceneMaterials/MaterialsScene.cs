using Engine;
using Engine.BuiltIn.Components.Flares;
using Engine.BuiltIn.Components.Models;
using Engine.BuiltIn.UI;
using Engine.Common;
using Engine.Content;
using Engine.Mathematics;
using Engine.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BasicSamples.SceneMaterials
{
    /// <summary>
    /// Materials scene test
    /// </summary>
    public class MaterialsScene : Scene
    {
        private const float spaceSize = 40;
        private const float radius = 1;
        private const float pbrRadius = 2.5f;
        private const int stacks = 40;
        private const string resourceFlare = "Common/lensFlare/";
        private const string resourceGlowString = "lfGlow.png";
        private const string resourceFlare1String = "lfFlare1.png";
        private const string resourceFlare2String = "lfFlare2.png";
        private const string resourceFlare3String = "lfFlare3.png";
        private const string resourceCorrugatedDiffuse = "Common/floors/corrugated/corrugated_d.jpg";
        private const string resourceCorrugatedNormal = "Common/floors/corrugated/corrugated_n.jpg";
        private const string resourceDefaultDiffuse = "SceneMaterials/white.png";
        private const string resourceDefaultNormal1 = "SceneMaterials/nmap1.jpg";
        private const string resourceDefaultNormal2 = "SceneMaterials/nmap2.png";
        private const string resourceSandDiffuse = "Common/floors/sand/Diffuse.jpg";
        private const string resourceSandNormal = "Common/floors/sand/Normal.jpg";
        private const string resourceSandSpecular = "Common/floors/sand/Specular.jpg";
        // PBR set "rusty metal 04" by Poly Haven (https://polyhaven.com/a/rusty_metal_04), CC0
        private const string resourcePbrMetalDiffuse = "SceneMaterials/pbr_metal_diffuse.jpg";
        private const string resourcePbrMetalNormal = "SceneMaterials/pbr_metal_normal.jpg";
        private const string resourcePbrMetalMetallic = "SceneMaterials/pbr_metal_metallic.jpg";
        private const string resourcePbrMetalRoughness = "SceneMaterials/pbr_metal_roughness.jpg";
        // PBR set "metal plate" by Poly Haven (https://polyhaven.com/a/metal_plate), CC0
        private const string resourcePbrPlateDiffuse = "SceneMaterials/pbr_plate_diffuse.jpg";
        private const string resourcePbrPlateNormal = "SceneMaterials/pbr_plate_normal.jpg";
        private const string resourcePbrPlateMetallic = "SceneMaterials/pbr_plate_metallic.jpg";
        private const string resourcePbrPlateRoughness = "SceneMaterials/pbr_plate_roughness.jpg";

        private const string helpText = @"TAB: Cycle the specular algorithm of the spheres.
R: Toggle forward/deferred lightning.
WASD Space/C: Move the camera. Mouse: Rotate the camera.
F1: Show/hide this help.
ESC: Exit.";

        private const string creditsText = @"PBR textures: ""rusty metal 04"" and ""metal plate"" by Poly Haven (https://polyhaven.com), CC0.";

        private Sprite backpanel = null;
        private UITextArea title = null;
        private UITextArea runtime = null;
        private UITextArea help = null;
        private UITextArea credits = null;

        private ModelInstanced spheres1 = null;
        private ModelInstanced spheres2 = null;
        private Model pbrSphere = null;
        private Model shinySphere = null;
        private Model maskSphere = null;
        private Model lightEmitter1 = null;
        private Model lightEmitter2 = null;
        private Model lightEmitter3 = null;
        private SceneLightPoint movingLight1 = null;
        private SceneLightPoint movingLight2 = null;
        private SceneLightPoint movingLight3 = null;

        private uint currentAlgorithm = (uint)SpecularAlgorithms.Phong;
        private readonly uint algorithmCount = 3;

        private float sweepMinX = float.MaxValue;
        private float sweepMaxX = float.MinValue;
        private float pbrSweepMinX = float.MaxValue;
        private float pbrSweepMaxX = float.MinValue;

        private bool gameReady = false;

        public MaterialsScene(Game game)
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
            Camera.Goto(20, 25, 40f);
            Camera.LookTo(0, 10, 0);

            Lights.KeyLight.CastShadow = false;
            // Cook-Torrance metals have almost no diffuse, so the hemispheric light is their only stand-in for the environment
            Lights.SetAmbient(new SceneLightHemispheric("White ambient", Color.Black, new Color3(0.45f, 0.45f, 0.45f), true));

            GameEnvironment.Background = Color.CornflowerBlue;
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
                    InitializeTextBoxes,
                    InitializeSkyEffects,
                    InitializeFloor,
                    InitializeEmitters,
                    () => InitializeColorGroups($"Spheres {(SpecularAlgorithms)currentAlgorithm}"),
                    InitializeBuiltInList,
                    InitializeMetallicList,
                    InitializePbrSphere,
                    InitializeShinySphere,
                    InitializeMaskSphere,
                ],
                InitializeComponentsCompleted);

            LoadResources(group);
        }
        private async Task InitializeTextBoxes()
        {
            var spDesc = new SpriteDescription()
            {
                BaseColor = new(0, 0, 0, 0.75f),
                StartsVisible = false,
            };
            backpanel = await AddComponentUI<Sprite, SpriteDescription>("Backpanel", "Backpanel", spDesc, LayerUI - 1);

            var defaultFont18 = FontDescription.FromFamily("Arial", 18);
            var defaultFont10 = FontDescription.FromFamily("Arial", 10);

            var titleDesc = new UITextAreaDescription
            {
                Font = defaultFont18,
                Text = "Scene Test - Materials",
                TextForeColor = Color.White,
                TextShadowColor = Color.Orange,
                StartsVisible = false,
            };

            title = await AddComponentUI<UITextArea, UITextAreaDescription>("Title", "Title", titleDesc);

            var runtimeDesc = new UITextAreaDescription
            {
                Font = defaultFont10,
                Text = "",
                TextForeColor = Color.Yellow,
                MaxTextLength = 1024,
                StartsVisible = false,
            };

            runtime = await AddComponentUI<UITextArea, UITextAreaDescription>("Runtime", "Runtime", runtimeDesc);

            var helpDesc = new UITextAreaDescription
            {
                Font = defaultFont10,
                Text = helpText,
                TextForeColor = Color.Yellow,
                MaxTextLength = 512,
                StartsVisible = false,
            };

            help = await AddComponentUI<UITextArea, UITextAreaDescription>("Help", "Help", helpDesc);

            var creditsDesc = new UITextAreaDescription
            {
                Font = defaultFont10,
                Text = creditsText,
                TextForeColor = Color.LightGray,
                MaxTextLength = 512,
                StartsVisible = false,
            };

            credits = await AddComponentUI<UITextArea, UITextAreaDescription>("Credits", "Credits", creditsDesc);
        }
        private async Task InitializeSkyEffects()
        {
            await AddComponentEffect<LensFlare, LensFlareDescription>("LensFlare", "LensFlare", new LensFlareDescription()
            {
                ContentPath = resourceFlare,
                GlowTexture = resourceGlowString,
                Flares =
                [
                    new (-0.5f, 0.7f, new( 50,  25,  50), resourceFlare1String),
                    new ( 0.3f, 0.4f, new(100, 255, 200), resourceFlare1String),
                    new ( 1.2f, 1.0f, new(100,  50,  50), resourceFlare1String),
                    new ( 1.5f, 1.5f, new( 50, 100,  50), resourceFlare1String),
                    new (-0.3f, 0.7f, new(200,  50,  50), resourceFlare2String),
                    new ( 0.6f, 0.9f, new( 50, 100,  50), resourceFlare2String),
                    new ( 0.7f, 0.4f, new( 50, 200, 200), resourceFlare2String),
                    new (-0.7f, 0.7f, new( 50, 100,  25), resourceFlare3String),
                    new ( 0.0f, 0.6f, new( 25,  25,  25), resourceFlare3String),
                    new ( 2.0f, 1.4f, new( 25,  50, 100), resourceFlare3String),
                ]
            });
        }
        private async Task InitializeFloor()
        {
            float l = spaceSize * 2;
            float t = 8f;
            float h = 0f;

            var geo = GeometryUtil.CreatePlane(l, h, Vector3.Up);
            geo.Uvs = [.. geo.Uvs.Select(uv => uv * t)];

            var mat = MaterialCookTorranceContent.Default;
            mat.Metallic = 0.9f;
            mat.Roughness = 0.1f;
            mat.DiffuseTexture = resourceCorrugatedDiffuse;
            mat.NormalMapTexture = resourceCorrugatedNormal;

            var desc = new ModelDescription()
            {
                CastShadow = ShadowCastingAlgorihtms.All,
                UseAnisotropicFiltering = true,
                Content = ContentDescription.FromContentData(geo, mat),
            };

            await AddComponent<Model, ModelDescription>("Floor", "Floor", desc);
        }
        private async Task InitializeEmitters()
        {
            var mat = MaterialBlinnPhongContent.Default;
            mat.EmissiveColor = Color.White;

            var sphere = GeometryUtil.CreateSphere(Topology.TriangleList, 0.25f, 32, 32);

            var desc = new ModelDescription()
            {
                Content = ContentDescription.FromContentData(sphere, mat),
            };

            lightEmitter1 = await AddComponent<Model, ModelDescription>("Emitter1", "Emitter1", desc);
            lightEmitter2 = await AddComponent<Model, ModelDescription>("Emitter2", "Emitter2", desc);
            lightEmitter3 = await AddComponent<Model, ModelDescription>("Emitter3", "Emitter3", desc);
        }
        private async Task InitializeColorGroups(string name)
        {
            int n = 32;
            int colorCount = 256;
            int e = colorCount / n;
            uint totalSpheres = (uint)MathF.Pow(e, 3);
            float distance = 3f;

            var mapParams = new MaterialParams
            {
                Algorithm = (SpecularAlgorithms)currentAlgorithm,
                Shininess = 32,
                Metallic = 1f,
                Roughness = 0.05f
            };
            var materials1 = GenerateMaterials(n, colorCount, 0.1f, mapParams, true);
            var materials2 = GenerateMaterials(n, colorCount, 0.1f, mapParams, false);

            spheres1 = await InitializeSphereInstanced($"{name}1", totalSpheres, materials1);
            spheres2 = await InitializeSphereInstanced($"{name}2", totalSpheres, materials2);

            var position1 = new Vector3(-10, 0, -10);
            var position2 = new Vector3(-10.5f, 0, -10);

            SetSpheresPosition(colorCount, n, spheres1, position1, distance);
            SetSpheresPosition(colorCount, n, spheres2, position2, distance);
        }
        private async Task InitializeBuiltInList()
        {
            List<BuiltInMaterial> materials =
            [
                BuiltInMaterials.Emerald,
                BuiltInMaterials.Jade,
                BuiltInMaterials.Obsidian,
                BuiltInMaterials.Pearl,
                BuiltInMaterials.Ruby,
                BuiltInMaterials.Turquoise,
                BuiltInMaterials.Brass,
                BuiltInMaterials.Bronze,
                BuiltInMaterials.Chrome,
                BuiltInMaterials.Copper,
                BuiltInMaterials.Gold,
                BuiltInMaterials.Silver,
                BuiltInMaterials.BlackPlastic,
                BuiltInMaterials.CyanPlastic,
                BuiltInMaterials.GreenPlastic,
                BuiltInMaterials.RedPlastic,
                BuiltInMaterials.WhitePlastic,
                BuiltInMaterials.YellowPlastic,
                BuiltInMaterials.BlackRubber,
                BuiltInMaterials.CyanRubber,
                BuiltInMaterials.GreenRubber,
                BuiltInMaterials.RedRubber,
                BuiltInMaterials.WhiteRubber,
                BuiltInMaterials.YellowRubber,
            ];

            //Cook-torrance
            var ctMaterials = materials
                .Select(m => (MaterialCookTorranceContent)m)
                .OfType<IMaterialContent>()
                .ToArray();

            var spheres = await InitializeSphereInstanced("Built-in materials test", (uint)materials.Count, ctMaterials);

            float sep = 2f;
            float x = sep * spheres.InstanceCount * 0.5f;
            int index = 0;
            foreach (var item in spheres.GetInstances())
            {
                float px = x - (sep * index++);
                item.Manipulator.SetPosition(px, 5, 20);
                UpdateSweepRange(px);
            }
        }
        private async Task InitializeMetallicList()
        {
            int itemsPerRow = 10;

            List<IMaterialContent> materials = [];

            float roughness = 0.1f;
            for (int i = 0; i < itemsPerRow; i++)
            {
                var mat = MaterialCookTorranceContent.Default;
                mat.DiffuseColor = Color.Gold;
                mat.SpecularColor = Color.Gold * 1.25f;
                mat.Metallic = 0.9f;
                mat.Roughness = roughness * (i + 1);
                mat.DiffuseTexture = resourceDefaultDiffuse;
                mat.NormalMapTexture = resourceDefaultNormal2;

                materials.Add(mat);
            }

            float metalness = 0.1f;
            for (int i = 0; i < itemsPerRow; i++)
            {
                var mat = MaterialCookTorranceContent.Default;
                mat.DiffuseColor = Color.Gold;
                mat.SpecularColor = Color.Gold * 1.25f;
                mat.Metallic = metalness * (i + 1);
                mat.Roughness = 0.1f;
                mat.DiffuseTexture = resourceDefaultDiffuse;
                mat.NormalMapTexture = resourceDefaultNormal2;

                materials.Add(mat);
            }

            var spheres = await InitializeSphereInstanced("Cook-Torrance Metallics", (uint)materials.Count, [.. materials]);

            float sep = 2f;
            float x = sep * itemsPerRow * 0.5f;
            float y = 8f;
            int index = 0;
            foreach (var item in spheres.GetInstances())
            {
                float px = x - (sep * index++);
                item.Manipulator.SetPosition(px, y, 20);
                UpdateSweepRange(px);
                if (index >= itemsPerRow)
                {
                    index = 0;
                    y += 2.2f;
                }
            }
        }
        // Complete PBR texture set on a metallic workflow: the metallic and roughness maps mask the palette scalars, which the specular map ignores
        private async Task InitializePbrSphere()
        {
            var sphere = GeometryUtil.CreateSphere(Topology.TriangleList, pbrRadius, stacks, stacks);

            var mat = MaterialCookTorranceContent.Default;
            mat.DiffuseTexture = resourcePbrMetalDiffuse;
            mat.NormalMapTexture = resourcePbrMetalNormal;
            mat.MetallicTexture = resourcePbrMetalMetallic;
            mat.RoughnessTexture = resourcePbrMetalRoughness;
            // Full scale scalars let the masks drive the whole range instead of a fraction of it
            mat.Metallic = 1f;
            mat.Roughness = 1f;
            // A metal spends its albedo on reflectance, so the map is not tinted. The hemispheric light is the only environment stand-in, so the ambient stays at full strength
            mat.DiffuseColor = Color.White;
            mat.AmbientColor = Color.White;

            var desc = new ModelDescription()
            {
                CastShadow = ShadowCastingAlgorihtms.All,
                UseAnisotropicFiltering = true,
                Content = ContentDescription.FromContentData(sphere, mat),
            };

            float x = 0f;
            pbrSphere = await AddComponent<Model, ModelDescription>("PbrSphere", "PbrSphere", desc);
            pbrSphere.Manipulator.SetPosition(x, 15f, 20f);
            UpdatePbrSweepRange(x);
        }
        // Shiny metal reference: the same recipe as the rusty set, so the difference on screen comes from the textures themselves
        private async Task InitializeShinySphere()
        {
            var sphere = GeometryUtil.CreateSphere(Topology.TriangleList, pbrRadius, stacks, stacks);

            var mat = MaterialCookTorranceContent.Default;
            mat.DiffuseTexture = resourcePbrPlateDiffuse;
            mat.NormalMapTexture = resourcePbrPlateNormal;
            mat.MetallicTexture = resourcePbrPlateMetallic;
            mat.RoughnessTexture = resourcePbrPlateRoughness;
            mat.Metallic = 1f;
            mat.Roughness = 1f;
            mat.DiffuseColor = Color.White;
            mat.AmbientColor = Color.White;

            var desc = new ModelDescription()
            {
                CastShadow = ShadowCastingAlgorihtms.All,
                UseAnisotropicFiltering = true,
                Content = ContentDescription.FromContentData(sphere, mat),
            };

            float x = 7f;
            shinySphere = await AddComponent<Model, ModelDescription>("ShinySphere", "ShinySphere", desc);
            shinySphere.Manipulator.SetPosition(x, 15f, 20f);
            UpdatePbrSweepRange(x);
        }
        // Specular mask showcase: Blinn-Phong modulates the highlight with the specular map, which the metallic workflow ignores
        private async Task InitializeMaskSphere()
        {
            var sphere = GeometryUtil.CreateSphere(Topology.TriangleList, pbrRadius, stacks, stacks);

            var mat = MaterialBlinnPhongContent.Default;
            mat.DiffuseTexture = resourceSandDiffuse;
            mat.NormalMapTexture = resourceSandNormal;
            mat.SpecularTexture = resourceSandSpecular;
            // A white specular lets the mask reveal the map itself instead of tinting an already colored highlight
            mat.SpecularColor = Color.White;

            var desc = new ModelDescription()
            {
                CastShadow = ShadowCastingAlgorihtms.All,
                UseAnisotropicFiltering = true,
                Content = ContentDescription.FromContentData(sphere, mat),
            };

            float x = -7f;
            maskSphere = await AddComponent<Model, ModelDescription>("MaskSphere", "MaskSphere", desc);
            maskSphere.Manipulator.SetPosition(x, 15f, 20f);
            UpdatePbrSweepRange(x);
        }
        // Keeps the horizontal range covered by the built-in and metallic material spheres, so the side to side light can travel from the first to the last one
        private void UpdateSweepRange(float x)
        {
            sweepMinX = MathF.Min(sweepMinX, x);
            sweepMaxX = MathF.Max(sweepMaxX, x);
        }
        // Same idea for the texture showcase row, which sits higher and needs its own light
        private void UpdatePbrSweepRange(float x)
        {
            pbrSweepMinX = MathF.Min(pbrSweepMinX, x);
            pbrSweepMaxX = MathF.Max(pbrSweepMaxX, x);
        }
        private static IMaterialContent[] GenerateMaterials(int n, int colorCount, float specularFactor, MaterialParams matParams, bool nmap)
        {
            List<IMaterialContent> res = [];

            for (int r = 0; r < colorCount; r += n)
            {
                for (int g = 0; g < colorCount; g += n)
                {
                    for (int b = 0; b < colorCount; b += n)
                    {
                        var diffuse = new Color3(r / (float)colorCount, g / (float)colorCount, b / (float)colorCount);
                        var specular = diffuse + new Color3(specularFactor);
                        specular = Color3.AdjustSaturation(specular, 1f);

                        res.Add(GenerateMaterial(diffuse, specular, matParams, nmap));
                    }
                }
            }

            return [.. res];
        }
        private static IMaterialContent GenerateMaterial(Vector3 diffuse, Vector3 specular, MaterialParams matParams, bool nmap)
        {
            if (matParams.Algorithm == SpecularAlgorithms.Phong)
            {
                MaterialPhongContent mat = MaterialPhongContent.Default;
                mat.DiffuseColor = new(diffuse, 1f);
                mat.DiffuseTexture = resourceDefaultDiffuse;
                mat.NormalMapTexture = nmap ? resourceDefaultNormal1 : resourceDefaultNormal2;
                mat.SpecularColor = specular;
                mat.Shininess = matParams.Shininess;
                return mat;
            }
            else if (matParams.Algorithm == SpecularAlgorithms.BlinnPhong)
            {
                MaterialBlinnPhongContent mat = MaterialBlinnPhongContent.Default;
                mat.DiffuseColor = new(diffuse, 1f);
                mat.DiffuseTexture = resourceDefaultDiffuse;
                mat.NormalMapTexture = nmap ? resourceDefaultNormal1 : resourceDefaultNormal2;
                mat.SpecularColor = specular;
                mat.Shininess = matParams.Shininess;
                return mat;
            }
            else if (matParams.Algorithm == SpecularAlgorithms.CookTorrance)
            {
                MaterialCookTorranceContent mat = MaterialCookTorranceContent.Default;
                mat.DiffuseColor = new(diffuse, 1f);
                mat.DiffuseTexture = resourceDefaultDiffuse;
                mat.NormalMapTexture = nmap ? resourceDefaultNormal1 : resourceDefaultNormal2;
                mat.SpecularColor = specular;
                mat.Metallic = matParams.Metallic;
                mat.Roughness = matParams.Roughness;
                return mat;
            }

            return MaterialBlinnPhongContent.Default;
        }
        private async Task<ModelInstanced> InitializeSphereInstanced(string name, uint count, IMaterialContent[] materials)
        {
            var sphere = GeometryUtil.CreateSphere(Topology.TriangleList, radius, stacks, stacks);
            var vertices = VertexData.FromDescriptor(sphere);
            var indices = sphere.Indices;

            var desc = new ModelInstancedDescription()
            {
                CastShadow = ShadowCastingAlgorihtms.All,
                UseAnisotropicFiltering = true,
                Instances = count,
                Content = ContentDescription.FromContentData(vertices, indices, materials),
            };

            var model = await AddComponent<ModelInstanced, ModelInstancedDescription>(name, name, desc);

            for (int i = 0; i < count; i++)
            {
                model[i].MaterialIndex = (uint)i;
            }

            return model;
        }
        private static void SetSpheresPosition(int colorCount, int n, ModelInstanced spheres, Vector3 position, float distance)
        {
            int instanceIndex = 0;
            for (int r = 0; r < colorCount; r += n)
            {
                for (int g = 0; g < colorCount; g += n)
                {
                    for (int b = 0; b < colorCount; b += n)
                    {
                        float f = 1f / n * distance;

                        var instance = spheres[instanceIndex++];
                        instance.Manipulator.SetPosition(new Vector3(r * f, (g * f) + 1f, b * f) + position);
                    }
                }
            }
        }
        private void InitializeComponentsCompleted(LoadResourcesResult res)
        {
            if (!res.Completed)
            {
                res.ThrowExceptions();
            }

            backpanel.Visible = true;
            title.Visible = true;
            runtime.Visible = true;
            credits.Visible = true;

            UpdateLayout();
            PrepareScene();

            gameReady = true;
        }

        private void PrepareScene()
        {
            movingLight1 = new SceneLightPoint(
                "Emitter 1 light",
                false,
                Color.Yellow * 1.25f,
                Color.White,
                true,
                SceneLightPointDescription.Create(Vector3.Zero, 15f, 20f));

            Lights.Add(movingLight1);

            movingLight2 = new SceneLightPoint(
                "Emitter 2 light",
                false,
                Color.White,
                Color.White,
                true,
                SceneLightPointDescription.Create(Vector3.Zero, 10f, 5f));

            Lights.Add(movingLight2);

            movingLight3 = new SceneLightPoint(
                "Emitter 3 light",
                false,
                Color.White,
                Color.White,
                true,
                SceneLightPointDescription.Create(Vector3.Zero, 10f, 5f));

            Lights.Add(movingLight3);
        }

        public override void Update(IGameTime gameTime)
        {
            base.Update(gameTime);

            if (Game.Input.KeyJustReleased(Keys.Escape))
            {
                Game.SetScene<SceneStart.StartScene>();
            }

            if (Game.Input.KeyJustReleased(Keys.R))
            {
                SetRenderMode(GetRenderMode() == SceneModes.ForwardLigthning ?
                    SceneModes.DeferredLightning :
                    SceneModes.ForwardLigthning);
            }

            if (!gameReady)
            {
                return;
            }

            UpdateCamera(gameTime);
            UpdateLight(gameTime);
            UpdateInput();

            runtime.Text = GetInfoText();
        }
        // The window caption already shows the frame counters when the game runs windowed, so the info text repeats only the scene data
        private string GetInfoText()
        {
            // The help starts hidden, so the info text carries the only hint about how to bring it back
            string sceneInfo = $"Algorithm: {(SpecularAlgorithms)currentAlgorithm}. {(help.Visible ? "Press F1 to hide the help." : "Press F1 for help.")}";

            return Game.Form.IsFullscreen ? $"{Game.RuntimeText}. {sceneInfo}" : sceneInfo;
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

            bool shift = Game.Input.ShiftPressed;

            if (Game.Input.KeyPressed(Keys.A))
            {
                Camera.MoveLeft(gameTime, shift);
            }

            if (Game.Input.KeyPressed(Keys.D))
            {
                Camera.MoveRight(gameTime, shift);
            }

            if (Game.Input.KeyPressed(Keys.W))
            {
                Camera.MoveForward(gameTime, shift);
            }

            if (Game.Input.KeyPressed(Keys.S))
            {
                Camera.MoveBackward(gameTime, shift);
            }

            if (Game.Input.KeyPressed(Keys.Space))
            {
                Camera.MoveUp(gameTime, shift);
            }

            if (Game.Input.KeyPressed(Keys.C))
            {
                Camera.MoveDown(gameTime, shift);
            }
        }
        private void UpdateLight(IGameTime gameTime)
        {
            float totalSeconds = gameTime.TotalSeconds;

            float r1 = 35f;
            float d1 = 0.5f;
            float v1 = 0.8f;
            Vector3 position1 = Vector3.Zero;
            position1.X = r1 * d1 * MathF.Cos(v1 * totalSeconds);
            position1.Y = 5f + (2f * (1f + MathF.Sin(totalSeconds)));
            position1.Z = r1 * d1 * MathF.Sin(v1 * totalSeconds);

            lightEmitter1.Manipulator.SetPosition(position1);
            movingLight1.Position = position1;

            float v2 = 0.6f;
            Vector3 position2 = Vector3.Zero;
            float centerX = (sweepMinX + sweepMaxX) * 0.5f;
            float radiusX = (sweepMaxX - sweepMinX) * 0.5f;
            position2.X = centerX + (radiusX * MathF.Cos(v2 * totalSeconds));
            position2.Y = 8f;
            position2.Z = 24;

            lightEmitter2.Manipulator.SetPosition(position2);
            movingLight2.Position = position2;

            float v3 = 0.9f;
            Vector3 position3 = Vector3.Zero;
            float pbrCenterX = (pbrSweepMinX + pbrSweepMaxX) * 0.5f;
            float pbrRadiusX = (pbrSweepMaxX - pbrSweepMinX) * 0.5f;
            position3.X = pbrCenterX + (pbrRadiusX * MathF.Cos(v3 * totalSeconds));
            position3.Y = 15f;
            position3.Z = 24;

            lightEmitter3.Manipulator.SetPosition(position3);
            movingLight3.Position = position3;
        }
        private void UpdateInput()
        {
            if (Game.Input.KeyJustReleased(Keys.F1))
            {
                help.Visible = !help.Visible;
                UpdateLayout();
            }

            if (!Game.Input.KeyJustReleased(Keys.Tab))
            {
                return;
            }

            spheres1.Active = false;
            spheres2.Active = false;

            RemoveComponent(spheres1);
            RemoveComponent(spheres2);

            currentAlgorithm++;
            currentAlgorithm %= algorithmCount;

            var group = LoadResourceGroup.FromTasks(
                () => InitializeColorGroups($"Spheres {(SpecularAlgorithms)currentAlgorithm}"),
                (res) => { res.ThrowExceptions(); });

            LoadResources(group);
        }

        public override void GameGraphicsResized()
        {
            base.GameGraphicsResized();

            UpdateLayout();
        }
        private void UpdateLayout()
        {
            title.SetPosition(Vector2.Zero);
            runtime.SetPosition(new Vector2(5, title.Top + title.Height + 3));
            help.SetPosition(new Vector2(5, runtime.Top + runtime.Height + 3));
            // The credits sit at the foot of the screen, away from the control block they do not belong to
            credits.SetPosition(new Vector2(5, Game.Form.RenderHeight - credits.Height - 3));

            backpanel.Width = Game.Form.RenderWidth;
            backpanel.Height = (help.Visible ? help.Top + help.Height : runtime.Top + runtime.Height) + 3;
        }
    }
}
