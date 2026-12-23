using System;
using System.Collections.Generic;

namespace Engine.PathFinding
{
    /// <summary>
    /// Pathfinder registration manager. Mirrors the content loader registration
    /// pattern: pathfinders register themselves once at startup and scenes select
    /// the active one.
    /// </summary>
    public static class GamePathFinderManager
    {
        /// <summary>
        /// Registered pathfinders
        /// </summary>
        private static readonly Dictionary<string, IPathFinder> backends = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Gets or sets the active pathfinder
        /// </summary>
        public static IPathFinder Current { get; set; }

        /// <summary>
        /// Registers a new pathfinder. The first registered pathfinder becomes the current one.
        /// </summary>
        /// <typeparam name="T">Pathfinder type</typeparam>
        /// <returns>True if the pathfinder was registered; false if the name is empty or duplicated</returns>
        public static bool RegisterPathFinder<T>() where T : class, IPathFinder, new()
        {
            var pathFinder = new T();
            if (string.IsNullOrWhiteSpace(pathFinder.Name) || backends.ContainsKey(pathFinder.Name))
            {
                return false;
            }

            backends[pathFinder.Name] = pathFinder;
            Current ??= pathFinder;

            return true;
        }

        /// <summary>
        /// Selects the registered pathfinder with the specified name as the current one.
        /// </summary>
        /// <param name="name">Backend name</param>
        /// <returns>True if the backend was found and selected</returns>
        public static bool Use(string name)
        {
            if (backends.TryGetValue(name ?? string.Empty, out var backend))
            {
                Current = backend;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Gets the registered pathfinder names.
        /// </summary>
        public static IEnumerable<string> Names => backends.Keys;
    }
}