using System.Reflection;

namespace ShadowBot.Infrastructure;

public static class AppVersion
{
    /// <summary>The bot's version, e.g. "1.0.0", without any build metadata suffix.</summary>
    public static string Current { get; } = Read();

    private static string Read()
    {
        var version = typeof(AppVersion).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0";
        var plus = version.IndexOf('+');
        return plus >= 0 ? version[..plus] : version;
    }
}
