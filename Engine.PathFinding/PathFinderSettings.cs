using Engine.Mathematics;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;

namespace Engine.PathFinding
{
    /// <summary>
    /// Path finder settings
    /// </summary>
    [Serializable]
    public abstract class PathFinderSettings
    {
        /// <summary>
        /// Backend-specific parameters. The engine only transports them: each backend
        /// defines its own keys and applies them to its own settings with
        /// <see cref="ApplyParameters"/>.
        /// </summary>
        private readonly Dictionary<string, object> parameters = [];

        /// <summary>
        /// Path Finder bounds
        /// </summary>
        public BoundingBox? Bounds { get; set; } = null;
        /// <summary>
        /// Enables debug information
        /// </summary>
        public bool EnableDebugInfo { get; set; } = false;

        /// <summary>
        /// Sets a backend parameter.
        /// </summary>
        /// <param name="name">Parameter name</param>
        /// <param name="value">Parameter value</param>
        public void Set(string name, object value)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            ArgumentNullException.ThrowIfNull(value);

            parameters[name] = value;
        }
        /// <summary>
        /// Gets a backend parameter.
        /// </summary>
        /// <typeparam name="T">Parameter type</typeparam>
        /// <param name="name">Parameter name</param>
        /// <returns>The parameter value</returns>
        public T Get<T>(string name)
        {
            if (!parameters.TryGetValue(name, out var value))
            {
                throw new KeyNotFoundException($"Parameter '{name}' was not set.");
            }
            if (value is T typed)
            {
                return typed;
            }
            throw new InvalidCastException($"Parameter '{name}' is not of type '{typeof(T).Name}'.");
        }
        /// <summary>
        /// Checks whether a backend parameter exists.
        /// </summary>
        /// <param name="name">Parameter name</param>
        /// <returns>True if the parameter was set</returns>
        public bool Has(string name) => parameters.ContainsKey(name);
        /// <summary>
        /// Removes a backend parameter.
        /// </summary>
        /// <param name="name">Parameter name</param>
        /// <returns>True if the parameter was removed</returns>
        public bool Remove(string name) => parameters.Remove(name);

        /// <summary>
        /// Applies the pending parameters to this instance by property name. Backends
        /// call it before consuming their own settings; unknown names throw.
        /// </summary>
        public void ApplyParameters()
        {
            if (parameters.Count == 0)
            {
                return;
            }

            foreach (var (name, value) in parameters)
            {
                var property = GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
                if (property is null || !property.CanWrite)
                {
                    throw new ArgumentException($"Unknown parameter '{name}' for '{GetType().Name}'.");
                }

                var type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
                object converted = value;
                if (type.IsEnum)
                {
                    converted = value is string enumName
                        ? Enum.Parse(type, enumName, ignoreCase: true)
                        : Enum.ToObject(type, value);
                }
                else if (!type.IsInstanceOfType(value))
                {
                    converted = Convert.ChangeType(value, type, CultureInfo.InvariantCulture);
                }

                property.SetValue(this, converted);
            }
        }
    }
}
