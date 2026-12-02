namespace ShadowBot.Clients;

/// <summary>
/// An external API failed: error status, timeout, network error or a response that could
/// not be parsed. <see cref="ApiName"/> is safe to show to users; the message is for logs.
/// </summary>
public sealed class ExternalApiException(string apiName, string message, Exception? innerException = null, bool isRateLimited = false)
    : Exception($"{apiName}: {message}", innerException)
{
    public string ApiName { get; } = apiName;

    public bool IsRateLimited { get; } = isRateLimited;
}
