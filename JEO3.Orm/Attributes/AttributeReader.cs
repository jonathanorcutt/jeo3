using System.Reflection;

namespace JEO3.Orm
{
    internal sealed record TableInfo(string? Name, string Schema);
    internal sealed record KeyInfo(string? Name, bool IsPrimaryKey, bool IsForeignKey, bool IsDbGenerated);

    // The code generator emits JeoTable / JeoKey / JeoParent into the *generated* namespace so an entity assembly stays standalone. Matching on the attribute's
    // type name (instead of typeof) lets one scanner read generated entities, JEO3.Providers.Extensions entities and hand-written ones alike.
    internal static class AttributeReader
    {
        internal static bool IsEntity(Type type) => Find(type, "JeoTable") != null;
        internal static bool HasParent(PropertyInfo p) => Find(p, "JeoParent") != null;
        internal static bool IsNotMapped(PropertyInfo p) => Find(p, "NotMapped") != null;

        // JeoParent has no members today; ForeignKey is an optional extension (comma separated property names) used when naming conventions can't pick the FK
        internal static string? ReadParentForeignKey(PropertyInfo p) => Prop<string>(Find(p, "JeoParent"), "ForeignKey");

        internal static TableInfo? ReadTable(Type type)
        {
            var a = Find(type, "JeoTable");
            if (a == null) return null;
            var schema = Prop<string>(a, "Schema");
            return new TableInfo(Prop<string>(a, "Name"), string.IsNullOrWhiteSpace(schema) ? "dbo" : schema);
        }

        internal static KeyInfo? ReadKey(PropertyInfo p)
        {
            var a = Find(p, "JeoKey");
            return a == null ? null : new KeyInfo(Prop<string>(a, "Name"), Prop<bool>(a, "IsPrimaryKey"), Prop<bool>(a, "IsForeignKey"), Prop<bool>(a, "IsDbGenerated"));
        }

        private static Attribute? Find(MemberInfo member, string name)
            => member.GetCustomAttributes(false).OfType<Attribute>().FirstOrDefault(a => a.GetType().Name == name || a.GetType().Name == name + "Attribute");

        private static T? Prop<T>(Attribute? a, string name) => a?.GetType().GetProperty(name)?.GetValue(a) is T v ? v : default;
    }
}
