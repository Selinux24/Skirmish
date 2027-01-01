using Engine.BuiltIn.Components.Foliage;
using Engine.Mathematics;
using System;

namespace Engine
{
    /// <summary>
    /// Global variables 
    /// </summary>
    public class GameEnvironment : IHasGameState
    {
        /// <summary>
        /// Degree of paralelism
        /// </summary>
        public static readonly int DegreeOfParalelism = (int)MathF.Ceiling(Environment.ProcessorCount * 0.75f * 2.0f);

        /// <summary>
        /// Frame time
        /// </summary>
        public static float FrameTime { get; set; } = 1f / 60f;
        /// <summary>
        /// Double click interval
        /// </summary>
        public static float DoubleClickTime { get; set; } = 500;

        /// <summary>
        /// Background color
        /// </summary>
        public Color4 Background { get; set; } = Color4.Black;
        /// <summary>
        /// Gravity
        /// </summary>
        public Vector3 Gravity { get; set; } = new Vector3(0f, -9.8f, 0f);
        /// <summary>
        /// Wind direction
        /// </summary>
        public Vector3 WindDirection { get; set; } = Vector3.Zero;
        /// <summary>
        /// Wind strength
        /// </summary>
        public float WindStrength { get; set; }
        /// <summary>
        /// Wind shape parameters
        /// </summary>
        public WindParameters WindShape { get; set; } = new();

        /// <summary>
        /// Maximum distance for high level of detail models
        /// </summary>
        private float lodDistanceHigh = 100f;
        /// <summary>
        /// Maximum distance for medium level of detail models
        /// </summary>
        private float lodDistanceMedium = 200f;
        /// <summary>
        /// Maximum distance for low level of detail models
        /// </summary>
        private float lodDistanceLow = 500f;
        /// <summary>
        /// Maximum distance for minimum level of detail models
        /// </summary>
        private float lodDistanceMinimum = 1000f;

        /// <summary>
        /// The engine will discard all lights where: Distance / light radius < threshold
        /// </summary>
        private float shadowRadiusDistanceThreshold = 0.25f;

        /// <summary>
        /// Maximum distance for High level detailed shadows
        /// </summary>
        private float shadowDistanceHigh = 2f;
        /// <summary>
        /// Maximum distance for Medium level detailed shadows
        /// </summary>
        private float shadowDistanceMedium = 10f;
        /// <summary>
        /// Maximum distance for Low level detailed shadows
        /// </summary>
        private float shadowDistanceLow = 50f;

        /// <summary>
        /// Maximum distance for high level of detail models
        /// </summary>
        public float LODDistanceHigh
        {
            get
            {
                return lodDistanceHigh;
            }
            set
            {
                if (!MathUtils.NearEqual(lodDistanceHigh, value))
                {
                    lodDistanceHigh = value;

                    Modified = true;
                }
            }
        }
        /// <summary>
        /// Maximum distance for medium level of detail models
        /// </summary>
        public float LODDistanceMedium
        {
            get
            {
                return lodDistanceMedium;
            }
            set
            {
                if (!MathUtils.NearEqual(lodDistanceMedium, value))
                {
                    lodDistanceMedium = value;

                    Modified = true;
                }
            }
        }
        /// <summary>
        /// Maximum distance for low level of detail models
        /// </summary>
        public float LODDistanceLow
        {
            get
            {
                return lodDistanceLow;
            }
            set
            {
                if (!MathUtils.NearEqual(lodDistanceLow, value))
                {
                    lodDistanceLow = value;

                    Modified = true;
                }
            }
        }
        /// <summary>
        /// Maximum distance for minimum level of detail models
        /// </summary>
        public float LODDistanceMinimum
        {
            get
            {
                return lodDistanceMinimum;
            }
            set
            {
                if (!MathUtils.NearEqual(lodDistanceMinimum, value))
                {
                    lodDistanceMinimum = value;

                    Modified = true;
                }
            }
        }
        /// <summary>
        /// The engine will discard all lights where: Distance / light radius < threshold
        /// </summary>
        public float ShadowRadiusDistanceThreshold
        {
            get
            {
                return shadowRadiusDistanceThreshold;
            }
            set
            {
                if (!MathUtils.NearEqual(shadowRadiusDistanceThreshold, value))
                {
                    shadowRadiusDistanceThreshold = value;

                    Modified = true;
                }
            }
        }

