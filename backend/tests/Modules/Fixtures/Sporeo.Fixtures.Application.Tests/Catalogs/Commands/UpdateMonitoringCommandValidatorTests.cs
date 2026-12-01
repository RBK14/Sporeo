// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Sporeo.Fixtures.Application.Catalogs.Commands.UpdateMonitoring;
using AppErrors = Sporeo.Fixtures.Application.Common.Errors;

namespace Sporeo.Fixtures.Application.Tests.Catalogs.Commands;

public sealed class UpdateMonitoringCommandValidatorTests
{
    private const string Provider = "thesportsdb";

    private readonly UpdateMonitoringCommandValidator _validator = new();

    [Fact]
    public void Validate_WithValidCommand_ShouldSucceed()
    {
        var result = _validator.Validate(CreateCommand());

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithoutSports_ShouldFailWithInvalidRequest()
    {
        var result = _validator.Validate(new UpdateMonitoringCommand([]));

        result.Errors.Should().ContainSingle(error => error.ErrorCode == AppErrors.Catalog.InvalidRequest.Code);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_WithBlankSportProviderId_ShouldFailWithInvalidRequest(string providerId)
    {
        var command = CreateCommand(sportProviderId: providerId);

        var result = _validator.Validate(command);

        result.Errors.Should().ContainSingle(error => error.ErrorCode == AppErrors.Catalog.InvalidRequest.Code);
    }

    [Theory]
    [InlineData("TheSportsDB")]
    [InlineData("unknown-provider")]
    public void Validate_WithUnknownSportProviderKey_ShouldFailWithUnknownProvider(string providerKey)
    {
        var command = CreateCommand(sportProviderKey: providerKey);

        var result = _validator.Validate(command);

        result.Errors.Should().ContainSingle(error => error.ErrorCode == AppErrors.Catalog.UnknownProvider.Code);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_WithBlankLeagueProviderId_ShouldFailWithInvalidRequest(string providerId)
    {
        var command = CreateCommand(leagueProviderId: providerId);

        var result = _validator.Validate(command);

        result.Errors.Should().ContainSingle(error => error.ErrorCode == AppErrors.Catalog.InvalidRequest.Code);
    }

    [Theory]
    [InlineData("TheSportsDB")]
    [InlineData("unknown-provider")]
    public void Validate_WithUnknownLeagueProviderKey_ShouldFailWithUnknownProvider(string providerKey)
    {
        var command = CreateCommand(leagueProviderKey: providerKey);

        var result = _validator.Validate(command);

        result.Errors.Should().ContainSingle(error => error.ErrorCode == AppErrors.Catalog.UnknownProvider.Code);
    }

    private static UpdateMonitoringCommand CreateCommand(
        string sportProviderId = "sport-1",
        string sportProviderKey = Provider,
        string leagueProviderId = "league-1",
        string leagueProviderKey = Provider) =>
        new([new UpdateMonitoringSportDto(
            null,
            sportProviderId,
            sportProviderKey,
            [new UpdateMonitoringLeagueDto(null, leagueProviderId, leagueProviderKey, true)])]);
}
