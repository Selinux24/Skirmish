using Engine;
using Engine.Mathematics;
using System;

namespace TerrainSamples.SceneRts.AI.Behaviors
{
    /// <summary>
    /// Shared tank barrel aiming helper.
    /// </summary>
    /// <remarks>
    /// The turret yaw is handled with RotateTo; the barrel only pitches toward the
    /// target elevation using the same incremental Rotate mechanism as SceneTanksGame,
    /// so the bore stays along the tank front instead of being aimed with RotateTo.
    /// </remarks>
    static class TankBarrelAiming
    {
        private static readonly float MinPitch = -MathUtils.DegreesToRadians(5f);
        private static readonly float MaxPitch = MathUtils.DegreesToRadians(85f);
        private const float MaxPitchRate = 1f;

        /// <summary>
        /// Pitches the barrel toward the elevation of the specified target.
        /// </summary>
        /// <param name="gameTime">Game time</param>
        /// <param name="model">Tank model</param>
        /// <param name="target">Target world position</param>
        public static void PitchToward(IGameTime gameTime, Engine.BuiltIn.Components.Models.Model model, Vector3 target)
        {
            var barrel = model.GetModelPartByName(RtsScene.TankBarrelName).Manipulator;
            var world = model.GetWorldTransformByName(RtsScene.TankBarrelName);

            Vector3 dir = target - world.TranslationVector;
            float horizontal = MathF.Sqrt(dir.X * dir.X + dir.Z * dir.Z);
            float desired = Math.Clamp(MathF.Atan2(dir.Y, horizontal), MinPitch, MaxPitch);

            //Extract single pitch angle from the barrel quaternion
            float current = barrel.Rotation.Angle;
            if (barrel.Rotation.X < 0)
            {
                current = -current;
            }

            float error = desired - current;
            if (MathUtils.IsZero(error))
            {
                return;
            }

            float rate = Math.Clamp(error / gameTime.ElapsedSeconds, -MaxPitchRate, MaxPitchRate);
            barrel.Rotate(gameTime, 0f, rate, 0f);
        }
    }
}