using System.Linq.Expressions;
using System.Reflection;

namespace JEO3.Orm
{
    internal static class Accessors
    {
        internal static Func<object, object?> Getter(PropertyInfo p)
        {
            var o = Expression.Parameter(typeof(object), "o");
            var body = Expression.Convert(Expression.Property(Expression.Convert(o, p.DeclaringType!), p), typeof(object));
            return Expression.Lambda<Func<object, object?>>(body, o).Compile();
        }

        // Calls the setter method directly so private / init-only setters work too
        internal static Action<object, object?> Setter(PropertyInfo p)
        {
            var o = Expression.Parameter(typeof(object), "o");
            var v = Expression.Parameter(typeof(object), "v");
            var body = Expression.Call(Expression.Convert(o, p.DeclaringType!), p.SetMethod!, Expression.Convert(v, p.PropertyType));
            return Expression.Lambda<Action<object, object?>>(body, o, v).Compile();
        }

        internal static Func<object> Factory(Type type)
        {
            if (type.GetConstructor(Type.EmptyTypes) is { IsPublic: true }) return Expression.Lambda<Func<object>>(Expression.Convert(Expression.New(type), typeof(object))).Compile();
            if (type.GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, Type.EmptyTypes) == null) throw new InvalidOperationException($"Entity {type.Name} needs a parameterless constructor.");
            return () => Activator.CreateInstance(type, nonPublic: true)!;
        }
    }
}
