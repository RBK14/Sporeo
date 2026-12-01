// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Sporeo.BuildingBlocks.Infrastructure.Http;

namespace Sporeo.BuildingBlocks.Infrastructure.Tests.Http;

public sealed class ProviderBaseUrlTests
{
    [Theory]
    [InlineData("https://www.thesportsdb.com/api/v1/json/")]
    [InlineData("https://localhost:8443/")]
    [InlineData("http://localhost:5190/thesportsdb/")]
    [InlineData("http://127.0.0.1:5190/")]
    [InlineData("http://[::1]:5190/")]
    public void IsAllowed_WithHttpsOrLoopbackHttp_ShouldBeTrue(string baseUrl)
    {
        ProviderBaseUrl.IsAllowed(baseUrl).Should().BeTrue();
    }

    [Theory]
    [InlineData("http://www.thesportsdb.com/api/v1/json/")]
    [InlineData("http://10.0.0.5:5190/")]
    [InlineData("ftp://localhost/")]
    [InlineData("/relative/path")]
    [InlineData("")]
    [InlineData(null)]
    public void IsAllowed_WithRemoteHttpOrInvalidUrl_ShouldBeFalse(string? baseUrl)
    {
        ProviderBaseUrl.IsAllowed(baseUrl).Should().BeFalse();
    }
}
