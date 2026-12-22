
namespace Engine.PathFinding
{
    /// <summary>
    /// Agent group whose movement the engine manages internally: local simulation,
    /// steering, obstacle avoidance and separation (the "crowd" style). Extends the
    /// shared <see cref="IGroup"/> contract without adding members; the group moves
    /// itself, so consumers only set targets and read positions.
    /// </summary>
    public interface IGroupManaged : IGroup
    {

    }
}