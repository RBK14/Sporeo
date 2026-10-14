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
            .WithErrorCode("SyncFixtures.FixturesRequired")
            .Must(fixtures => fixtures.Count > 0)
            .WithErrorCode("SyncFixtures.FixturesEmpty")
            .Must(fixtures => fixtures.Count <= SyncFixturesBatchCommand.MaxBatchSize)
            .WithErrorCode("SyncFixtures.BatchTooLarge")
            .WithMessage($"Batch size must be between 1 and {SyncFixturesBatchCommand.MaxBatchSize}.");
    }
}
