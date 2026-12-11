namespace JEO3.Core
{
    /// <summary>
    /// Utility for scanning CLR types and recursively discovering properties with specific attributes.
    /// Used to initialize caches of formatted property metadata for reflection-based code generation and type inspection.
    /// </summary>
    public sealed class MetadataScanner
    {
        #region Properties
        /// <summary>
        /// Gets the cache of formatted property display strings, keyed by full property path.
        /// </summary>
        private Dictionary<string, string> _formattedProperties { get; } = new();

        /// <summary>
        /// Tracks whether the scanner has performed initial type scanning.
        /// </summary>
        private bool _hasScannedTypes = false;
        #endregion

        #region Initialization
        public MetadataScanner()
        {
        }
        #endregion

        #region Discovery
        /// <summary>
        /// Scans a root type for properties decorated with a specific attribute type.
        /// Recursively traverses the type graph to discover all matching properties.
        /// </summary>
        /// <typeparam name="T">The attribute type to scan for</typeparam>
        /// <param name="rootType">The root type to start scanning from</param>
        /// <param name="attributeType">The attribute type to search for</param>
        private void ScanRootType<T>(Type rootType, T attributeType) where T : Attribute
        {
            var visitedTypes = new HashSet<Type>();
            DiscoverPropertiesRecursive(rootType, attributeType, visitedTypes);
        }

        /// <summary>
        /// Recursively discovers all properties in a type hierarchy that have the specified attribute.
        /// Stops traversal at primitive types, system types, and already-visited types to avoid infinite loops.
        /// </summary>
        /// <typeparam name="T">The attribute type to scan for</typeparam>
        /// <param name="type">The current type being scanned</param>
        /// <param name="attributeType">The attribute type to search for</param>
        /// <param name="visited">A set of already-visited types to prevent circular traversal</param>
        private void DiscoverPropertiesRecursive<T>(Type type, T attributeType, HashSet<Type> visited) where T : Attribute
        {
            if (type == null)
            {
                return;
            }

            var underlyingType = Nullable.GetUnderlyingType(type) ?? type;

            if (underlyingType.IsPrimitive || underlyingType == typeof(string) || underlyingType == typeof(DateTime))
            {
                return;
            }
            if (underlyingType.Name != null && underlyingType.Namespace.StartsWith("System"))
            {
                return;
            }
            if (!visited.Add(type))
            {
                return;
            }

            foreach (var prop in type.GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
            {
                var attr = prop.GetCustomAttributes(true);
                if (attr != null)
                {
                    string uniqueKey = $"{type.FullName}.{prop.Name}";
                    //FormattedProperties[uniqueKey] = attr.Format;
                }
                if (typeof(IEnumerable<>).IsAssignableFrom(prop.PropertyType))
                {
                    if (prop.PropertyType.IsGenericType)
                    {
                        foreach (var genericArg in prop.PropertyType.GetGenericArguments())
                        {
                            DiscoverPropertiesRecursive(genericArg, attributeType, visited);
                        }
                    }
                }
                else if ((prop.PropertyType.IsClass && prop.PropertyType != typeof(string)) ||
                    (prop.PropertyType.IsValueType && !prop.PropertyType.IsPrimitive && prop.PropertyType != typeof(DateTime) && !prop.PropertyType.IsEnum))
                {
                    DiscoverPropertiesRecursive(prop.PropertyType, attributeType, visited);
                }
            }
        }
        #endregion
    }
}
