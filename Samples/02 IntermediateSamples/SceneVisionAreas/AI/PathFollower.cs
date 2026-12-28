using Engine;
using Engine.BuiltIn.Components.Models;
using Engine.Mathematics;
using System;

namespace IntermediateSamples.SceneVisionAreas.AI
{
    /// <summary>
    /// Moves a model along a path of points at a constant speed, rotating toward each point
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    /// <param name="mover">Model moved along the path</param>
    /// <param name="speed">Movement speed in units per second</param>
    public class PathFollower(Model mover, float speed)
    {
        private const float PointReachDistance = 0.3f;
        private const float RotateBlend = 0.12f;

        private Vector3[] path = null;
        private int index;

        /// <summary>Gets whether there is no active path</summary>
        public bool Idle => path is null;

        /// <summary>Starts following the given path</summary>
        /// <param name="path">Path points to follow</param>
        public void SetPath(Vector3[] path)
        {
            this.path = path;
            this.index = 0;
        }

        /// <summary>Moves the model toward the next point of the path</summary>
        /// <param name="gameTime">Game time</param>
        public void Update(IGameTime gameTime)
        {
            if (path is null || index >= path.Length)
            {
                return;
            }

            Vector3 target = path[index];
            Vector3 position = mover.Manipulator.Position;
            Vector3 delta = target - position;
            delta.Y = 0f;
            float distance = delta.Length();

            if (distance <= PointReachDistance)
            {
                index++;
                if (index >= path.Length)
                {
                    path = null;
                }

                return;
            }

            float step = MathF.Min(speed * gameTime.ElapsedSeconds, distance);
            mover.Manipulator.SetPosition(position + Vector3.Normalize(delta) * step);
            mover.Manipulator.RotateTo(target, Vector3.Up, Axis.Y, RotateBlend);
        }
    }
}