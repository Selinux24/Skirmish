using Engine;
using Engine.BuiltIn.Components.Geometry;
using Engine.BuiltIn.Components.Ground;
using Engine.BuiltIn.Components.Models;
using Engine.BuiltIn.UI;
using Engine.Common;
using Engine.Content;
using Engine.Mathematics;
using Engine.Physics;
using Engine.UI;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace PhysicsSamples.ScenePhysics
{
    class PhysicsScene : Scene
    {
        private const float floorSize = 100f;

        private Sprite panel = null;
        private UITextArea title = null;
        private UITextArea runtimeText = null;
        private UITextArea info = null;
        private GeometryColorDrawer<Line3D> lineDrawer = null;
        private Joint joint;
        private Rod rod;
        private Spring spring1;
        private Spring spring2;
        private IEnumerable<Line3D> endPointMarker = null;

        private readonly Simulator simulator = new(new BoundingBox(Vector3.One * -floorSize, Vector3.One * floorSize), 8) { Velocity = 1f, SimulationIterations = 6 };
        private readonly float bodyTime = 60f;
        private readonly float bodyDistance = floorSize * floorSize;

        private readonly ExplosionDescription explosionTemplate = ExplosionDescription.CreateExplosion();
        private readonly ExplosionDescription bigExplosionTemplate = ExplosionDescription.CreateBigExplosion();
        private Explosion lastExplosion = null;

        private readonly ConcurrentBag<ColliderData> colliders = [];
        private readonly ConcurrentBag<IContactGenerator> contactGenerators = [];

        private bool gameReady = false;

        public PhysicsScene(Game game) : base(game)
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
            Func<Task>[] tasks =
            [
                InitializeSpheres,
                InitializeBoxes,
                InitializeCones,
                InitializeFrustums,
                InitializeTetrahedrons,
                InitializeOctahedrons,
                InitializeIcosahedrons,
                InitializeDodecaedrons,
                InitializeCylinders,
                InitializePyramids,
                InitializeCapsules,
            ];

            var group = LoadResourceGroup.FromTasks(
                [
                    InitializeTexts,
                    InitializeLineDrawer,
                    InitializeTerrain,
                    ..tasks,
                    InitializeJoint,
                    InitializeRod,
                    InitializeSpring1,
                    InitializeSpring2,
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

            title.Text = "Physics test";
            runtimeText.Text = "";
            info.Text = "Press F1 for Help.";

            var spDesc = SpriteDescription.Default(new Color4(0, 0, 0, 0.66f));
            panel = await AddComponentUI<Sprite, SpriteDescription>("Panel", "Panel", spDesc, LayerUI - 1);
        }
        private async Task InitializeLineDrawer()
        {
            var desc = new GeometryColorDrawerDescription<Line3D>()
            {
                Count = 100000,
                DepthEnabled = true,
            };
            lineDrawer = await AddComponentEffect<GeometryColorDrawer<Line3D>, GeometryColorDrawerDescription<Line3D>>(
                "EdgeDrawer",
                "EdgeDrawer",
                desc);

            //Small wire sphere used to mark joint/rod end-points
            endPointMarker = [.. Line3D.CreateSphere(Vector3.Zero, 0.08f, 8, 6)];
        }
        private async Task InitializeTerrain()
        {
            var desc = SceneryDescription.FromFile("ScenePhysics/resources/terrain", "collisionTerrain.json");
            desc.ColliderType = ColliderTypes.Box;
            desc.CullingVolumeType = CullingVolumeTypes.BoxVolume;
            desc.BlendMode = BlendModes.Opaque;

            var terrain = await AddComponentGround<Scenery, SceneryDescription>("Terrain", "Terrain", desc);

            var rbState = new RigidBodyState { Mass = float.PositiveInfinity };
            var pTerrain = new PhysicsTerrain(new RigidBody(rbState), terrain);

            simulator.AddPhysicsObject(pTerrain);
        }
        private async Task InitializeJoint()
        {
            var mat = MaterialBlinnPhongContent.Default;
            mat.EmissiveColor = Color.White;

            int slices = 16;
            int stacks = 8;
            var sphere = GeometryUtil.CreateSphere(Topology.TriangleList, 0.5f, slices, stacks);

            var desc = new ModelDescription()
            {
                Content = ContentDescription.FromContentData(sphere, mat),
                ColliderType = ColliderTypes.Spheric,
            };

            var jsphere1Model = await AddComponent<Model, ModelDescription>("jsphere1", "jsphere1", desc);
            var jsphere2Model = await AddComponent<Model, ModelDescription>("jsphere2", "jsphere2", desc);

            jsphere1Model.TintColor = Color4.AdjustSaturation(Color.DarkSlateGray, 10f);
            jsphere2Model.TintColor = Color4.AdjustSaturation(Color.SaddleBrown, 10f);

            var rbState1 = new RigidBodyState
            {
                Mass = 20,
                InitialTransform = Matrix4x4.Translation(new Vector3(-15, 10, 15)),
                Restitution = 0f,
                Friction = 0.9f,
                IsStatic = true,
            };
            var rbState2 = new RigidBodyState
            {
                Mass = 50,
                InitialTransform = Matrix4x4.Translation(new Vector3(-20, 10, 15)),
                Restitution = 0.95f,
                Friction = 0.5f,
            };

            ColliderData jsphere1 = new(rbState1, jsphere1Model);
            ColliderData jsphere2 = new(rbState2, jsphere2Model);

            var wiredSphere = Line3D.CreateSphere(Vector3.Zero, 0.5f, slices * 2, stacks * 2);
            jsphere1.Lines = [.. wiredSphere];
            jsphere2.Lines = [.. wiredSphere];

            colliders.Add(jsphere1);
            colliders.Add(jsphere2);

            //Material end-points: fixed to the body surface, they rotate with the sphere
            var endPointOne = new BodyEndPoint(jsphere1.PhysicsObject.RigidBody, Vector3.Down * 0.5f);
            var endPointTwo = new BodyEndPoint(jsphere2.PhysicsObject.RigidBody, Vector3.Up * 0.5f);
            joint = new Joint(endPointOne, endPointTwo, 2f);

            contactGenerators.Add(joint);
        }
        private async Task InitializeRod()
        {
            var mat = MaterialBlinnPhongContent.Default;
            mat.EmissiveColor = Color.White;

            int slices = 16;
            int stacks = 8;
            var sphere = GeometryUtil.CreateSphere(Topology.TriangleList, 0.5f, slices, stacks);

            var desc = new ModelDescription()
            {
                Content = ContentDescription.FromContentData(sphere, mat),
                ColliderType = ColliderTypes.Spheric,
            };

            var rsphere1Model = await AddComponent<Model, ModelDescription>("rsphere1", "rsphere1", desc);
            var rsphere2Model = await AddComponent<Model, ModelDescription>("rsphere2", "rsphere2", desc);

            rsphere1Model.TintColor = Color4.AdjustSaturation(Color.DarkCyan, 10f);
            rsphere2Model.TintColor = Color4.AdjustSaturation(Color.AntiqueWhite, 10f);

            var rbState1 = new RigidBodyState
            {
                Mass = 20,
                InitialTransform = Matrix4x4.Translation(new Vector3(15, 10, 15)),
                Restitution = 0f,
                Friction = 0.9f,
                IsStatic = true,
            };
            var rbState2 = new RigidBodyState
            {
                Mass = 50,
                InitialTransform = Matrix4x4.Translation(new Vector3(20, 10, 15)),
                Restitution = 0.95f,
                Friction = 0.5f,
            };

            ColliderData rsphere1 = new(rbState1, rsphere1Model);
            ColliderData rsphere2 = new(rbState2, rsphere2Model);

            var wiredSphere = Line3D.CreateSphere(Vector3.Zero, 0.5f, slices * 2, stacks * 2);
            rsphere1.Lines = [.. wiredSphere];
            rsphere2.Lines = [.. wiredSphere];

            colliders.Add(rsphere1);
            colliders.Add(rsphere2);

            //Material end-points: fixed to the body surface, they rotate with the sphere
            var endPointOne = new BodyEndPoint(rsphere1.PhysicsObject.RigidBody, Vector3.Down * 0.5f);
            var endPointTwo = new BodyEndPoint(rsphere2.PhysicsObject.RigidBody, Vector3.Up * 0.5f);
            rod = new Rod(endPointOne, endPointTwo, 2f, 0.0001f);

            contactGenerators.Add(rod);
        }
        private async Task InitializeSpring1()
        {
            var mat = MaterialBlinnPhongContent.Default;
            mat.EmissiveColor = Color.White;

            int slices = 16;
            int stacks = 8;
            var sphere = GeometryUtil.CreateSphere(Topology.TriangleList, 0.5f, slices, stacks);

            var desc = new ModelDescription()
            {
                Content = ContentDescription.FromContentData(sphere, mat),
                ColliderType = ColliderTypes.Spheric,
            };

            var ssphere1Model = await AddComponent<Model, ModelDescription>("ssphere1.1", "ssphere1.1", desc);
            var ssphere2Model = await AddComponent<Model, ModelDescription>("ssphere1.2", "ssphere1.2", desc);

            ssphere1Model.TintColor = Color4.AdjustSaturation(Color.DarkOliveGreen, 10f);
            ssphere2Model.TintColor = Color4.AdjustSaturation(Color.LemonChiffon, 10f);

            var rbState1 = new RigidBodyState
            {
                Mass = 20,
                InitialTransform = Matrix4x4.Translation(new Vector3(-15, 10, -15)),
                Restitution = 0f,
                Friction = 0.9f,
                IsStatic = true,
            };
            var rbState2 = new RigidBodyState
            {
                Mass = 5,
                InitialTransform = Matrix4x4.Translation(new Vector3(-20, 10, -15)),
                Restitution = 0.95f,
                Friction = 0.5f,
            };

            ColliderData ssphere1 = new(rbState1, ssphere1Model);
            ColliderData ssphere2 = new(rbState2, ssphere2Model);

            var wiredSphere = Line3D.CreateSphere(Vector3.Zero, 0.5f, slices * 2, stacks * 2);
            ssphere1.Lines = [.. wiredSphere];
            ssphere2.Lines = [.. wiredSphere];

            colliders.Add(ssphere1);
            colliders.Add(ssphere2);

            //Material end-points: fixed to the body surface, they rotate with the sphere
            var endPointSource = new BodyEndPoint(ssphere1.PhysicsObject.RigidBody, Vector3.Down * 0.5f);
            var endPointTarget = new BodyEndPoint(ssphere2.PhysicsObject.RigidBody, Vector3.Up * 0.5f);

            //The spring starts stretched: the dynamic sphere is pulled toward the anchor and oscillates
            spring1 = new Spring(endPointSource, endPointTarget, 100f, 3f, 0.1f);

            simulator.AddLocalForce(spring1);
        }
        private async Task InitializeSpring2()
        {
            var mat = MaterialBlinnPhongContent.Default;
            mat.EmissiveColor = Color.White;

            int slices = 16;
            int stacks = 8;
            var sphere = GeometryUtil.CreateSphere(Topology.TriangleList, 0.5f, slices, stacks);

            var desc = new ModelDescription()
            {
                Content = ContentDescription.FromContentData(sphere, mat),
                ColliderType = ColliderTypes.Spheric,
            };

            var ssphere1Model = await AddComponent<Model, ModelDescription>("ssphere2.1", "ssphere2.1", desc);
            var ssphere2Model = await AddComponent<Model, ModelDescription>("ssphere2.2", "ssphere2.2", desc);

            ssphere1Model.TintColor = Color4.AdjustSaturation(Color.DarkOliveGreen, 10f);
            ssphere2Model.TintColor = Color4.AdjustSaturation(Color.LemonChiffon, 10f);

            var rbState1 = new RigidBodyState
            {
                Mass = 20,
                InitialTransform = Matrix4x4.Translation(new Vector3(15, 10, -15)),
                Restitution = 0f,
                Friction = 0.9f,
                IsStatic = true,
            };
            var rbState2 = new RigidBodyState
            {
                Mass = 5,
                InitialTransform = Matrix4x4.Translation(new Vector3(20, 10, -15)),
                Restitution = 0.95f,
                Friction = 0.5f,
            };

            ColliderData ssphere1 = new(rbState1, ssphere1Model);
            ColliderData ssphere2 = new(rbState2, ssphere2Model);

            var wiredSphere = Line3D.CreateSphere(Vector3.Zero, 0.5f, slices * 2, stacks * 2);
            ssphere1.Lines = [.. wiredSphere];
            ssphere2.Lines = [.. wiredSphere];

            colliders.Add(ssphere1);
            colliders.Add(ssphere2);

            //Material end-points: fixed to the body surface, they rotate with the sphere
            var endPointSource = new BodyEndPoint(ssphere1.PhysicsObject.RigidBody, Vector3.Down * 0.5f);
            var endPointTarget = new BodyEndPoint(ssphere2.PhysicsObject.RigidBody, Vector3.Up * 0.5f);

            //The spring starts stretched: the dynamic sphere is pulled toward the anchor and oscillates
            spring2 = new Spring(endPointSource, endPointTarget, 100f, 3f, 0.1f);

            simulator.AddLocalForce(spring2);
        }

        private async Task CreateCollider(string componentName, int index, ColliderTypes colliderType, GeometryDescriptor geo, IEnumerable<Line3D> wired)
        {
            var mat = MaterialBlinnPhongContent.Default;
            mat.EmissiveColor = Color.White;

            var desc = new ModelDescription()
            {
                Content = ContentDescription.FromContentData(geo, mat),
                ColliderType = colliderType,
            };

            var model = await AddComponent<Model, ModelDescription>(componentName, componentName, desc);
            model.TintColor = Color4.IntToCol(index * 10, 255);

            var rbState = new RigidBodyState
            {
                Mass = 15,
                InitialTransform = Matrix4x4.Translation(Vector3.Up * (10f + (index * 2f))),
                Restitution = 0.95f,
                Friction = 0.5f,
            };

            ColliderData collider = new(rbState, model)
            {
                Lines = wired
            };

            colliders.Add(collider);
        }
        private async Task InitializeSpheres()
        {
            var mat = MaterialBlinnPhongContent.Default;
            mat.EmissiveColor = Color.White;

            int slices = 16;
            int stacks = 16;
            var geo = GeometryUtil.CreateSphere(Topology.TriangleList, 2f, slices, stacks);
            var wired = Line3D.CreateSphere(Vector3.Zero, 2f, slices * 2, stacks * 2);

            await CreateCollider("sphere1", 0, ColliderTypes.Spheric, geo, wired);
            await CreateCollider("sphere2", 1, ColliderTypes.Spheric, geo, wired);
        }
        private async Task InitializeBoxes()
        {
            var geo = GeometryUtil.CreateBox(Topology.TriangleList, 2f, 2f, 2f);
            var wired = Line3D.CreateBox(Vector3.Zero, 2f, 2f, 2f);

            await CreateCollider("box1", 2, ColliderTypes.Box, geo, wired);
            await CreateCollider("box2", 3, ColliderTypes.Box, geo, wired);
        }
        private async Task InitializeCones()
        {
            int slices = 16;
            var geo = GeometryUtil.CreateConeBaseRadius(Topology.TriangleList, 1f, 2f, slices);
            var wired = Line3D.CreateConeBaseRadius(1f, 2f, slices);

            await CreateCollider("cone1", 4, ColliderTypes.Mesh, geo, wired);
            await CreateCollider("cone2", 5, ColliderTypes.Mesh, geo, wired);
        }
        private async Task InitializeFrustums()
        {
            var view = Matrix4x4.LookAtLH(Vector3.Zero, Vector3.Down, Vector3.ForwardLH);
            var proj = Matrix4x4.PerspectiveFovLH(MathUtils.PiOver4, 1, 2, 4);
            var bFrustum = new BoundingFrustum(view * proj);
            var geo = GeometryUtil.CreateFrustum(Topology.TriangleList, bFrustum);
            var wired = Line3D.CreateFrustum(bFrustum);

            await CreateCollider("frustum1", 6, ColliderTypes.Mesh, geo, wired);
            await CreateCollider("frustum2", 7, ColliderTypes.Mesh, geo, wired);
        }
        private async Task InitializeTetrahedrons()
        {
            var geo = GeometryUtil.CreateTetrahedron(Topology.TriangleList, Vector3.Zero, 2, 2, 2);
            var wired = Line3D.CreateTetrahedron(Vector3.Zero, 2, 2, 2);

            await CreateCollider("tetrahedron1", 8, ColliderTypes.Mesh, geo, wired);
            await CreateCollider("tetrahedron2", 9, ColliderTypes.Mesh, geo, wired);
        }
        private async Task InitializeOctahedrons()
        {
            var geo = GeometryUtil.CreateOctahedron(Topology.TriangleList, Vector3.Zero, 2f, 2f, 2f);
            var wired = Line3D.CreateOctahedron(Vector3.Zero, 2f, 2f, 2f);

            await CreateCollider("octahedron1", 18, ColliderTypes.Mesh, geo, wired);
            await CreateCollider("octahedron2", 19, ColliderTypes.Mesh, geo, wired);
        }
        private async Task InitializeIcosahedrons()
        {
            var geo = GeometryUtil.CreateIcosahedron(Topology.TriangleList, Vector3.Zero, 2f, 2f, 2f);
            var wired = Line3D.CreateIcosahedron(Vector3.Zero, 2f, 2f, 2f);

            await CreateCollider("icosahedron1", 20, ColliderTypes.Mesh, geo, wired);
            await CreateCollider("icosahedron2", 21, ColliderTypes.Mesh, geo, wired);
        }
        private async Task InitializeDodecaedrons()
        {
            var geo = GeometryUtil.CreateDodecahedron(Topology.TriangleList, Vector3.Zero, 2f, 2f, 2f);
            var wired = Line3D.CreateDodecahedron(Vector3.Zero, 2f, 2f, 2f);

            await CreateCollider("dodecahedron1", 16, ColliderTypes.Mesh, geo, wired);
            await CreateCollider("dodecahedron2", 17, ColliderTypes.Mesh, geo, wired);
        }
        private async Task InitializePyramids()
        {
            var geo = GeometryUtil.CreatePyramid(Topology.TriangleList, Vector3.Zero, 2f, 2f, 2f);
            var wired = Line3D.CreatePyramid(Vector3.Zero, 2f, 2f, 2f);

            await CreateCollider("pyramid1", 14, ColliderTypes.Mesh, geo, wired);
            await CreateCollider("pyramid2", 15, ColliderTypes.Mesh, geo, wired);
        }
        private async Task InitializeCylinders()
        {
            float radius = 2f;
            float height = 4f;
            Vector3 center = Vector3.Zero;
            int sliceCount = 16;
            var geo = GeometryUtil.CreateCylinder(Topology.TriangleList, center, radius, height, sliceCount);
            var wired = Line3D.CreateCylinder(center, radius, height, sliceCount);

            await CreateCollider("cylinder1", 10, ColliderTypes.Cylinder, geo, wired);
            await CreateCollider("cylinder2", 11, ColliderTypes.Cylinder, geo, wired);
        }
        private async Task InitializeCapsules()
        {
            float radius = 2f;
            float height = 8f;
            Vector3 center = Vector3.Zero;
            int sliceCount = 16;
            int stackCount = 8;
            var geo = GeometryUtil.CreateCapsule(Topology.TriangleList, center, radius, height, sliceCount, stackCount);
            var wired = Line3D.CreateCapsule(center, radius, height, sliceCount, stackCount);

            await CreateCollider("capsule1", 12, ColliderTypes.Capsule, geo, wired);
            await CreateCollider("capsule2", 13, ColliderTypes.Capsule, geo, wired);
        }

        private void InitializeComponentsCompleted(LoadResourcesResult res)
        {
            if (!res.Completed)
            {
                var exList = res.GetExceptions();
                foreach (var ex in exList)
                {
                    Game.Logger.WriteError(this, ex);
                }

                Game.Exit();
            }

            UpdateLayout();

            Camera.Goto(new Vector3(120, 40, 75));
            Camera.LookTo(Vector3.Zero);
            Camera.FarPlaneDistance = 300;

            colliders.ToList().ForEach(c =>
            {
                c.Initialize();
                simulator.AddPhysicsObject(c.PhysicsObject);
                Lights.Add(c.Light);
            });

            simulator.AddContactGenerators(contactGenerators);

            gameReady = true;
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

            UpdateInputCamera(gameTime);
            UpdateInputBodies();

            UpdateStateBodies(gameTime);

            UpdateText();

            if (runtimeText.IsWriteError)
            {
                // Reintentar, registrar, o salir de la ejecución
                Game.Logger.WriteError(this, $"Componente sucio: {runtimeText.WriteError}");
            }
        }
        private void UpdateInputCamera(IGameTime gameTime)
        {
            if (Game.Input.MouseButtonPressed(MouseButtons.Right))
            {
                Camera.RotateMouse(
                    Game.GameTime,
                    Game.Input.MouseXDelta,
                    Game.Input.MouseYDelta);
            }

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
                Vector3 fwd = new(Camera.Forward.X, 0, Camera.Forward.Z);
                fwd.Normalize();
                Camera.Move(gameTime, fwd, Game.Input.ShiftPressed);
            }

            if (Game.Input.KeyPressed(Keys.S))
            {
                Vector3 bwd = new(Camera.Backward.X, 0, Camera.Backward.Z);
                bwd.Normalize();
                Camera.Move(gameTime, bwd, Game.Input.ShiftPressed);
            }

            if (Game.Input.KeyPressed(Keys.C))
            {
                Camera.MoveDown(gameTime, Game.Input.ShiftPressed);
            }

            if (Game.Input.KeyPressed(Keys.Space))
            {
                Camera.MoveUp(gameTime, Game.Input.ShiftPressed);
            }

            if (Game.Input.MouseButtonJustReleased(MouseButtons.Left))
            {
                GenerateExplosion(GetPickingRay(), Game.Input.ShiftPressed);
            }
        }
        private void UpdateInputBodies()
        {
            if (Game.Input.KeyJustReleased(Keys.Tab))
            {
                colliders.ToList().ForEach(c =>
                {
                    c.Reset();
                });
            }

            if (Game.Input.KeyJustReleased(Keys.D1))
            {
                colliders.ElementAtOrDefault(0)?.Reset();
            }
            if (Game.Input.KeyJustReleased(Keys.D2))
            {
                colliders.ElementAtOrDefault(1)?.Reset();
            }
            if (Game.Input.KeyJustReleased(Keys.D3))
            {
                colliders.ElementAtOrDefault(2)?.Reset();
            }
            if (Game.Input.KeyJustReleased(Keys.D4))
            {
                colliders.ElementAtOrDefault(3)?.Reset();
            }
            if (Game.Input.KeyJustReleased(Keys.D5))
            {
                colliders.ElementAtOrDefault(4)?.Reset();
            }
            if (Game.Input.KeyJustReleased(Keys.D6))
            {
                colliders.ElementAtOrDefault(5)?.Reset();
            }
        }
        private void UpdateStateBodies(IGameTime gameTime)
        {
            lineDrawer.Clear();

            simulator.Update(gameTime);

            float elapsed = gameTime.ElapsedSeconds;

            colliders.ToList().ForEach(c =>
            {
                c.UpdateBodyState(elapsed, bodyTime / simulator.Velocity, bodyDistance);
                c.SetLines(lineDrawer);
            });

            var lJoint = new Line3D(joint.One.PositionWorld, joint.Two.PositionWorld);
            var rJoint = new Line3D(rod.One.PositionWorld, rod.Two.PositionWorld);
            lineDrawer.AddPrimitives(Color.White, [lJoint, rJoint]);

            //The spring line shows the elastic connection between the anchor and the dynamic sphere
            var lSpring1 = new Line3D(spring1.Source.PositionWorld, spring1.Target.PositionWorld);
            var lSpring2 = new Line3D(spring2.Source.PositionWorld, spring2.Target.PositionWorld);
            lineDrawer.AddPrimitives(Color.LimeGreen, [lSpring1, lSpring2]);

            //Mark the end-points with small spheres so their exact position is visible
            List<Line3D> markers = [];
            foreach (var endPoint in new IContactEndPoint[] { joint.One, joint.Two, rod.One, rod.Two, spring1.Source, spring1.Target, spring2.Source, spring2.Target })
            {
                markers.AddRange(Line3D.Transform(endPointMarker, Matrix4x4.Translation(endPoint.PositionWorld)));
            }
            lineDrawer.AddPrimitives(Color.Yellow, markers);
        }
        private void UpdateText()
        {
            runtimeText.Text = $"Explosion time: {MathF.Round(lastExplosion?.TotalElapsedTime ?? 0, 2)}; Phase: {lastExplosion?.CurrentPhase}; Active: {lastExplosion?.IsActive}";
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
            info.SetPosition(new Vector2(5, runtimeText.Top + runtimeText.Height + 3));

            panel.Width = Game.Form.RenderWidth;
            panel.Height = info.Top + info.Height + 3;
        }

        private void GenerateExplosion(PickingRay pickingRay, bool big)
        {
            if (!this.PickNearest<Triangle>(in pickingRay, SceneObjectUsages.None, out var p))
            {
                return;
            }

            var explosionTmp = big ? bigExplosionTemplate : explosionTemplate;
            lastExplosion = new Explosion(p.PickingResult.Position, explosionTmp);

            simulator.AddGlobalForce(lastExplosion);
        }
    }
}
