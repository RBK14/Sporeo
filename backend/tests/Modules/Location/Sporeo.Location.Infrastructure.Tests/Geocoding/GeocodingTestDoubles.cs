using System.Net;
using System.Text;

namespace Sporeo.Location.Infrastructure.Tests.Geocoding;

internal sealed class RecordingHandler(Func<HttpRequestMessage, HttpResponseMessage> factory) : HttpMessageHandler
{
    public int CallCount { get; private set; }

    public List<Uri> RequestUris { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        CallCount++;
        RequestUris.Add(request.RequestUri!);
        return Task.FromResult(factory(request));
    }

    public static RecordingHandler Json(string json, HttpStatusCode statusCode = HttpStatusCode.OK) =>
        new(_ => new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        });

    public static RecordingHandler Status(HttpStatusCode statusCode) =>
        new(_ => new HttpResponseMessage(statusCode));
}
