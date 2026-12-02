using System.Net;
using System.Text;

namespace ShadowBot.Tests.Helpers;

/// <summary>An HttpMessageHandler that returns canned responses and records the requests it saw.</summary>
public sealed class StubHttpMessageHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond)
    : HttpMessageHandler
{
    public List<Uri> RequestUris { get; } = [];

    public Uri LastRequestUri => RequestUris[^1];

    public static StubHttpMessageHandler Json(string json, HttpStatusCode status = HttpStatusCode.OK) =>
        new((_, _) => Task.FromResult(JsonResponse(json, status)));

    public static StubHttpMessageHandler Status(HttpStatusCode status, string body = "") =>
        new((_, _) => Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) }));

    public static StubHttpMessageHandler Throws(Exception exception) =>
        new((_, _) => Task.FromException<HttpResponseMessage>(exception));

    /// <summary>Picks the response from the request URI, for clients that call more than one endpoint.</summary>
    public static StubHttpMessageHandler Route(Func<Uri, HttpResponseMessage> route) =>
        new((request, _) => Task.FromResult(route(request.RequestUri!)));

    public static HttpResponseMessage JsonResponse(string json, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    public HttpClient CreateClient(Uri baseAddress) => new(this) { BaseAddress = baseAddress };

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        RequestUris.Add(request.RequestUri!);
        return respond(request, cancellationToken);
    }
}
