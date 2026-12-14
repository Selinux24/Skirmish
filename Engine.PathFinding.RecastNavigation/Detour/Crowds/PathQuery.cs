using Engine.Mathematics;

namespace Engine.PathFinding.RecastNavigation.Detour.Crowds
{
    struct PathQuery
    {
        /// <summary>
        /// Queue reference
        /// </summary>
        public int R { get; set; }
        /// <summary>
        /// Path find start location.
        /// </summary>
        public Vector3 StartPos { get; set; }
        /// <summary>
        /// Path find end location.
        /// </summary>
        public Vector3 EndPos { get; set; }
        /// <summary>
        /// Start polygon reference
        /// </summary>
        public int StartRef { get; set; }
        /// <summary>
        /// End polygon reference
        /// </summary>
        public int EndRef { get; set; }
        /// <summary>
        /// Result.
        /// </summary>
        public SimplePath Path { get; set; }
        /// <summary>
        /// State.
        /// </summary>
        public Status Status { get; set; }
        /// <summary>
        /// Keep query alive
        /// </summary>
        public int KeepAlive { get; set; }
        /// <summary>
        /// Query filter
        /// </summary>
        public IGraphQueryFilter Filter { get; set; }

        /// <inheritdoc/>
        public readonly override string ToString()
        {
            return $"Poly({R}). {StartPos}=>{EndPos}. {Path}";
        }
    }
}
