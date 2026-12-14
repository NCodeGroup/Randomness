// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Net;
using System.Net.Http.Headers;
using Recorded;

/// <summary>
/// Answers every request with the round drand served, except one to the unavailable relay, which gets 503 Service
/// Unavailable, so the named client's resilience pipeline runs, and the beacon fails over to the next relay, without a
/// network.
/// </summary>
/// <param name="documentName">The file name of the recorded round document that each other response carries.</param>
/// <param name="unavailableHost">The host name of the relay that answers 503 to every request.</param>
internal sealed class RecordedDrandHandler(string documentName, string unavailableHost)
    : HttpMessageHandler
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

        var round = RecordedDocuments.Drand(documentName);
        var content = new ByteArrayContent(round);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
        return Task.FromResult(response);
    }
}
