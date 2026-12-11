using Engine.Mathematics;
using System;

namespace Engine.Physics
{
    /// <summary>
    /// Rod between two bodies
    /// </summary>
    public class Rod : IContactGenerator
    {
        /// <inheritdoc/>
        public IContactEndPoint One { get; set; }
        /// <inheritdoc/>
        public IContactEndPoint Two { get; set; }
        /// <inheritdoc/>
        public bool IsActive { get; set; } = true;
        /// <summary>
        /// Rod distance
        /// </summary>
        public float Length { get; set; }
        /// <summary>
        /// Tolerance
        /// </summary>
        public float Tolerance { get; set; }
        /// <summary>
        /// Damping coefficient in the [0, 1] range. Zero keeps the original fully rigid response
        /// </summary>
        public float Damping { get; set; }

        /// <summary>
        /// Constructor
        /// </summary>
        public Rod(IContactEndPoint one, IContactEndPoint two, float length)
            : this(one, two, length, MathUtils.ZeroTolerance)
        {
        }
        /// <summary>
        /// Constructor
        /// </summary>
        public Rod(IContactEndPoint one, IContactEndPoint two, float length, float tolerance)
        {
            One = one ?? throw new ArgumentNullException(nameof(one));
            Two = two ?? throw new ArgumentNullException(nameof(two));

            if (one is FixedEndPoint && two is FixedEndPoint)
            {
                throw new ArgumentException("Invalid end-points. No connection between fixed positions permitted.", nameof(two));
            }

            Length = length;
            Tolerance = tolerance;
        }

        /// <inheritdoc/>
        public bool AddContact(ContactResolver contactData, int limit)
        {
            if (!IsActive)
            {
                return false;
            }

            if (!contactData.HasFreeContacts())
            {
                return false;
            }

            // Find current separation length
            var positionOneWorld = One.PositionWorld;
            var positionTwoWorld = Two.PositionWorld;

            float distance = Vector3.Distance(positionOneWorld, positionTwoWorld);
            if (MathUtils.WithinEpsilon(distance, Length, Tolerance))
            {
                // Valid rod: separation preserved within the tolerance band
                return false;
            }

            // Rod axis in world coordinates (from the first end-point to the second one).
            // A coincident pair of end-points has no defined axis, so any one is used
            Vector3 axis = distance > MathUtils.ZeroTolerance
                ? Vector3.Normalize(positionTwoWorld - positionOneWorld)
                : Vector3.Up;

            // When stretched, the normal pointing from One to Two pulls the bodies together.
            // When compressed, the flipped normal pushes them apart. Penetration is always positive
            Vector3 normal;
            float penetration;
            if (distance > Length)
            {
                normal = axis;
                penetration = distance - Length;
            }
            else
            {
                normal = -axis;
                penetration = Length - distance;
            }

            // Each body is corrected at its own end-point. A rod only acts along its axis, so no friction
            contactData.AddContact(One.Body, Two.Body, in positionOneWorld, in positionTwoWorld, in normal, penetration, 0f, 0f, Damping);

            return true;
        }
    }
}
