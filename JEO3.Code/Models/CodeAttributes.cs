namespace JEO3.Code
{
    internal static class CodeAttributes
    {
        internal static string GetParentAttributeClass(string nameSpace) => @"
namespace " + nameSpace + @"
{
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
    public sealed class JeoParentAttribute : Attribute { }
}";
        internal static string GetTableAttributeClass(string nameSpace) => @"
namespace " + nameSpace + @"
{
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
    public class JeoTable : Attribute
    {
        public string Name { get; set; }
        public string Schema { get; set; } = ""dbo"";
    }
}";
        internal static string GetKeyAttributeClass(string nameSpace) => @"
namespace " + nameSpace + @"
{
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
    public class JeoKey : Attribute
    {
        public string Name { get; set; } = string.Empty;
        public bool IsPrimaryKey { get; set; }
        public bool IsForeignKey { get; set; }
        public bool IsDbGenerated { get; set; } // e.g., IDENTITY or Default values
    }
}";
    }
}
