using Engine.BuiltIn.Components.Foliage;
using Engine.Mathematics;

namespace Engine
{
    /// <summary>
    /// Game environment state
    /// </summary>
    public class GameEnvironmentState : IGameState
    {
        /// <summary>
        /// Background color
        /// </summary>
        public Color4 Background { get; set; }
        /// <summary>
        /// Gravity
        /// </summary>
        public Vector3 Gravity { get; set; }
        /// <summary>
        /// Wind direction
        /// </summary>
        public Vector3 WindDirection { get; set; }
        /// <summary>
        /// Wind strength
        /// </summary>
        public float WindStrength { get; set; }
        /// <summary>
        /// Wind shape parameters
        /// </summary>
        public WindParameters WindShape { get; set; }

        /// <summary>
        /// Maximum distance for high level of detail models
        /// </summary>
        public float LodDistanceHigh { get; set; }
        /// <summary>
        /// Maximum distance for medium level of detail models
        /// </summary>
        public float LodDistanceMedium { get; set; }
        /// <summary>
        /// Maximum distance for low level of detail models
        /// </summary>
        public float LodDistanceLow { get; set; }
        /// <summary>
        /// Maximum distance for minimum level of detail models
        /// </summary>
        public float LodDistanceMinimum { get; set; }

        /// <summary>
        /// The engine will discard all lights where: Distance / light radius < threshold
        /// </summary>
        public float ShadowRadiusDistanceThreshold { get; set; }

        /// <summary>
        /// Maximum distance for High level detailed shadows
        /// </summary>
        public float ShadowDistanceHigh { get; set; }
        /// <summary>
        /// Maximum distance for Medium level detailed shadows
        /// </summary>
        public float ShadowDistanceMedium { get; set; }
        /// <summary>
        /// Maximum distance for Low level detailed shadows
        /// </summary>
        public float ShadowDistanceLow { get; set; }

        /// <summary>
        /// Time of day controller
        /// </summary>
        public TimeOfDay TimeOfDay { get; set; }
    }
}
