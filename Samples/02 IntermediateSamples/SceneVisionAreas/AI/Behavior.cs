using Engine;

namespace IntermediateSamples.SceneVisionAreas.AI
{
    /// <summary>
    /// Base class for hide-and-seek behaviors: Test decides when the state ends and Task runs it
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    /// <param name="agent">Agent owning the behavior</param>
    public abstract class Behavior(HideSeekAgent agent)
    {
        /// <summary>Agent owning the behavior</summary>
        protected HideSeekAgent Agent { get; } = agent;

        /// <summary>Gets whether the state driven by this behavior should end</summary>
        /// <param name="gameTime">Game time</param>
        /// <returns>True when the state should end</returns>
        public abstract bool Test(IGameTime gameTime);

        /// <summary>Runs the behavior while its state is active</summary>
        /// <param name="gameTime">Game time</param>
        public abstract void Task(IGameTime gameTime);
    }
}