        /// <summary>
        /// Maximum distance for High level detailed shadows
        /// </summary>
        public float ShadowDistanceHigh
        {
            get
            {
                return shadowDistanceHigh;
            }
            set
            {
                if (!MathUtils.NearEqual(shadowDistanceHigh, value))
                {
                    shadowDistanceHigh = value;

                    Modified = true;
                }
            }
        }
        /// <summary>
        /// Maximum distance for Medium level detailed shadows
        /// </summary>
        public float ShadowDistanceMedium
        {
            get
            {
                return shadowDistanceMedium;
            }
            set
            {
                if (!MathUtils.NearEqual(shadowDistanceMedium, value))
                {
                    shadowDistanceMedium = value;

                    Modified = true;
                }
            }
        }
        /// <summary>
        /// Maximum distance for Low level detailed shadows
        /// </summary>
        public float ShadowDistanceLow
        {
            get
            {
                return shadowDistanceLow;
            }
            set
            {
                if (!MathUtils.NearEqual(shadowDistanceLow, value))
                {
                    shadowDistanceLow = value;

                    Modified = true;
                }
            }
        }
        /// <summary>
        /// Shadow map sampling distances
        /// </summary>
        public float[] CascadeShadowMapsDistances
        {
            get
            {
                return
                [
                    shadowDistanceHigh,
                    shadowDistanceMedium,
                    shadowDistanceLow,
                ];
            }
        }

        /// <summary>
        /// Time of day controller
        /// </summary>
        public TimeOfDay TimeOfDay { get; private set; } = new TimeOfDay();

        /// <summary>
        /// Environment modified flag
        /// </summary>
        public bool Modified { get; private set; } = false;

        /// <summary>
        /// Updates the task list
        /// </summary>
        /// <param name="gameTime">Game time</param>
        public bool Update(IGameTime gameTime)
        {
            TimeOfDay.Update(gameTime);

            if (Modified)
            {
                Modified = false;

                return true;
            }

            return false;
        }

        /// <summary>
        /// Gets the level of detail
        /// </summary>
        /// <param name="origin">Origin</param>
        /// <param name="coarseBoundingSphere">Coarse bounding sphere</param>
        /// <param name="localTransform">Local transform</param>
        /// <returns>Returns the level of detail</returns>
        public LevelOfDetail GetLOD(Vector3 origin, BoundingSphere? coarseBoundingSphere, Matrix4x4 localTransform)
        {
            Vector3 position = localTransform.TranslationVector;
            float radius = 0f;

            if (coarseBoundingSphere.HasValue)
            {
                position = coarseBoundingSphere.Value.Center;
                radius = coarseBoundingSphere.Value.Radius;
            }

            float dist = Vector3.Distance(position, origin) - radius;
            if (dist < LODDistanceHigh)
            {
                return LevelOfDetail.High;
            }
            else if (dist < LODDistanceMedium)
            {
                return LevelOfDetail.Medium;
            }
            else if (dist < LODDistanceLow)
            {
                return LevelOfDetail.Low;
            }
            else if (dist < LODDistanceMinimum)
            {
                return LevelOfDetail.Minimum;
            }
            else
            {
                return LevelOfDetail.None;
            }
        }

        /// <summary>
        /// Gets the level of detail distances packed into a vector
        /// </summary>
        /// <returns>Returns a vector with high, medium and low level of detail distances</returns>
        public Vector3 GetLODDistances()
        {
            return new Vector3(LODDistanceHigh, LODDistanceMedium, LODDistanceLow);
        }

        /// <inheritdoc/>
        public IGameState GetState()
        {
            return new GameEnvironmentState
            {
                Background = Background,
                Gravity = Gravity,
                WindDirection = WindDirection,
                WindStrength = WindStrength,
                WindShape = WindShape,
                LodDistanceHigh = lodDistanceHigh,
                LodDistanceMedium = lodDistanceMedium,
                LodDistanceLow = lodDistanceLow,
                LodDistanceMinimum = lodDistanceMinimum,
                ShadowDistanceHigh = shadowDistanceHigh,
                ShadowDistanceMedium = shadowDistanceMedium,
                ShadowDistanceLow = shadowDistanceLow,
                ShadowRadiusDistanceThreshold = shadowRadiusDistanceThreshold,
                TimeOfDay = TimeOfDay,
            };
        }
        /// <inheritdoc/>
        public void SetState(IGameState state)
        {
            if (state is not GameEnvironmentState environmentState)
            {
                return;
            }

            Background = environmentState.Background;
            Gravity = environmentState.Gravity;
            WindDirection = environmentState.WindDirection;
            WindStrength = environmentState.WindStrength;
            WindShape = environmentState.WindShape;
            lodDistanceHigh = environmentState.LodDistanceHigh;
            lodDistanceMedium = environmentState.LodDistanceMedium;
            lodDistanceLow = environmentState.LodDistanceLow;
            lodDistanceMinimum = environmentState.LodDistanceMinimum;
            shadowDistanceHigh = environmentState.ShadowDistanceHigh;
            shadowDistanceMedium = environmentState.ShadowDistanceMedium;
            shadowDistanceLow = environmentState.ShadowDistanceLow;
            shadowRadiusDistanceThreshold = environmentState.ShadowRadiusDistanceThreshold;
            TimeOfDay = environmentState.TimeOfDay;
        }
    }
}
