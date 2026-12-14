// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Net;
using System.Net.Http.Headers;
using Recorded;

/// <summary>
/// Answers every request with the round drand served, so the named client's resilience pipeline runs without a
/// network.
/// </summary>
internal sealed class RecordedDrandHandler : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken
    )
    {
        var round = RecordedDocuments.Drand("public-34271222.json");
        var content = new ByteArrayContent(round);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
        return Task.FromResult(response);
    }
}
