// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;

namespace Sporeo.BuildingBlocks.Infrastructure.Tests.Http;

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

    public static RecordingHandler Status(HttpStatusCode statusCode) =>
        new(_ => new HttpResponseMessage(statusCode));
}
