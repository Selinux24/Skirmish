using Engine;
using Engine.Animation;
using Engine.BuiltIn.Components.Models;
using Engine.Mathematics;
using Engine.PathFinding;
using IntermediateSamples.SceneVisionAreas.AI.Behaviors;

namespace IntermediateSamples.SceneVisionAreas.AI
{
    /// <summary>
    /// Hide-and-seek agent: runs to its hiding position, stays hidden until the player sees it,
    /// then flees to a random point
    /// </summary>
    public class HideSeekAgent
    {
        private const float RunSpeed = 15f;
        private const float FleeMinDistance = 15f;
        private const int FleePointAttempts = 30;

        private readonly Model soldier;
        private readonly VisionAreasScene scene;
        private readonly AgentType agentType;
        private readonly Model player;
        private readonly AnimationPlan idlePlan;
        private readonly AnimationPlan runPlan;
        private readonly PathFollower follower;
        private readonly HideBehavior hideBehavior;
        private readonly FleeBehavior fleeBehavior;

        /// <summary>Soldier model driven by the agent</summary>
        public Model Soldier => soldier;

        /// <summary>Current state of the state machine</summary>
        public AIStates State { get; private set; } = AIStates.Hiding;

        /// <summary>Gets whether the agent is currently fleeing</summary>
        public bool IsFleeing => State == AIStates.Fleeing;

        /// <summary>Set by the scene when the player's vision sees the agent</summary>
        public bool PlayerSeesMe { get; set; }

        /// <summary>Gets whether the agent has an active flee route</summary>
        public bool HasRoute => !follower.Idle;

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="soldier">Soldier model driven by the agent</param>
        /// <param name="scene">Scene providing the navigation graph</param>
        /// <param name="agentType">Navigation agent type of the soldier</param>
        /// <param name="player">Model controlled by the player, used to pick flee points</param>
        /// <param name="idlePlan">Animation played while hiding</param>
        /// <param name="runPlan">Animation played while running to the hiding position or fleeing</param>
        public HideSeekAgent(Model soldier, VisionAreasScene scene, AgentType agentType, Model player, AnimationPlan idlePlan, AnimationPlan runPlan)
        {
            this.soldier = soldier;
            this.scene = scene;
            this.agentType = agentType;
            this.player = player;
            this.idlePlan = idlePlan;
            this.runPlan = runPlan;

            follower = new PathFollower(soldier, RunSpeed);
            hideBehavior = new HideBehavior(this);
            fleeBehavior = new FleeBehavior(this);
        }

        /// <summary>Advances the state machine and the movement</summary>
        /// <param name="gameTime">Game time</param>
        public void Update(IGameTime gameTime)
        {
            // Being seen ends hiding and moving, starting the flee
            if (State != AIStates.Fleeing && hideBehavior.Test(gameTime))
            {
                StartFlee();
                return;
            }

            if (State == AIStates.Fleeing)
            {
                follower.Update(gameTime);
                if (fleeBehavior.Test(gameTime))
                {
                    soldier.AnimationController.ReplacePlan(idlePlan);
                    State = AIStates.Hiding;
                }
            }
            else if (State == AIStates.Moving)
            {
                follower.Update(gameTime);
                if (follower.Idle)
                {
                    soldier.AnimationController.ReplacePlan(idlePlan);
                    State = AIStates.Hiding;
                }
            }
        }
        private void StartFlee()
        {
            State = AIStates.Fleeing;
            fleeBehavior.Enter();
            if (follower.Idle)
            {
                // No route to the flee point: hide in place
                State = AIStates.Hiding;
            }
        }

        /// <summary>Moves the agent to the given point, running there</summary>
        /// <param name="point">Destination position</param>
        public void MoveTo(Vector3 point)
        {
            PathFindingPath path = FindRouteTo(point);
            if (path is null)
            {
                return;
            }

            SetRoute(path.GetPositions());
            State = AIStates.Moving;
        }

        /// <summary>Starts running along the given route</summary>
        /// <param name="path">Path points to follow</param>
        public void SetRoute(Vector3[] path)
        {
            follower.SetPath(path);
            soldier.AnimationController.ReplacePlan(runPlan);
        }

        /// <summary>Finds a navigation route from the agent to the given point</summary>
        /// <param name="point">Route destination</param>
        /// <returns>The route, or null when no route exists</returns>
        public PathFindingPath FindRouteTo(Vector3 point)
        {
            return scene.FindPath(agentType, soldier.Manipulator.Position, point);
        }

        /// <summary>Picks a random navigation point, preferably far from the player</summary>
        /// <returns>A random navigation point</returns>
        public Vector3 ChooseFleePoint()
        {
            Vector3 playerPosition = player.Manipulator.Position;
            for (int i = 0; i < FleePointAttempts; i++)
            {
                Vector3? candidate = scene.FindRandomNavigationPoint();
                if (candidate is null)
                {
                    break;
                }

                if (Vector3.DistanceSquared(candidate.Value, playerPosition) >= FleeMinDistance * FleeMinDistance)
                {
                    return candidate.Value;
                }
            }

            // No point far enough found: stay where the agent is
            return soldier.Manipulator.Position;
        }
    }
}