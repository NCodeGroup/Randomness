// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Net;
using System.Net.Http.Headers;
using NCode.Randomness.Drand;
using Recorded;

/// <summary>
/// Answers every request with a round drand served, the default chain's for a path under its chain hash and the
/// quicknet round otherwise, except one to the unavailable relay, which gets 503 Service Unavailable, so the named
/// client's resilience pipeline runs, and the beacon fails over to the next relay, without a network.
/// </summary>
/// <param name="documentName">The file name of the recorded quicknet round document.</param>
/// <param name="defaultChainDocumentName">The file name of the recorded default chain round document.</param>
/// <param name="unavailableHost">The host name of the relay that answers 503 to every request.</param>
internal sealed class RecordedDrandHandler(
    string documentName,
    string defaultChainDocumentName,
    string unavailableHost
) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken
    )
    {
        if (request.RequestUri?.Host == unavailableHost)
        {
            var unavailable = new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
            return Task.FromResult(unavailable);
        }

        var path = request.RequestUri?.AbsolutePath ?? string.Empty;
        var defaultChain = path.StartsWith(
            $"/{DrandDefaultChain.ChainHash}/",
            StringComparison.Ordinal
        );
        var name = defaultChain ? defaultChainDocumentName : documentName;
        var round = RecordedDocuments.Drand(name);
        var content = new ByteArrayContent(round);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
        return Task.FromResult(response);
    }
}
