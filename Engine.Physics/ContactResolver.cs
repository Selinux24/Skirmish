using Engine.Mathematics;
using System;

namespace Engine.Physics
{
    /// <summary>
    /// Contact resolver
    /// </summary>
    public class ContactResolver
    {
        /// <summary>
        /// Resolver settings
        /// </summary>
        private readonly ContactResolverSettings settings;
        /// <summary>
        /// Contact list
        /// </summary>
        private readonly Contact[] contacts;
        /// <summary>
        /// Current contact index
        /// </summary>
        private int currentContactIndex = 0;

        /// <summary> 
        /// Gets the current contact
        /// </summary>
        public Contact CurrentContact
        {
            get
            {
                return contacts[currentContactIndex] ??= new Contact();
            }
        }
        /// <summary> 
        /// Gets the number of used contacts
        /// </summary>
        public int ContactCount
        {
            get
            {
                return currentContactIndex;
            }
        }
        /// <summary> 
        /// Gets the number of free contacts
        /// </summary>
        public int ContactsLeft
        {
            get
            {
                return contacts.Length - currentContactIndex;
            }
        }

        /// <summary>
        /// Constructor
        /// </summary>
        public ContactResolver() : this(ContactResolverSettings.Default)
        {

        }
        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="settings">Resolver settings</param>
        public ContactResolver(ContactResolverSettings settings)
        {
            if (!settings.IsValid())
            {
                throw new ArgumentException($"Incorrect settings configuration.", nameof(settings));
            }

            this.settings = settings;

            contacts = new Contact[settings.MaxContacts];
        }

        /// <summary>
        /// Gets if there are more contacts available in the contact list
        /// </summary>
        public bool HasFreeContacts()
        {
            return ContactsLeft > 0;
        }
        /// <summary>
        /// Reset contact list
        /// </summary>
        public void Reset()
        {
            currentContactIndex = 0;
        }
        /// <summary>
        /// Notifies the instance that a contact has been added.
        /// </summary>
        /// <param name="one">First body</param>
        /// <param name="two">Second body</param>
        /// <param name="position">Contact position</param>
        /// <param name="normal">Contact normal</param>
        /// <param name="penetration">Contact penetration</param>
        public void AddContact(IRigidBody one, IRigidBody two, in Vector3 position, in Vector3 normal, float penetration)
        {
            float restitution = (one?.Restitution ?? 1f + two?.Restitution ?? 1f) * 0.5f;
            float friction = MathF.Max(one?.Friction ?? 0f, two?.Friction ?? 0f);

            AddContact(one, two, in position, in normal, penetration, restitution, friction);
        }
        /// <summary>
        /// Notifies the instance that a contact has been added.
        /// </summary>
        /// <param name="one">First body</param>
        /// <param name="two">Second body</param>
        /// <param name="position">Contact position</param>
        /// <param name="normal">Contact normal</param>
        /// <param name="penetration">Contact penetration</param>
        /// <param name="restitution">Restitution</param>
        /// <param name="friction">Friction</param>
        public void AddContact(IRigidBody one, IRigidBody two, in Vector3 position, in Vector3 normal, float penetration, float restitution, float friction)
        {
            AddContact(one, two, in position, in position, in normal, penetration, restitution, friction);
        }
        /// <summary>
        /// Notifies the instance that a contact has been added.
        /// </summary>
        /// <param name="one">First body</param>
        /// <param name="two">Second body</param>
        /// <param name="position1">First body contact position in world coordinates</param>
        /// <param name="position2">Second body contact position in world coordinates</param>
        /// <param name="normal">Contact normal in world coordinates</param>
        /// <param name="penetration">Contact penetration depth</param>
        /// <param name="restitution">Restitution</param>
        /// <param name="friction">Friction</param>
        /// <remarks>
        /// Each body receives the contact impulse at its own position. Used for constraints whose action point
        /// differs per body, such as rope or rod end-points attached to each body surface
        /// </remarks>
        public void AddContact(IRigidBody one, IRigidBody two, in Vector3 position1, in Vector3 position2, in Vector3 normal, float penetration, float restitution, float friction)
        {
            AddContact(one, two, in position1, in position2, in normal, penetration, restitution, friction, 0f);
        }
        /// <summary>
        /// Notifies the instance that a contact has been added.
        /// </summary>
        /// <param name="one">First body</param>
        /// <param name="two">Second body</param>
        /// <param name="position1">First body contact position in world coordinates</param>
        /// <param name="position2">Second body contact position in world coordinates</param>
        /// <param name="normal">Contact normal in world coordinates</param>
        /// <param name="penetration">Contact penetration depth (positive magnitude of the separation to apply)</param>
        /// <param name="restitution">Restitution</param>
        /// <param name="friction">Friction</param>
        /// <param name="damping">Damping coefficient in the [0, 1] range. Zero keeps the original fully rigid velocity response</param>
        /// <remarks>
        /// Each body receives the contact impulse at its own position. Used for constraints whose action point
        /// differs per body, such as rope or rod end-points attached to each body surface
        /// </remarks>
        public void AddContact(IRigidBody one, IRigidBody two, in Vector3 position1, in Vector3 position2, in Vector3 normal, float penetration, float restitution, float friction, float damping)
        {
            if (!HasFreeContacts())
            {
                return;
            }

            if (CurrentContact?.SetContactData(one, two, in position1, in position2, in normal, penetration, restitution, friction, damping) == true)
            {
                currentContactIndex++;
            }
        }
        /// <summary>
        /// Gets the contact by index
        /// </summary>
        /// <param name="contactIndex">Contact index</param>
        public Contact GetContact(int contactIndex)
        {
            if (contactIndex >= ContactCount)
            {
                return null;
            }

            return contacts[contactIndex];
        }
        /// <summary>
        /// Gets the contact list
        /// </summary>
        public Contact[] GetContacts()
        {
            if (ContactCount <= 0)
            {
                return [];
            }

            return Helper.Take(contacts, ContactCount);
        }

