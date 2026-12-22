namespace TerrainSamples.SceneCrowds
{
    using Engine.Common;

    /// <summary>
    /// Tank manipulator controller state
    /// </summary>
    public class TankManipulatorControllerState : ManipulatorControllerState
    {
        /// <summary>Yaw rate while turning, radians per frame</summary>
        public float TurnRate { get; set; }
        /// <summary>Heading error (radians) that triggers brake-and-turn</summary>
        public float TurnTriggerThreshold { get; set; }
        /// <summary>Heading error (radians) that releases the brake</summary>
        public float TurnReleaseThreshold { get; set; }
        /// <summary>Distance to the goal at which the tank is considered arrived</summary>
        public float ArriveRadius { get; set; }
        /// <summary>Distance within which speed is scaled down on approach</summary>
        public float SlowDownRadius { get; set; }
        /// <summary>Acceleration while aligned (units per second squared)</summary>
        public float Acceleration { get; set; }
        /// <summary>Deceleration while braking (units per second squared)</summary>
        public float Deceleration { get; set; }
        /// <summary>Speed below which the tank is considered stationary</summary>
        public float StopThreshold { get; set; }
        /// <summary>True while the tank is braking to turn</summary>
        public bool Braking { get; set; }
    }
}