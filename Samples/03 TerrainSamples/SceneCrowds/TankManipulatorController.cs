using Engine;
using Engine.Common;
using Engine.Mathematics;
using System;

namespace TerrainSamples.SceneCrowds
{
    /// <summary>
    /// Tank-like path follower: stops exactly on the route corners, yaws in place
    /// (slowly) toward the new segment and only then continues; also stops and turns
    /// whenever the heading drifts off the route. Accelerates toward the maximum speed
    /// and slows down on approach to the goal. Terrain tilt and goal height are ignored
    /// for heading math.
    /// </summary>
    public class TankManipulatorController : ManipulatorController
    {
        /// <summary>Yaw rate while turning, radians per frame</summary>
        public float TurnRate { get; set; } = 0.008f;
        /// <summary>Heading error (radians) that triggers brake-and-turn</summary>
        public float TurnTriggerThreshold { get; set; } = 0.08f;
        /// <summary>Heading error (radians) that releases the brake</summary>
        public float TurnReleaseThreshold { get; set; } = 0.04f;
        /// <summary>Distance to the goal within which the tank stops and is considered arrived</summary>
        public float ArriveRadius { get; set; } = 1f;
        /// <summary>Distance within which speed ramps down to a stop at the arrival boundary</summary>
        public float SlowDownRadius { get; set; } = 7.5f;
        /// <summary>Acceleration while aligned (units per second squared)</summary>
        public float Acceleration { get; set; } = 10f;
        /// <summary>Deceleration while braking (units per second squared)</summary>
        public float Deceleration { get; set; } = 20f;
        /// <summary>Speed below which the tank is considered stationary</summary>
        public float StopThreshold { get; set; } = 0.05f;

        /// <summary>True while the tank is braking to turn</summary>
        public bool Braking { get; private set; }

        /// <summary>Arc distance within which the tank is considered to sit on a route corner</summary>
        private const float AtCornerEpsilon = 0.01f;
        /// <summary>Arc lookahead used to aim at the new segment while sitting on a corner</summary>
        private const float CornerLookahead = 0.01f;
        /// <summary>Fraction of the arrival radius at which the tank ramps to a stop, so it comes to rest within the arrival area</summary>
        private const float StopRadiusFraction = 0.5f;

        /// <inheritdoc/>
        public override void Follow(IControllerPath newPath, float time = 0f)
        {
            Braking = false;
            base.Follow(newPath, time);
        }

