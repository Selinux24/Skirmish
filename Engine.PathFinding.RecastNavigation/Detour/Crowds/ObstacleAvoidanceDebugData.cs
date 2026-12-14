using Engine.Mathematics;

namespace Engine.PathFinding.RecastNavigation.Detour.Crowds
{
    /// <summary>
    /// Obstacle avoidance debug data
    /// </summary>
    public struct ObstacleAvoidanceDebugData
    {
        /// <summary>
        /// Data array
        /// </summary>
        private readonly DebugData[] data;

        /// <summary>
        /// Number of samples
        /// </summary>
        public int Nsamples { get; set; }
        /// <summary>
        /// Maximum samples
        /// </summary>
        public int MaxSamples { get; set; }

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="maxSamples">Maximum samples</param>
        public ObstacleAvoidanceDebugData(int maxSamples)
        {
            MaxSamples = maxSamples;

            data = new DebugData[MaxSamples];
        }

        /// <summary>
        /// Resets the debug data
        /// </summary>
        public void Reset()
        {
            Nsamples = 0;
        }
        /// <summary>
        /// Adds a sample
        /// </summary>
        /// <param name="vel"></param>
        /// <param name="ssize"></param>
        /// <param name="pen"></param>
        /// <param name="vpen"></param>
        /// <param name="vcpen"></param>
        /// <param name="spen"></param>
        /// <param name="tpen"></param>
        public void AddSample(Vector3 vel, float ssize, float pen, float vpen, float vcpen, float spen, float tpen)
        {
            if (Nsamples >= MaxSamples)
            {
                return;
            }

            data[Nsamples++] = new()
            {
                Vel = vel,
                Ssize = ssize,
                Pen = pen,
                Vpen = vpen,
                Vcpen = vcpen,
                Spen = spen,
                Tpen = tpen,
            };
        }
        /// <summary>
        /// Normalizes the samples
        /// </summary>
        public readonly void NormalizeSamples()
        {
            DebugData.NormalizeArray(data, Nsamples);
        }
    }
}