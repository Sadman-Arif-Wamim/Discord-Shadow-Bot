using System.Reflection;

namespace ShadowBot.Tests.Helpers;

/// <summary>
/// A tiny interface fake built on DispatchProxy. Members return configured values (by member
/// name, e.g. "get_User") or a harmless default, and every call is recorded.
/// </summary>
public class Fake : DispatchProxy
{
    private readonly Dictionary<string, object?> _returns = [];

    public List<(MethodInfo Method, object?[] Args)> Calls { get; } = [];

    public static (T Instance, Fake Fake) Create<T>(Dictionary<string, object?>? returns = null)
        where T : class
    {
        var instance = Create<T, Fake>();
        var fake = (Fake)(object)instance;
        foreach (var (name, value) in returns ?? [])
        {
            fake._returns[name] = value;
        }

        return (instance, fake);
    }

    public IEnumerable<(MethodInfo Method, object?[] Args)> CallsTo(string methodName) =>
        Calls.Where(c => c.Method.Name == methodName);

    public static T? Arg<T>((MethodInfo Method, object?[] Args) call, string parameterName)
    {
        var index = Array.FindIndex(call.Method.GetParameters(), p => p.Name == parameterName);
        return index < 0 ? throw new ArgumentException($"No parameter named {parameterName}") : (T?)call.Args[index];
    }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        ArgumentNullException.ThrowIfNull(targetMethod);
        Calls.Add((targetMethod, args ?? []));

        if (_returns.TryGetValue(targetMethod.Name, out var value))
        {
            return value;
        }

        var type = targetMethod.ReturnType;
        if (type == typeof(Task))
        {
            return Task.CompletedTask;
        }

        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Task<>))
        {
            var resultType = type.GetGenericArguments()[0];
            var result = resultType.IsValueType ? Activator.CreateInstance(resultType) : null;
            return typeof(Task).GetMethod(nameof(Task.FromResult))!.MakeGenericMethod(resultType).Invoke(null, [result]);
        }

        return type.IsValueType && type != typeof(void) ? Activator.CreateInstance(type) : null;
    }
}
