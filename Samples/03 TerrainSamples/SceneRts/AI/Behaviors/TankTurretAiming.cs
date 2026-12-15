using Engine.BuiltIn.Components.Models;
using Engine.Mathematics;

namespace TerrainSamples.SceneRts.AI.Behaviors
{
    /// <summary>
    /// Shared tank turret aiming helper.
    /// </summary>
    /// <remarks>
    /// Mirrors SceneTanksGame.RotateTankTurretTo: reads the turret part transform,
    /// which already accounts for the parent chain, computes the signed angular
    /// correction toward the target, and applies it to the local manipulator with
    /// a smoothed yaw around the Y axis.
    /// </remarks>
    static class TankTurretAiming
    {
        /// <summary>
        /// Yaws the turret toward the specified world target.
        /// </summary>
        /// <param name="model">Tank model</param>
        /// <param name="turretPart">Turret part name</param>
        /// <param name="target">Target world position</param>
        public static void RotateTo(Model model, string turretPart, Vector3 target)
        {
            var turretTransform = model.GetPartTransformByName(turretPart);
            var turretDir = turretTransform.Forward;
            var turretPos = turretTransform.TranslationVector;

            var newDir = Vector3.Normalize(turretPos - target);
            var angle = Vector3.AngleSigned(turretDir, newDir);
            if (MathUtils.IsZero(angle))
            {
                return;
            }

            var turret = model.GetModelPartByName(turretPart).Manipulator;
            var localPos = turret.Position;
            var axis = Vector3.Cross(turretDir, newDir);
            var localDir = Vector3.TransformNormal(turret.Forward, Matrix4x4.RotationAxis(axis, angle));

            turret.RotateTo(localPos + localDir, Vector3.Up, Axis.Y, 0.01f);
        }
    }
}