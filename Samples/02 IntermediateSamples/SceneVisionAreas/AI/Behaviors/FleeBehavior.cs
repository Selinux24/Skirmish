using Engine;
using Engine.Mathematics;
using Engine.PathFinding;
using IntermediateSamples.SceneVisionAreas.AI;

namespace IntermediateSamples.SceneVisionAreas.AI.Behaviors
{
    /// <summary>
    /// Fleeing behavior: picks a random point far from the player and runs to it
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    /// <param name="agent">Agent</param>
    public class FleeBehavior(HideSeekAgent agent) : Behavior(agent)
    {
        /// <inheritdoc/>
        public override bool Test(IGameTime gameTime)
        {
            return !Agent.HasRoute;
        }

        /// <inheritdoc/>
        public override void Task(IGameTime gameTime)
        {
            // Movement along the route is handled by the agent's path follower
        }

        /// <summary>Starts the flee: picks a random point and begins running to it</summary>
        public void Enter()
        {
            Vector3 fleePoint = Agent.ChooseFleePoint();
            PathFindingPath path = Agent.FindRouteTo(fleePoint);
            if (path != null)
            {
                Agent.SetRoute(path.GetPositions());
            }
        }
    }
}