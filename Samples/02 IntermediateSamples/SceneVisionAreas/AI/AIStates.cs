namespace IntermediateSamples.SceneVisionAreas.AI
{
    /// <summary>
    /// Hide-and-seek agent states
    /// </summary>
    public enum AIStates
    {
        /// <summary>No state assigned yet</summary>
        None,
        /// <summary>Hidden, waiting to be discovered</summary>
        Hiding,
        /// <summary>Running to the assigned hiding position</summary>
        Moving,
        /// <summary>Running to a random point to escape</summary>
        Fleeing,
    }
}