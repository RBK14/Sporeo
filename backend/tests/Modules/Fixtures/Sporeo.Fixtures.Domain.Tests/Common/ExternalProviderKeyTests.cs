// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Text.Json;
using FluentAssertions;
using Sporeo.Fixtures.Domain.Common;
using Sporeo.Fixtures.Domain.Common.ExternalProviders;

namespace Sporeo.Fixtures.Domain.Tests.Common;

public class ExternalProviderKeyTests
{
    [Theory]
    [InlineData("thesportsdb")]
    [InlineData("api-football")]
    [InlineData("provider2")]
    public void Create_WithLowercaseLettersDigitsAndHyphens_ShouldSucceed(string value)
    {
        var result = ExternalProviderKey.Create(value);

        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be(value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("TheSportsDB")]
    [InlineData("the sportsdb")]
    [InlineData("the_sportsdb")]
    [InlineData("thesportsdb ")]
    public void Create_WithInvalidValue_ShouldFail(string? value)
    {
        var result = ExternalProviderKey.Create(value);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(Errors.ExternalProvider.InvalidKey);
    }

    [Fact]
    public void Create_WithTooLongValue_ShouldFail()
    {
        var result = ExternalProviderKey.Create(new string('a', FieldLengths.ProviderKey + 1));

        result.Error.Should().Be(Errors.ExternalProvider.InvalidKey);
    }

    [Fact]
    public void Keys_WithTheSameValue_ShouldBeEqual()
    {
        ExternalProviderKey.Create("thesportsdb").Value.Should().Be(ExternalProviderKey.FromValue("thesportsdb"));
        (ExternalProviderKey.FromValue("thesportsdb") == ExternalProviderKey.FromValue("other")).Should().BeFalse();
    }

    [Theory]
    [InlineData("TheSportsDB")]
    [InlineData(" thesportsdb ")]
    public void FromValue_ShouldNormalizeAStoredKey(string storedValue)
    {
        ExternalProviderKey.FromValue(storedValue).Value.Should().Be("thesportsdb");
    }

    [Fact]
    public void Json_ShouldSerializeTheKeyAsAPlainString()
    {
        var json = JsonSerializer.Serialize(new { Key = ExternalProviderKey.FromValue("thesportsdb") });

        json.Should().Be("""{"Key":"thesportsdb"}""");
        JsonSerializer.Deserialize<ExternalProviderKey>("\"thesportsdb\"").Should().Be(ExternalProviderKey.FromValue("thesportsdb"));
    }
}

public class ExternalProviderRefTests
{
    private static readonly ExternalProviderKey Key = ExternalProviderKey.FromValue("thesportsdb");

    [Fact]
    public void Create_WithProviderId_ShouldSucceed()
    {
        var result = ExternalProviderRef.Create(Key, "4328");

        result.IsSuccess.Should().BeTrue();
        result.Value.ProviderKey.Should().Be(Key);
        result.Value.ProviderId.Should().Be("4328");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Create_WithoutProviderId_ShouldFail(string? providerId)
    {
        var result = ExternalProviderRef.Create(Key, providerId);

        result.Error.Should().Be(Errors.ExternalProvider.EmptyProviderId);
    }

    [Fact]
    public void Create_WithTooLongProviderId_ShouldFail()
    {
        var result = ExternalProviderRef.Create(Key, new string('1', FieldLengths.ProviderId + 1));

        result.Error.Should().Be(Errors.ExternalProvider.ProviderIdTooLong);
    }

    [Fact]
    public void FromValues_WithMissingPart_ShouldReturnNull()
    {
        ExternalProviderRef.FromValues(null, "4328").Should().BeNull();
        ExternalProviderRef.FromValues(Key, null).Should().BeNull();
        ExternalProviderRef.FromValues(Key, "4328").Should().Be(ExternalProviderRef.Create(Key, "4328").Value);
    }
}
