// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Net;
using System.Net.Http.Headers;
using Recorded;

/// <summary>
/// Answers every request with the round drand served, so the named client's resilience pipeline runs without a
/// network.
/// </summary>
/// <param name="documentName">The file name of the recorded round document that every response carries.</param>
internal sealed class RecordedDrandHandler(string documentName) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken
    )
    {
        var round = RecordedDocuments.Drand(documentName);
        var content = new ByteArrayContent(round);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
        return Task.FromResult(response);
    }
}
