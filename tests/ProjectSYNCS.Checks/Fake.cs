using System.Reflection;

/// <summary>
/// A Discord object for a check: the members given answer (« get_Id » for a property), any other gives
/// its type's default, a finished task when it returns one.
/// </summary>
public class Fake : DispatchProxy
{
    private readonly Dictionary<string, Func<object?[], object?>> _members = new();

    public static T Of<T>(params (string Member, Func<object?[], object?> Answer)[] members) where T : class
    {
        var made = Create<T, Fake>();
        foreach (var (member, answer) in members) ((Fake)(object)made)._members[member] = answer;
        return made;
    }

    protected override object? Invoke(MethodInfo? method, object?[]? args)
    {
        if (_members.TryGetValue(method!.Name, out var answer)) return answer(args ?? Array.Empty<object?>());
        var type = method.ReturnType;
        if (type == typeof(Task)) return Task.CompletedTask;
        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Task<>))
            return typeof(Task).GetMethod(nameof(Task.FromResult))!.MakeGenericMethod(type.GenericTypeArguments).Invoke(null, new[] { Default(type.GenericTypeArguments[0]) });
        return Default(type);
    }

    private static object? Default(Type type) => type.IsValueType && type != typeof(void) ? Activator.CreateInstance(type) : null;
}