        /// <summary>
        /// Solve a list of contacts by penetration and speed
        /// </summary>
        /// <param name="time">The duration of the previous frame to compensate for the applied forces</param>
        /// <remarks>
        /// Contacts that cannot interact with the rest should be resolved in separate calls, as the resolution algorithm works better with small lists of contacts.
        /// </remarks>
        public void Resolve(float time)
        {
            if (ContactCount <= 0)
            {
                return;
            }

            // Prepare contacts for processing
            Prepare(time);

            // Solve inter-penetration problems with contacts
            AdjustPositions();

            // Resolve speed issues with contacts
            AdjustVelocities(time);
        }
        /// <summary>
        /// Prepare contacts for processing
        /// </summary>
        /// <param name="time">Duration of the previous frame</param>
        /// <remarks>
        /// This function simply makes sure that the contacts are active and their internal data is up to date.
        /// </remarks>
        private void Prepare(float time)
        {
            for (int i = 0; i < ContactCount; i++)
            {
                contacts[i].CalculateInternals(time);
            }
        }

        /// <summary>
        /// Solve contact list positional problems
        /// </summary>
        private void AdjustPositions()
        {
            int positionIterations = settings.PositionIterations;
            int positionIterationsUsed = 0;

            // Resolve inter-penetrations in order of severity
            while (positionIterationsUsed < positionIterations)
            {
                // Find the greatest penetration (inlined to eliminate method call overhead ×2048×6/frame)
                Contact contact = null;
                float max = settings.PositionEpsilon;
                bool found = false;
                for (int i = 0; i < ContactCount; i++)
                {
                    float penetration = contacts[i].Penetration;
                    if (penetration > max)
                    {
                        max = penetration;
                        contact = contacts[i];
                        found = true;
                    }
                }
                if (!found)
                {
                    break;
                }

                // Update contact status
                contact.MatchAwakeState();

                // Solve penetration
                contact.ApplyPositionChange(max, out var linearChange1, out var linearChange2, out var angularChange1, out var angularChange2);

                var contactBody0 = contact.GetBody(0);
                var contactBody1 = contact.GetBody(1);

                for (int i = 0; i < ContactCount; i++)
                {
                    var other = contacts[i];
                    var otherBody0 = other.GetBody(0);
                    var otherBody1 = other.GetBody(1);

                    if (contactBody0 == otherBody0)
                    {
                        var relativeContactPosition = other.GetRelativeContactPosition(0);
                        var delta = linearChange1 + Vector3.Cross(angularChange1, relativeContactPosition);
                        other.AdjustPosition(in delta, -1);
                    }

                    if (contactBody0 == otherBody1)
                    {
                        var relativeContactPosition = other.GetRelativeContactPosition(1);
                        var delta = linearChange1 + Vector3.Cross(angularChange1, relativeContactPosition);
                        other.AdjustPosition(in delta, 1);
                    }

                    if (contactBody1 == otherBody0)
                    {
                        var relativeContactPosition = other.GetRelativeContactPosition(0);
                        var delta = linearChange2 + Vector3.Cross(angularChange2, relativeContactPosition);
                        other.AdjustPosition(in delta, -1);
                    }

                    if (contactBody1 == otherBody1)
                    {
                        var relativeContactPosition = other.GetRelativeContactPosition(1);
                        var delta = linearChange2 + Vector3.Cross(angularChange2, relativeContactPosition);
                        other.AdjustPosition(in delta, 1);
                    }
                }

                positionIterationsUsed++;
            }
        }

