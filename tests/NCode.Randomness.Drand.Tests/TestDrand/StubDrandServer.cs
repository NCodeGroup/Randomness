// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Net;
using System.Text;

namespace NCode.Randomness.Drand.Tests.TestDrand;

/// <summary>
/// Answers drand API requests from documents a test registers, records every request, and answers 404 for any other
/// request. A route registered by absolute address, such as <c>https://api2.drand.sh/&lt;path&gt;</c>, answers that
/// relay alone, and wins over a route registered by path, such as <c>/&lt;path&gt;</c>, which answers every relay.
/// </summary>
internal sealed class StubDrandServer : HttpMessageHandler, IHttpClientFactory
{
    private Dictionary<string, Func<HttpResponseMessage>> Routes { get; } =
        new(StringComparer.Ordinal);

    public List<string> Requests { get; } = [];

    public List<string> Addresses { get; } = [];

    public StubDrandServer Serve(string path, string body, string mediaType = "application/json")
    {
        Routes[path] = () =>
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(body, Encoding.UTF8, mediaType),
            };
        return this;
    }

    public StubDrandServer Answer(string path, HttpStatusCode status)
    {
        Routes[path] = () => new HttpResponseMessage(status);
        return this;
    }

    public StubDrandServer Fail(string path, Exception exception)
    {
        Routes[path] = () => throw exception;
        return this;
    }

    public StubDrandServer Respond(string path, Func<HttpResponseMessage> respond)
    {
        Routes[path] = respond;
        return this;
    }

    public HttpClient CreateClient(string name) => new(this, disposeHandler: false);

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken
    )
    {
        var path = request.RequestUri?.AbsolutePath ?? string.Empty;
        var address = request.RequestUri?.AbsoluteUri ?? string.Empty;
        Requests.Add(path);
        Addresses.Add(address);
        cancellationToken.ThrowIfCancellationRequested();
        var response =
            Routes.TryGetValue(address, out var route) || Routes.TryGetValue(path, out route)
                ? route()
                : new HttpResponseMessage(HttpStatusCode.NotFound);
        return Task.FromResult(response);
    }
}
