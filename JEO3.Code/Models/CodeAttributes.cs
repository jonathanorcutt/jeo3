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
        public string? ParentPropertyName { get; set; }
    }
}";


        internal static string NewAttributesToUse = @"

[AttributeUsage(AttributeTargets.Class)] public sealed class JeoTableAttribute : Attribute { public string Name { get; set; } public string Schema { get; set; } = ""dbo""; public bool IsView { get; set; } }

[AttributeUsage(AttributeTargets.Property)] public sealed class JeoColumnAttribute : Attribute { public string Name { get; set; } public string? DbType { get; set; } public bool IsNullable { get; set; } public bool IsDbGenerated { get; set; } public int Ordinal { get; set; } }

[AttributeUsage(AttributeTargets.Property)] public sealed class JeoPrimaryKeyAttribute : Attribute { public int Ordinal { get; set; } = 1; }

[AttributeUsage(AttributeTargets.Property, AllowMultiple = true)] public sealed class JeoForeignKeyAttribute : Attribute { public string Constraint { get; set; } public int Ordinal { get; set; } = 1; public Type ReferencedType { get; set; } public string ReferencedColumn { get; set; } }

[AttributeUsage(AttributeTargets.Property)] public sealed class JeoReferenceAttribute : Attribute { public string Constraint { get; set; } }   // was JeoParent

[AttributeUsage(AttributeTargets.Property)] public sealed class JeoCollectionAttribute : Attribute { public string Constraint { get; set; } }  // new";
    }
}
