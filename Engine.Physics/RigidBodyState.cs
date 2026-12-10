using Engine.Mathematics;

namespace Engine.Physics
{
    /// <summary>
    /// Rigid body state parameters
    /// </summary>
    public struct RigidBodyState
    {
        /// <summary> 
        /// Friction factor to add in all collisions
        /// </summary>
        public const float DefaultFriction = 0.9f;
        /// <summary> 
        /// Restitution factor to add on all collisions
        /// </summary>
        public const float DefaultRestitution = 0.001f;

        /// <summary>
        /// Mass
        /// </summary>
        public float Mass { get; set; } = 1f;
        /// <summary>
        /// Friction factor
        /// </summary>
        public float Friction { get; set; } = DefaultFriction;
        /// <summary>
        /// Restitution factor
        /// </summary>
        public float Restitution { get; set; } = DefaultRestitution;
        /// <summary>
        /// Initial transform
        /// </summary>
        public Matrix4x4 InitialTransform { get; set; } = Matrix4x4.Identity;
        /// <summary>
        /// Static body
        /// </summary>
        public bool IsStatic { get; set; } = false;

        /// <summary>
        /// Constructor
        /// </summary>
        public RigidBodyState()
        {

        }
    }
}