        /// <inheritdoc/>
        public override void UpdateManipulator(IGameTime gameTime, IManipulator3D manipulator)
        {
            if (!HasPath)
            {
                return;
            }

            float dt = gameTime.ElapsedSeconds;
            var pos = manipulator.Position;

            // Distance to the goal, XZ only (terrain tilt and goal height do not count)
            var toGoal = Last - pos;
            toGoal.Y = 0f;
            float distToGoal = toGoal.Length();

            // Arrive once the tank is within the arrival area and has come to rest: it
            // stops inside the area instead of creeping to the exact goal point.
            if (distToGoal <= ArriveRadius && Speed <= StopThreshold)
            {
                Clear();
                return;
            }

            // Desired heading: toward the next route point (fallback: the goal), XZ only.
            // When the tank sits on a corner, look ahead to the following route point so
            // the turn aims at the new segment instead of degenerating to the goal.
            var corner = path.GetNextControlPoint(pathTime);
            float distToCorner = (corner - path.GetPosition(pathTime)).Length();
            bool atCorner = distToCorner <= AtCornerEpsilon;

            var desired = (atCorner ? path.GetNextControlPoint(pathTime + CornerLookahead) : corner) - pos;
            desired.Y = 0f;
            if (MathUtils.IsZero(desired.Length()))
            {
                desired = toGoal;
            }
            if (MathUtils.IsZero(desired.Length()))
            {
                return;
            }
            desired = Vector3.Normalize(desired);

            // Current heading: visual front (Backward), XZ only
            var facing = manipulator.Backward;
            facing.Y = 0f;
            bool aligned = MathUtils.IsZero(facing.Length()) || Vector3.AngleSigned(Vector3.Normalize(facing), desired) <= TurnReleaseThreshold;

            bool moving = Speed > StopThreshold;

            // Brake when moving and misaligned beyond the trigger threshold
            if (!Braking && moving && !aligned && Vector3.AngleSigned(Vector3.Normalize(facing), desired) > TurnTriggerThreshold)
            {
                Braking = true;
            }

            if (Braking)
            {
                // Stop where the turn starts and yaw in place. Advancing along the route
                // while braking would slide the tank sideways through the corner (strafe)
                // while the yaw turns slowly toward the new segment.
                Velocity = Vector3.Zero;
                manipulator.RotateTo(pos + desired, Axis.Y, TurnRate);

                if (aligned)
                {
                    Braking = false;
                }
            }
            else if (aligned || moving)
            {
                // Accelerate toward the maximum speed, ramping it down to a stop inside
                // the arrival area so the tank crosses the boundary moving and comes to
                // rest within the area (never creeping to the exact goal point).
                float targetSpeed = MaximumSpeed;
                float stopRadius = ArriveRadius * StopRadiusFraction;
                float slowDownBand = SlowDownRadius - stopRadius;
                if (slowDownBand > 0f && distToGoal < SlowDownRadius)
                {
                    targetSpeed *= Math.Clamp((distToGoal - stopRadius) / slowDownBand, 0f, 1f);
                }

                float newSpeed = aligned ? Math.Min(targetSpeed, Speed + Acceleration * dt) : Speed;
                float step = newSpeed * dt;

                // Never cross a corner while misaligned: stop exactly on it and turn in
                // place, so the tank never slides sideways (strafe) through the corner.
                if (!atCorner && step >= distToCorner)
                {
                    pathTime += distToCorner;
                    ApplyPosition(manipulator);
                    Velocity = Vector3.Zero;
                    Braking = true;
                    return;
                }

                Velocity = desired * newSpeed;
                pathTime += step;
                ApplyPosition(manipulator);

                // Face the direction of travel while moving
                manipulator.RotateTo(pos + desired);
            }
            else
            {
                // Stationary and misaligned: turn in place slowly toward the route
                Velocity = Vector3.Zero;
                manipulator.RotateTo(pos + desired, Axis.Y, TurnRate);
            }
        }

        /// <summary>
        /// Moves the manipulator along the route keeping its current Y (the scene owns
        /// the ground height, via terrain picking).
        /// </summary>
        private void ApplyPosition(IManipulator3D manipulator)
        {
            var p = path.GetPosition(pathTime);
            manipulator.SetPosition(new Vector3(p.X, manipulator.Position.Y, p.Z));
        }

        /// <inheritdoc/>
        public override IGameState GetState()
        {
            return new TankManipulatorControllerState
            {
                Path = path,
                PathTime = pathTime,
                Velocity = Velocity,
                MaximumSpeed = MaximumSpeed,
                MaximumForce = MaximumForce,
                TurnRate = TurnRate,
                TurnTriggerThreshold = TurnTriggerThreshold,
                TurnReleaseThreshold = TurnReleaseThreshold,
                ArriveRadius = ArriveRadius,
                SlowDownRadius = SlowDownRadius,
                Acceleration = Acceleration,
                Deceleration = Deceleration,
                StopThreshold = StopThreshold,
                Braking = Braking,
            };
        }
        /// <inheritdoc/>
        public override void SetState(IGameState state)
        {
            if (state is not TankManipulatorControllerState tank)
            {
                return;
            }

            path = tank.Path;
            pathTime = tank.PathTime;
            Velocity = tank.Velocity;
            MaximumSpeed = tank.MaximumSpeed;
            MaximumForce = tank.MaximumForce;
            TurnRate = tank.TurnRate;
            TurnTriggerThreshold = tank.TurnTriggerThreshold;
            TurnReleaseThreshold = tank.TurnReleaseThreshold;
            ArriveRadius = tank.ArriveRadius;
            SlowDownRadius = tank.SlowDownRadius;
            Acceleration = tank.Acceleration;
            Deceleration = tank.Deceleration;
            StopThreshold = tank.StopThreshold;
            Braking = tank.Braking;
        }
    }
}