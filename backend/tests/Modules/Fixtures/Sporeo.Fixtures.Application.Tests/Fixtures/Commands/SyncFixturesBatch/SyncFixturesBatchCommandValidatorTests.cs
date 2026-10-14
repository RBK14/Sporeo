using FluentAssertions;
using Sporeo.Fixtures.Application.Fixtures.Abstractions;
using Sporeo.Fixtures.Application.Fixtures.Commands.SyncFixturesBatch;
using Sporeo.Fixtures.Domain.Fixtures.Enums;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Errors = Sporeo.Fixtures.Application.Common.Errors;

namespace Sporeo.Fixtures.Application.Tests.Fixtures.Commands;

public sealed class SyncFixturesBatchCommandValidatorTests
{
    private readonly SyncFixturesBatchCommandValidator _validator = new();

    [Fact]
    public async Task Validate_WithValidBatch_ShouldSucceed()
    {
        var result = await _validator.ValidateAsync(CreateCommand());

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task Validate_WithDuplicateProviderIds_ShouldSucceed_ItemHandledByHandler()
    {
        var fixture = CreateFixture("1");

        var result = await _validator.ValidateAsync(CreateCommand([fixture, fixture with { Name = "Other" }]));

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task Validate_WithMixedProviders_ShouldSucceed_ItemHandledByHandler()
    {
        var result = await _validator.ValidateAsync(CreateCommand(
        [
            CreateFixture("1"),
            CreateFixture("2") with { ProviderKey = TestProviders.Key("other-provider") }
        ]));

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task Validate_WithoutLeagueId_ShouldFail()
    {
        var result = await _validator.ValidateAsync(CreateCommand() with { LeagueId = null! });

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(error => error.ErrorCode == Errors.AdminFilters.EmptyId.Code);
    }

    [Fact]
    public async Task Validate_WithEmptyBatch_ShouldFail()
    {
        var result = await _validator.ValidateAsync(CreateCommand([]));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(error => error.ErrorCode == "SyncFixtures.FixturesEmpty");
    }

    [Fact]
    public async Task Validate_WithBatchTooLarge_ShouldFail()
    {
        var fixtures = Enumerable.Range(1, SyncFixturesBatchCommand.MaxBatchSize + 1)
            .Select(index => CreateFixture(index.ToString()))
            .ToList();

        var result = await _validator.ValidateAsync(CreateCommand(fixtures));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(error => error.ErrorCode == "SyncFixtures.BatchTooLarge");
    }

    private static SyncFixturesBatchCommand CreateCommand(
        IReadOnlyList<ExternalProviderFixtureDto>? fixtures = null) =>
        new(LeagueId.New(), fixtures ?? [CreateFixture("1")]);

    private static ExternalProviderFixtureDto CreateFixture(string providerId) =>
        new(
            TestProviders.Key("thesportsdb"),
            providerId,
            "Home vs Away",
            "2025-2026",
            DateTimeOffset.UtcNow,
            FixtureStatus.Scheduled,
            null);
}
