using Engine;
using IntermediateSamples.SceneVisionAreas.AI;

namespace IntermediateSamples.SceneVisionAreas.AI.Behaviors
{
    /// <summary>
    /// Hiding behavior: ends as soon as the player sees the agent
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    /// <param name="agent">Agent</param>
    public class HideBehavior(HideSeekAgent agent) : Behavior(agent)
    {
        /// <inheritdoc/>
        public override bool Test(IGameTime gameTime)
        {
            return Agent.PlayerSeesMe;
        }

        /// <inheritdoc/>
        public override void Task(IGameTime gameTime)
        {
            // The agent stays still while hiding
        }
    }
}