using Engine;
using Engine.BuiltIn.Components.Models;
using Engine.Mathematics;
using Engine.Physics;
using Engine.Physics.Colliders;
using System;
using System.Linq;

namespace PhysicsSamples.ScenePhysics
{
    /// <summary>
    /// Physics object
    /// </summary>
    public class PhysicsObject : IPhysicsObject
    {
        /// <summary>
        /// Colliders
        /// </summary>
        private readonly ICollider[] colliders;

        /// <inheritdoc/>
        public IRigidBody RigidBody { get; private set; }
        /// <inheritdoc/>
        public ICollider[] Colliders { get => colliders; }
        /// <summary>
        /// Model
        /// </summary>
        public Model Model { get; private set; }

        private static ConvexMeshCollider CollisionTriangleSoupFromModel(Model model)
        {
            var tris = model.GetGeometry(true).ToArray();
            var inv = Matrix4x4.Invert(model.Manipulator.GlobalTransform);
            Triangle.Transform(tris, in inv, tris);

            return new ConvexMeshCollider(tris);
        }
        private static BoxCollider CollisionBoxFromModel(Model model)
        {
            return new BoxCollider(model.GetOrientedBoundingBox(true).Extents);
        }
        private static SphereCollider CollisionSphereFromModel(Model model)
        {
            return new SphereCollider(model.GetBoundingSphere(true).Radius);
        }
        private static CylinderCollider CollisionCylinderFromModel(Model model)
        {
            var extents = model.GetBoundingBox(true).Extents;

            return new CylinderCollider(extents.X, extents.Y * 2);
        }
        private static CapsuleCollider CollisionCapsuleFromModel(Model model)
        {
            var extents = model.GetBoundingBox(true).Extents;

            return new CapsuleCollider(extents.X, extents.Y * 2);
        }

        /// <summary>
        /// Constructor
        /// </summary>
        public PhysicsObject(Model model, IRigidBody rigidBody)
        {
            RigidBody = rigidBody ?? throw new ArgumentNullException(nameof(rigidBody), $"Physics object must have a rigid body.");
            Model = model ?? throw new ArgumentNullException(nameof(model), $"Physics object must have a model.");

            ICollider collider = model.ColliderType switch
            {
                ColliderTypes.Spheric => CollisionSphereFromModel(model),
                ColliderTypes.Box => CollisionBoxFromModel(model),
                ColliderTypes.Cylinder => CollisionCylinderFromModel(model),
                ColliderTypes.Capsule => CollisionCapsuleFromModel(model),
                ColliderTypes.Mesh => CollisionTriangleSoupFromModel(model),
                _ => CollisionSphereFromModel(model),
            };
            collider.Attach(rigidBody);

            colliders = [collider];
        }

        /// <inheritdoc/>
        public void Update()
        {
            if (RigidBody == null)
            {
                return;
            }

            if (Model == null)
            {
                return;
            }

            //The rigid body position tracks the collider center of mass, so the model origin must be
            //offset back to keep the visual mesh aligned with the physical solid
            var rotation = RigidBody.Rotation;
            var comOffset = Vector3.Transform(colliders[0].CenterOfMass, rotation);

            Model.Manipulator.SetRotation(rotation);
            Model.Manipulator.SetPosition(RigidBody.Position - comOffset);
        }
        /// <inheritdoc/>
        public bool BroadPhaseTest(IPhysicsObject obj)
        {
            if (obj == null)
            {
                return false;
            }

            return Model.Intersects(IntersectDetectionMode.Sphere, obj.GetBroadPhaseBounds());
        }
        /// <inheritdoc/>
        public ICollider[] GetBroadPhaseColliders(IPhysicsObject obj)
        {
            var cullingVolume = obj.GetBroadPhaseBounds();
            var collider = colliders[0];

            return Collision.Intersects(cullingVolume, (IntersectionVolumeSphere)collider.BoundingSphere) ? colliders : [];
        }
        /// <inheritdoc/>
        public ICullingVolume GetBroadPhaseBounds()
        {
            return Model.GetIntersectionVolume(IntersectDetectionMode.Sphere);
        }
        /// <inheritdoc/>
        public void Reset(Matrix4x4 transform)
        {
            RigidBody?.SetInitialState(transform);
        }
        /// <inheritdoc/>
        public void Reset(Vector3 position, Quaternion rotation)
        {
            RigidBody?.SetInitialState(position, rotation);
        }

        /// <inheritdoc/>
        public override string ToString()
        {
            return $"{Model}";
        }
    }
}