        /// <summary>
        /// Solve speed problems with the contact list
        /// </summary>
        /// <param name="time">Duration of the previous frame</param>
        private void AdjustVelocities(float time)
        {
            int velocityIterations = settings.VelocityIterations;
            int velocityIterationsUsed = 0;

            // Resolve impacts in order of severity
            while (velocityIterationsUsed < velocityIterations)
            {
                // Find contacts with maximum magnitude of probable velocity change (inlined to eliminate method call overhead ×2048×6/frame)
                Contact contact = null;
                float max = settings.VelocityEpsilon;
                bool found = false;
                for (int i = 0; i < ContactCount; i++)
                {
                    float desiredDeltaVelocity = contacts[i].DesiredDeltaVelocity;
                    if (desiredDeltaVelocity > max)
                    {
                        max = desiredDeltaVelocity;
                        contact = contacts[i];
                        found = true;
                    }
                }
                if (!found)
                {
                    return;
                }

                // Update contact status
                contact.MatchAwakeState();

                // Resolve contact
                contact.ApplyVelocityChange(out var linearChange1, out var linearChange2, out var angularChange1, out var angularChange2);

                var contactBody0 = contact.GetBody(0);
                var contactBody1 = contact.GetBody(1);

                for (int i = 0; i < ContactCount; i++)
                {
                    var other = contacts[i];
                    var otherBody0 = other.GetBody(0);
                    var otherBody1 = other.GetBody(1);
                    bool adjusted = false;

                    if (contactBody0 == otherBody0)
                    {
                        var relativeContactPosition = other.GetRelativeContactPosition(0);
                        var delta = linearChange1 + Vector3.Cross(angularChange1, relativeContactPosition);
                        other.AdjustVelocities(in delta, -1);
                        adjusted = true;
                    }

                    if (contactBody0 == otherBody1)
                    {
                        var relativeContactPosition = other.GetRelativeContactPosition(1);
                        var delta = linearChange1 + Vector3.Cross(angularChange1, relativeContactPosition);
                        other.AdjustVelocities(in delta, 1);
                        adjusted = true;
                    }

                    if (contactBody1 == otherBody0)
                    {
                        var relativeContactPosition = other.GetRelativeContactPosition(0);
                        var delta = linearChange2 + Vector3.Cross(angularChange2, relativeContactPosition);
                        other.AdjustVelocities(in delta, -1);
                        adjusted = true;
                    }

                    if (contactBody1 == otherBody1)
                    {
                        var relativeContactPosition = other.GetRelativeContactPosition(1);
                        var delta = linearChange2 + Vector3.Cross(angularChange2, relativeContactPosition);
                        other.AdjustVelocities(in delta, 1);
                        adjusted = true;
                    }

                    // Desired delta velocity depends only on the contact's velocity field (unchanged by
                    // AdjustVelocities), so computing it once here is equivalent to computing after each adjust
                    if (adjusted)
                    {
                        other.CalculateDesiredDeltaVelocity(time);
                    }
                }

                velocityIterationsUsed++;
            }
        }
    }
}
