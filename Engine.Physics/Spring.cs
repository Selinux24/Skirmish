using Engine.Mathematics;
using System;

namespace Engine.Physics
{
    /// <summary>
    /// Hookean spring force generator between two contact end-points
    /// </summary>
    /// <remarks>
    /// <para>
    /// The spring applies an axial force proportional to its deformation, following Hooke's law:
    /// <c>force = springConstant * (currentLength - restLength)</c>.
    /// When the distance between the end-points is greater than <c>restLength</c> (stretched),
    /// the end-points are pulled toward each other; when it is smaller (compressed), they are
    /// pushed apart. Forces are equal and opposite (Newton's third law) and are applied at each
    /// connection point, so they also produce torque when the connection points are offset from
    /// the body centers of mass.
    /// </para>
    /// <para>
    /// Register the spring with <c>Simulator.AddLocalForce</c>: its force is recomputed and
    /// accumulated every simulation iteration, before the bodies are integrated.
    /// </para>
    /// <para>
    /// Stability notes: the force is applied explicitly, so very large <c>springConstant</c> values
    /// combined with large simulation time steps can inject energy and make the simulation
    /// oscillate or explode. As a rule of thumb, keep <c>springConstant * dt * dt / reducedMass</c>
    /// well below 1 (reduced mass = <c>m1 * m2 / (m1 + m2)</c>), or add damping to bleed off energy.
    /// </para>
    /// </remarks>
    /// <param name="source">First spring end-point. Can be a <see cref="IContactEndPoint"/> attached to a rigid body or a <see cref="FixedEndPoint"/> for a fixed world anchor (in that case no reaction force can be applied)</param>
    /// <param name="target">Second spring end-point, symmetric to <paramref name="source"/></param>
    /// <param name="springConstant">Stiffness <c>k</c> (Hooke's law constant) in force units per unit of length (N/m in SI units). Positive values produce a restoring force; larger values mean a stiffer spring with faster, stronger oscillations. Use small values (below 1) for soft, lazy springs and large values (hundreds or more) for rigid ones. Values near zero produce a nearly inert spring. Negative values are allowed but invert the behavior (the end-points repel when stretched), which is rarely intended</param>
    /// <param name="restLength">Natural (rest) length of the spring in world units: the distance at which it exerts no force. Positive values behave as a normal spring; a value of zero produces a spring that always tries to collapse both end-points together</param>
    /// <param name="damping">Initial damping amount in the [0, 1] range (see <see cref="Damping"/>). Default is 0 (undamped)</param>
    public class Spring(IContactEndPoint source, IContactEndPoint target, float springConstant, float restLength, float damping = 0f) : ILocalForceGenerator
    {
        /// <summary>
        /// Spring constant (stiffness) in force units per unit of length
        /// </summary>
        private readonly float springConstant = springConstant;
        /// <summary>
        /// Length at which the spring is at rest and exerts no force
        /// </summary>
        private readonly float restLength = restLength;
        /// <summary>
        /// Damping amount in the [0, 1] range
        /// </summary>
        private float damping = Math.Clamp(damping, 0f, 1f);

        /// <inheritdoc/>
        public IContactEndPoint Source { get; private set; } = source;
        /// <inheritdoc/>
        public IContactEndPoint Target { get; private set; } = target;
        /// <inheritdoc/>
        public bool IsActive { get; private set; } = true;
        /// <summary>
        /// Gets or sets the damping amount, clamped to the [0, 1] range. Out-of-range values are clamped on assignment
        /// </summary>
        /// <remarks>
        /// <para>
        /// The value represents the fraction of the relative axial velocity between both end-points
        /// that is cancelled per simulation step: a viscous force of
        /// <c>damping * (reducedMass * axialRelativeVelocity / timeStep)</c> is added along the
        /// spring axis, where the reduced mass is <c>m1 * m2 / (m1 + m2)</c> (only finite-mass bodies
        /// contribute).
        /// </para>
        /// <para>
        /// Recommended values:
        /// </para>
        /// <list type="bullet">
        /// <item><description>0: undamped spring. It oscillates indefinitely around the rest length (energy is only lost to the global body damping)</description></item>
        /// <item><description>(0, 0.5): light damping. Visible oscillation that slowly decays; useful for ropes, suspensions and swinging effects</description></item>
        /// <item><description>0.5 to 1: strong damping. The spring settles toward the rest length in one or a few steps, with little or no visible oscillation; useful when only the elastic pull/push is wanted</description></item>
        /// </list>
        /// <para>
        /// Damping is dimensionless and time-step aware (the cancelled fraction is converted to a
        /// force using the current step time), so it behaves consistently across simulation speeds
        /// and iterations.
        /// </para>
        /// </remarks>
        public float Damping { get => damping; set => damping = Math.Clamp(value, 0f, 1f); }

        /// <inheritdoc/>
        public void UpdateForce(float time)
        {
            if (!IsActive)
            {
                return;
            }

            // Calculate the two ends in world space
            Vector3 swp = Source.PositionWorld;
            Vector3 twp = Target.PositionWorld;

            // Calculate the spring axis (from source to target)
            Vector3 axis = twp - swp;
            float length = axis.Length();
            if (MathUtils.IsZero(length))
            {
                return;
            }

            axis *= 1f / length;

            // Signed deformation: positive when stretched, negative when compressed
            float forceMagnitude = (length - restLength) * springConstant;

            // Viscous damping along the axis: cancels the requested fraction of the
            // relative axial velocity during this time step using the reduced mass
            if (damping > 0f && !MathUtils.IsZero(time))
            {
                float invMass = 0f;
                if (Source.Body is { } sourceBody && sourceBody.InverseMass < float.PositiveInfinity)
                {
                    invMass += sourceBody.InverseMass;
                }
                if (Target.Body is { } targetBody && targetBody.InverseMass < float.PositiveInfinity)
                {
                    invMass += targetBody.InverseMass;
                }

                if (invMass > 0f)
                {
                    float reducedMass = 1f / invMass;
                    Vector3 sourceVelocity = Source.Body?.LinearVelocity ?? Vector3.Zero;
                    Vector3 targetVelocity = Target.Body?.LinearVelocity ?? Vector3.Zero;
                    float axialVelocity = Vector3.Dot(targetVelocity - sourceVelocity, axis);
                    forceMagnitude += damping * reducedMass * axialVelocity / time;
                }
            }

            // Stretched: bodies are pulled together. Compressed: they are pushed apart.
            // Forces are equal and opposite (Newton's third law), applied at each connection point
            Vector3 forceOnTarget = axis * (-forceMagnitude);
            Vector3 forceOnSource = -forceOnTarget;

            Target.Body?.AddForceAtPoint(forceOnTarget, twp);
            Source.Body?.AddForceAtPoint(forceOnSource, swp);
        }
    }
}
