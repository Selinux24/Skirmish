using Engine.Mathematics;
using System;

namespace Engine.Physics
{
    /// <summary>
    /// Joint between two bodies
    /// </summary>
    public class Joint : IContactGenerator
    {
        /// <inheritdoc/>
        public IContactEndPoint One { get; set; }
        /// <inheritdoc/>
        public IContactEndPoint Two { get; set; }
        /// <inheritdoc/>
        public bool IsActive { get; set; } = true;
        /// <summary>
        /// Maximum joint distance
        /// </summary>
        public float Length { get; set; }
        /// <summary>
        /// Optional minimum joint distance (Bullet-style min distance). Null means no minimum limit
        /// </summary>
        /// <remarks>Must be smaller than or equal to <see cref="Length"/>. When set, the joint also pushes
        /// the bodies apart if they get closer than this distance</remarks>
        public float? MinLength { get; set; }
        /// <summary>
        /// Damping coefficient in the [0, 1] range. Zero keeps the original fully rigid response
        /// </summary>
        public float Damping { get; set; }

        /// <summary>
        /// Constructor
        /// </summary>
        public Joint(IContactEndPoint one, IContactEndPoint two, float length)
        {
            One = one ?? throw new ArgumentNullException(nameof(one));
            Two = two ?? throw new ArgumentNullException(nameof(two));

            if (one is FixedEndPoint && two is FixedEndPoint)
            {
                throw new ArgumentException("Invalid end-points. No connection between fixed positions permitted.", nameof(two));
            }

            Length = length;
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

            // Joint axis in world coordinates (from the first end-point to the second one).
            // A coincident pair of end-points has no defined axis, so any one is used
            Vector3 axis = distance > MathUtils.ZeroTolerance
                ? Vector3.Normalize(positionTwoWorld - positionOneWorld)
                : Vector3.Up;

            if (MinLength is float minLength && distance < minLength)
            {
                // Compressed below the minimum distance: the flipped normal with a positive
                // penetration pushes the bodies apart
                Vector3 pushNormal = -axis;
                contactData.AddContact(One.Body, Two.Body, in positionOneWorld, in positionTwoWorld, in pushNormal, minLength - distance, 0f, 0f, Damping);
                return true;
            }

            if (distance <= Length)
            {
                // Valid joint: separation inside the allowed range
                return false;
            }

            // Stretched beyond the maximum length: the normal pointing from One to Two
            // with a positive penetration pulls the bodies together
            contactData.AddContact(One.Body, Two.Body, in positionOneWorld, in positionTwoWorld, in axis, distance - Length, 0f, 0f, Damping);

            return true;
        }
    }
}
