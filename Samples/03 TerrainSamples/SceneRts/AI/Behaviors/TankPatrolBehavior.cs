using Engine;
using Engine.Mathematics;

namespace TerrainSamples.SceneRts.AI.Behaviors
{
    /// <summary>
    /// Tank patrol behavior
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    /// <param name="agent">Agent</param>
    public class TankPatrolBehavior(AIAgent agent) : PatrolBehavior(agent)
    {
        /// <summary>
        /// Random target when waiting
        /// </summary>
        private Vector3? randomTarget = null;

        /// <inheritdoc/>
        public override void Task(IGameTime gameTime)
        {
            // Run the base patrol task first: it initializes the current check point,
            // without which NextCheckPoint stays null and the tank never navigates.
            base.Task(gameTime);

            if (!NextCheckPoint.HasValue)
            {
                return;
            }

            var model = Agent.SceneObject;
            if (model == null || model.ModelPartCount <= 0)
            {
                return;
            }

            Vector3 viewTarget;

            if (IsWaitingInCheckPoint())
            {
                if (!randomTarget.HasValue)
                {
                    Agent.Parent.Scene.GetRandomPoint(Helper.RandomGenerator, Vector3.One * 5f, out var p);
                    randomTarget = p;
                }

                viewTarget = randomTarget.Value;
            }
            else
            {
                randomTarget = null;

                viewTarget = NextCheckPoint.Value;
            }

            TankTurretAiming.RotateTo(model, RtsScene.TankTurretName, viewTarget);
            TankBarrelAiming.PitchToward(gameTime, model, viewTarget);
        }
    }
}
