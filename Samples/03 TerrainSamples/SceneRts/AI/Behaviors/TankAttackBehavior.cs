using Engine;

namespace TerrainSamples.SceneRts.AI.Behaviors
{
    /// <summary>
    /// Tank attack behavior
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    /// <param name="agent">Agent</param>
    public class TankAttackBehavior(AIAgent agent) : AttackBehavior(agent)
    {
        /// <inheritdoc/>
        public override void Task(IGameTime gameTime)
        {
            if (Target.HasValue)
            {
                var model = Agent.SceneObject;
                if (model?.ModelPartCount > 0)
                {
                    TankTurretAiming.RotateTo(model, RtsScene.TankTurretName, Target.Value);
                    TankBarrelAiming.PitchToward(gameTime, model, Target.Value);
                }
            }

            base.Task(gameTime);
        }
    }
}
