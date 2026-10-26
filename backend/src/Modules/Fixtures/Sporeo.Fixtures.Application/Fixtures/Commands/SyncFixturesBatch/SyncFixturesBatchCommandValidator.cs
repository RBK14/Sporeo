using FluentValidation;
using Sporeo.Fixtures.Application.Common;

namespace Sporeo.Fixtures.Application.Fixtures.Commands.SyncFixturesBatch;

/// <summary>
/// Validates the envelope of <see cref="SyncFixturesBatchCommand"/> before orchestration.
/// Item-level defects are reported as skipped/failed in the sync report, not as validation errors.
/// </summary>
internal sealed class SyncFixturesBatchCommandValidator : AbstractValidator<SyncFixturesBatchCommand>
{
    public SyncFixturesBatchCommandValidator()
    {
        RuleFor(command => command.LeagueId)
            .NotNull()
            .WithErrorCode(Errors.AdminFilters.EmptyId.Code)
            .WithMessage(Errors.AdminFilters.EmptyId.Message);

        RuleFor(command => command.Fixtures)
            .NotNull()
            .WithErrorCode(Errors.SyncFixtures.FixturesRequired.Code)
            .WithMessage(Errors.SyncFixtures.FixturesRequired.Message)
            .Must(fixtures => fixtures.Count > 0)
            .WithErrorCode(Errors.SyncFixtures.FixturesEmpty.Code)
            .WithMessage(Errors.SyncFixtures.FixturesEmpty.Message)
            .Must(fixtures => fixtures.Count <= SyncFixturesBatchCommand.MaxBatchSize)
            .WithErrorCode(Errors.SyncFixtures.BatchTooLarge.Code)
            .WithMessage(Errors.SyncFixtures.BatchTooLarge.Message);
    }
}
