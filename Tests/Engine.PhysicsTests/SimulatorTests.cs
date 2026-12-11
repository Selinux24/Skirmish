using Engine.Mathematics;
using Engine.Physics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace Engine.PhysicsTests
{
    [ExcludeFromCodeCoverage]
    [TestClass()]
    public class SimulatorTests
    {
        private static Simulator CreateSimulator(int itemsPerNode = 8)
        {
            var worldBounds = new BoundingBox(new Vector3(-100, -100, -100), new Vector3(100, 100, 100));
            return new Simulator(worldBounds, itemsPerNode);
        }

        private static FakePhysicsObject CreateObject(float mass = 1f, Vector3 position = default)
        {
            return new FakePhysicsObject(mass, position);
        }

        private class FakePhysicsObject : IPhysicsObject
        {
            public FakePhysicsObject(float mass, Vector3 position)
            {
                RigidBody = new RigidBody(new RigidBodyState
                {
                    Mass = mass,
                    InitialTransform = Matrix4x4.Translation(position),
                });
            }

            public IRigidBody RigidBody { get; }
            public ICollider[] Colliders => [];
            public int UpdateCount { get; private set; }

            public bool BroadPhaseTest(IPhysicsObject obj)
            {
                return false;
            }

            public ICullingVolume GetBroadPhaseBounds()
            {
                return new IntersectionVolumeSphere(new BoundingSphere(RigidBody.Position, 0.5f));
            }

            public ICollider[] GetBroadPhaseColliders(IPhysicsObject obj)
            {
                return [];
            }

            public void Update()
            {
                UpdateCount++;
            }

            public void Reset(Matrix4x4 transform)
            {
            }

            public void Reset(Vector3 position, Quaternion rotation)
            {
            }
        }

        private class FakeGameTime : IGameTime
        {
            public float ElapsedSeconds { get; set; }
            public float TotalSeconds { get; set; }

            public TimeSpan ElapsedTime => TimeSpan.FromSeconds(ElapsedSeconds);
            public TimeSpan TotalTime => TimeSpan.FromSeconds(TotalSeconds);
            public float ElapsedMilliseconds => ElapsedSeconds * 1000f;
            public float TotalMilliseconds => TotalSeconds * 1000f;
            public long Ticks => (long)(TotalSeconds * TimeSpan.TicksPerSecond);
            public bool Paused => false;

            public void Start() { }
            public void Reset(long ticks = 0) { }
            public void Pause() { }
            public void Resume() { }
            public void Update() { }
        }

        private class RecordingGlobalForceGenerator : IGlobalForceGenerator
        {
            public bool IsActive { get; set; } = true;
            public int UpdateForceCalls { get; private set; }
            public int ApplyForceCalls { get; private set; }
            public float TotalTime { get; private set; }

            public void ApplyForce(IRigidBody rigidBody)
            {
                ApplyForceCalls++;
                rigidBody?.AddForceAtPoint(new Vector3(0, 100f, 0), rigidBody.Position);
            }

            public void UpdateForce(float time)
            {
                UpdateForceCalls++;
                TotalTime += time;
            }
        }

        private class RecordingLocalForceGenerator : ILocalForceGenerator
        {
            public IContactEndPoint Source => null;
            public IContactEndPoint Target => null;
            public bool IsActive { get; set; } = true;
            public int UpdateForceCalls { get; private set; }

            public void UpdateForce(float time)
            {
                UpdateForceCalls++;
            }
        }

        private class RecordingContactGenerator : IContactGenerator
        {
            public IContactEndPoint One { get; set; }
            public IContactEndPoint Two { get; set; }
            public bool IsActive { get; set; } = true;
            public int AddContactCalls { get; private set; }

            public bool AddContact(ContactResolver contactData, int limit)
            {
                AddContactCalls++;
                return false;
            }
        }

        [TestMethod()]
        public void Simulator_InitialState_CountersAreZero()
        {
            var simulator = CreateSimulator();

            Assert.AreEqual(0, simulator.PhysicsObjectsCount);
            Assert.AreEqual(0, simulator.GlobalForcesCount);
            Assert.AreEqual(0, simulator.LocalForcesCount);
            Assert.AreEqual(0, simulator.ContactGeneratorsCount);
            Assert.AreEqual(1f, simulator.Velocity);
            Assert.AreEqual(24, simulator.SimulationIterations);
        }

        [TestMethod()]
        public void Simulator_AddPhysicsObject_IncreasesCount()
        {
            var simulator = CreateSimulator();
            var obj = CreateObject();

            simulator.AddPhysicsObject(obj);

            Assert.AreEqual(1, simulator.PhysicsObjectsCount);
            Assert.AreEqual(1, simulator.GetPhysicsObjects().Count());
            Assert.AreEqual(obj, simulator.GetPhysicsObjects().First());
        }

        [TestMethod()]
        public void Simulator_AddPhysicsObject_Null_IsIgnored()
        {
            var simulator = CreateSimulator();

            simulator.AddPhysicsObject(null);

            Assert.AreEqual(0, simulator.PhysicsObjectsCount);
        }

        [TestMethod()]
        public void Simulator_AddPhysicsObject_Duplicate_IsIgnored()
        {
            var simulator = CreateSimulator();
            var obj = CreateObject();

            simulator.AddPhysicsObject(obj);
            simulator.AddPhysicsObject(obj);

            Assert.AreEqual(1, simulator.PhysicsObjectsCount);
        }

        [TestMethod()]
        public void Simulator_AddPhysicsObjects_List_IgnoresNullsAndDuplicates()
        {
            var simulator = CreateSimulator();
            var obj1 = CreateObject();
            var obj2 = CreateObject();

            simulator.AddPhysicsObjects(null);
            Assert.AreEqual(0, simulator.PhysicsObjectsCount);

            simulator.AddPhysicsObjects(new IPhysicsObject[0]);
            Assert.AreEqual(0, simulator.PhysicsObjectsCount);

            simulator.AddPhysicsObjects(new IPhysicsObject[] { obj1, null, obj1, obj2 });
            Assert.AreEqual(2, simulator.PhysicsObjectsCount);
        }

        [TestMethod()]
        public void Simulator_AddPhysicsObject_KeepsObjectsSortedByMassAscending()
        {
            var simulator = CreateSimulator();
            var heavy = CreateObject(5f);
            var light = CreateObject(1f);
            var heaviest = CreateObject(10f);

            simulator.AddPhysicsObject(heavy);
            simulator.AddPhysicsObject(light);
            simulator.AddPhysicsObject(heaviest);

            var order = simulator.GetPhysicsObjects().Select(o => o.RigidBody.Mass).ToArray();
            CollectionAssert.AreEqual(new[] { 1f, 5f, 10f }, order);
        }

        [TestMethod()]
        public void Simulator_RemovePhysicsObject_DecreasesCount()
        {
            var simulator = CreateSimulator();
            var obj = CreateObject();
            simulator.AddPhysicsObject(obj);

            simulator.RemovePhysicsObject(obj);
            Assert.AreEqual(0, simulator.PhysicsObjectsCount);

            // Removing again (or an unknown object) is a no-op
            simulator.RemovePhysicsObject(obj);
            simulator.RemovePhysicsObject(null);
            Assert.AreEqual(0, simulator.PhysicsObjectsCount);
        }

        [TestMethod()]
        public void Simulator_ClearPhysicsObjects_EmptiesList()
        {
            var simulator = CreateSimulator();
            simulator.AddPhysicsObject(CreateObject());
            simulator.AddPhysicsObject(CreateObject());

            simulator.ClearPhysicsObjects();

            Assert.AreEqual(0, simulator.PhysicsObjectsCount);
            Assert.AreEqual(0, simulator.GetPhysicsObjects().Count());
        }

        [TestMethod()]
        public void Simulator_GlobalForces_Management()
        {
            var simulator = CreateSimulator();
            var generator = new RecordingGlobalForceGenerator();

            simulator.AddGlobalForce(null);
            Assert.AreEqual(0, simulator.GlobalForcesCount);

            simulator.AddGlobalForce(generator);
            simulator.AddGlobalForce(generator);
            Assert.AreEqual(1, simulator.GlobalForcesCount);
            Assert.AreEqual(generator, simulator.GetGlobalForces().Single());

            simulator.RemoveGlobalForce(generator);
            Assert.AreEqual(0, simulator.GlobalForcesCount);

            // Removing again (or null) is a no-op
            simulator.RemoveGlobalForce(generator);
            simulator.RemoveGlobalForce(null);
            Assert.AreEqual(0, simulator.GlobalForcesCount);

            simulator.AddGlobalForces(new IGlobalForceGenerator[] { generator });
            Assert.AreEqual(1, simulator.GlobalForcesCount);

            // Null and empty lists are ignored
            simulator.AddGlobalForces(null);
            simulator.AddGlobalForces(new IGlobalForceGenerator[0]);
            Assert.AreEqual(1, simulator.GlobalForcesCount);

            simulator.ClearGlobalForces();
            Assert.AreEqual(0, simulator.GlobalForcesCount);
        }

        [TestMethod()]
        public void Simulator_LocalForces_Management()
        {
            var simulator = CreateSimulator();
            var generator = new RecordingLocalForceGenerator();

            simulator.AddLocalForce(null);
            Assert.AreEqual(0, simulator.LocalForcesCount);

            simulator.AddLocalForce(generator);
            simulator.AddLocalForce(generator);
            Assert.AreEqual(1, simulator.LocalForcesCount);
            Assert.AreEqual(generator, simulator.GetLocalForces().Single());

            simulator.RemoveLocalForce(generator);
            Assert.AreEqual(0, simulator.LocalForcesCount);

            // Removing again (or null) is a no-op
            simulator.RemoveLocalForce(generator);
            simulator.RemoveLocalForce(null);
            Assert.AreEqual(0, simulator.LocalForcesCount);

            simulator.AddLocalForces(new ILocalForceGenerator[] { generator });
            Assert.AreEqual(1, simulator.LocalForcesCount);

            // Null and empty lists are ignored
            simulator.AddLocalForces(null);
            simulator.AddLocalForces(new ILocalForceGenerator[0]);
            Assert.AreEqual(1, simulator.LocalForcesCount);

            simulator.ClearLocalForces();
            Assert.AreEqual(0, simulator.LocalForcesCount);
        }

        [TestMethod()]
        public void Simulator_ContactGenerators_Management()
        {
            var simulator = CreateSimulator();
            var generator = new RecordingContactGenerator();

            simulator.AddContactGenerator(null);
            Assert.AreEqual(0, simulator.ContactGeneratorsCount);

            simulator.AddContactGenerator(generator);
            simulator.AddContactGenerator(generator);
            Assert.AreEqual(1, simulator.ContactGeneratorsCount);
            Assert.AreEqual(generator, simulator.GetContactGenerators().Single());

            simulator.RemoveContactGenerator(generator);
            Assert.AreEqual(0, simulator.ContactGeneratorsCount);

            // Removing again (or null) is a no-op
            simulator.RemoveContactGenerator(generator);
            simulator.RemoveContactGenerator(null);
            Assert.AreEqual(0, simulator.ContactGeneratorsCount);

            simulator.AddContactGenerators(new IContactGenerator[] { generator });
            Assert.AreEqual(1, simulator.ContactGeneratorsCount);

            // Null and empty lists are ignored
            simulator.AddContactGenerators(null);
            simulator.AddContactGenerators(new IContactGenerator[0]);
            Assert.AreEqual(1, simulator.ContactGeneratorsCount);

            simulator.ClearContactGenerators();
            Assert.AreEqual(0, simulator.ContactGeneratorsCount);
        }

        [TestMethod()]
        public void Simulator_Update_ZeroElapsed_DoesNotRun()
        {
            var simulator = CreateSimulator();
            var obj = CreateObject();
            var globalForce = new RecordingGlobalForceGenerator();
            var localForce = new RecordingLocalForceGenerator();
            var contactGen = new RecordingContactGenerator();
            simulator.AddPhysicsObject(obj);
            simulator.AddGlobalForce(globalForce);
            simulator.AddLocalForce(localForce);
            simulator.AddContactGenerator(contactGen);

            simulator.Update(new FakeGameTime { ElapsedSeconds = 0f });

            Assert.AreEqual(0, obj.UpdateCount);
            Assert.AreEqual(0, globalForce.UpdateForceCalls);
            Assert.AreEqual(0, globalForce.ApplyForceCalls);
            Assert.AreEqual(0, localForce.UpdateForceCalls);
            Assert.AreEqual(0, contactGen.AddContactCalls);

            // Clean does not run on a zero elapsed frame: generators are kept even if inactive
            simulator.AddGlobalForce(new RecordingGlobalForceGenerator { IsActive = false });
            simulator.Update(new FakeGameTime { ElapsedSeconds = 0f });
            Assert.AreEqual(2, simulator.GlobalForcesCount);
        }

        [TestMethod()]
        public void Simulator_Update_GlobalForce_IsAppliedToBodies()
        {
            var simulator = CreateSimulator();
            simulator.SimulationIterations = 1;
            var obj = CreateObject();
            var generator = new RecordingGlobalForceGenerator();
            simulator.AddPhysicsObject(obj);
            simulator.AddGlobalForce(generator);

            simulator.Update(new FakeGameTime { ElapsedSeconds = 1f / 60f });

            // One UpdateForce per iteration and one ApplyForce per physics object
            Assert.AreEqual(1, generator.UpdateForceCalls);
            Assert.AreEqual(1, generator.ApplyForceCalls);

            // The applied upward force overcomes the default gravity: body moves up
            Assert.IsGreaterThan(0f, obj.RigidBody.LinearVelocity.Y);
            Assert.IsGreaterThan(0f, obj.RigidBody.Position.Y);
        }

        [TestMethod()]
        public void Simulator_Update_RunsOneIterationPerSimulationIterations()
        {
            var simulator = CreateSimulator();
            simulator.SimulationIterations = 3;
            var obj = CreateObject();
            var globalForce = new RecordingGlobalForceGenerator();
            var localForce = new RecordingLocalForceGenerator();
            simulator.AddPhysicsObject(obj);
            simulator.AddGlobalForce(globalForce);
            simulator.AddLocalForce(localForce);

            simulator.Update(new FakeGameTime { ElapsedSeconds = 1f / 60f });

            Assert.AreEqual(3, globalForce.UpdateForceCalls);
            Assert.AreEqual(3, localForce.UpdateForceCalls);
            Assert.AreEqual(3, obj.UpdateCount);
        }

        [TestMethod()]
        public void Simulator_Update_Velocity_ScalesElapsedTime()
        {
            var simulator = CreateSimulator();
            simulator.SimulationIterations = 1;
            simulator.Velocity = 2f;
            var globalForce = new RecordingGlobalForceGenerator();
            simulator.AddGlobalForce(globalForce);

            simulator.Update(new FakeGameTime { ElapsedSeconds = 0.5f });

            // Total simulated time is elapsed * velocity, distributed across iterations
            Assert.AreEqual(1f, globalForce.TotalTime, 1e-4f);
        }

        [TestMethod()]
        public void Simulator_Update_ZeroIterations_IsClampedToOne()
        {
            var simulator = CreateSimulator();
            simulator.SimulationIterations = 0;
            var globalForce = new RecordingGlobalForceGenerator();
            simulator.AddGlobalForce(globalForce);

            simulator.Update(new FakeGameTime { ElapsedSeconds = 1f / 60f });

            Assert.AreEqual(1, globalForce.UpdateForceCalls);
        }

        [TestMethod()]
        public void Simulator_Update_IterationsAboveMaximum_IsClamped()
        {
            var simulator = CreateSimulator();
            simulator.SimulationIterations = 1000;
            var globalForce = new RecordingGlobalForceGenerator();
            simulator.AddGlobalForce(globalForce);

            simulator.Update(new FakeGameTime { ElapsedSeconds = 1f / 60f });

            Assert.AreEqual(Simulator.MaximumSimulationIterations, globalForce.UpdateForceCalls);
        }

        [TestMethod()]
        public void Simulator_Update_RemovesInactiveGenerators()
        {
            var simulator = CreateSimulator();
            simulator.SimulationIterations = 1;
            var activeGenerator = new RecordingGlobalForceGenerator();
            var inactiveGlobal = new RecordingGlobalForceGenerator { IsActive = false };
            var inactiveLocal = new RecordingLocalForceGenerator { IsActive = false };
            var inactiveContact = new RecordingContactGenerator { IsActive = false };
            simulator.AddGlobalForce(activeGenerator);
            simulator.AddGlobalForce(inactiveGlobal);
            simulator.AddLocalForce(inactiveLocal);
            simulator.AddContactGenerator(inactiveContact);

            simulator.Update(new FakeGameTime { ElapsedSeconds = 1f / 60f });

            // Inactive generators are cleaned after the update; active ones are kept
            Assert.AreEqual(1, simulator.GlobalForcesCount);
            Assert.AreEqual(activeGenerator, simulator.GetGlobalForces().Single());
            Assert.AreEqual(0, simulator.LocalForcesCount);
            Assert.AreEqual(0, simulator.ContactGeneratorsCount);
        }
    }
}