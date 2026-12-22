using Engine.Mathematics;
using System;

namespace Engine.PathFinding
{
    /// <summary>
    /// Agent type
    /// </summary>
    [Serializable]
    public class AgentType
    {
        const string defaultAgentTypeString = "Agent";

        /// <summary>
        /// Agent name
        /// </summary>
        public string Name { get; set; }
        /// <summary>
        /// Gets or sets the height of the agent
        /// </summary>
        public float Height { get; set; }
        /// <summary>
        /// Gets or sets the radius of the agent
        /// </summary>
        public float Radius { get; set; }
        /// <summary>
        /// Gets or sets the maximum climb height of the agent
        /// </summary>
        public float MaxClimb { get; set; }
        /// <summary>
        /// Gets or sets the maximum slope inclination, in degrees
        /// </summary>
        public float MaxSlope { get; set; }
        /// <summary>
        /// Path filter
        /// </summary>
        public IGraphQueryFilter PathFilter { get; set; }

        /// <summary>
        /// Constructor
        /// </summary>
        public AgentType()
        {
            Name = defaultAgentTypeString;
            Height = 2.0f;
            Radius = 0.6f;
            MaxClimb = 0.9f;
            MaxSlope = 45.0f;
            PathFilter = new BasicQueryFilter();
        }

        /// <summary>
        /// Compares another object with this instance for equality.
        /// </summary>
        /// <param name="obj">An object.</param>
        /// <returns>A value indicating whether the object is equal to this instance.</returns>
        public override bool Equals(object obj)
        {
            if (obj == null) return false;

            if (obj is AgentType other)
            {
                return
                    other.Name == Name &&
                    MathUtils.NearEqual(other.Height, Height) &&
                    MathUtils.NearEqual(other.Radius, Radius) &&
                    MathUtils.NearEqual(other.MaxClimb, MaxClimb) &&
                    MathUtils.NearEqual(other.MaxSlope, MaxSlope);
            }

            return false;
        }
        /// <summary>
        /// Calculates a hash code unique to the contents of this instance.
        /// </summary>
        /// <returns>A hash code.</returns>
        public override int GetHashCode()
        {
            return HashCode.Combine(Name, Height, Radius, MaxClimb, MaxSlope);
        }
    }
}
