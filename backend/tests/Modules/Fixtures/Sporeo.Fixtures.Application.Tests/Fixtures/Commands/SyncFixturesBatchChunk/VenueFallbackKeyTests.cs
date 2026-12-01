// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Sporeo.Fixtures.Application.Fixtures.Commands.SyncFixturesBatchChunk;

namespace Sporeo.Fixtures.Application.Tests.Fixtures.Commands.SyncFixturesBatchChunk;

public sealed class VenueFallbackKeyTests
{
    [Fact]
    public void From_ShouldReplaceSpacesWithHyphensAndLowercase()
    {
        var result = VenueFallbackKey.From("Campos de Sport de El Sardinero");

        result.Should().Be("fallback-campos-de-sport-de-el-sardinero");
    }

    [Fact]
    public void From_ShouldTrimSurroundingWhitespaceBeforeBuildingTheKey()
    {
        var result = VenueFallbackKey.From("  Anfield  ");

        result.Should().Be("fallback-anfield");
    }

    [Theory]
    [InlineData("fallback-anfield", true)]
    [InlineData("FALLBACK-anfield", false)]
    [InlineData("12345", false)]
    [InlineData("", false)]
    public void IsFallback_ShouldDetectOnlyTheOrdinalPrefix(string providerId, bool expected)
    {
        var result = VenueFallbackKey.IsFallback(providerId);

        result.Should().Be(expected);
    }

    [Fact]
    public void IsFallback_ShouldAcceptKeysProducedByFrom()
    {
        var key = VenueFallbackKey.From("Anfield Road");

        VenueFallbackKey.IsFallback(key).Should().BeTrue();
    }
}
