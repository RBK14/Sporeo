// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentValidation;
using Sporeo.BuildingBlocks.Application.Validation;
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
        RuleFor(command => command.Fixtures)
            .NotNull()
            .WithError(Errors.SyncFixtures.FixturesRequired)
            .Must(fixtures => fixtures.Count > 0)
            .WithError(Errors.SyncFixtures.FixturesEmpty)
            .Must(fixtures => fixtures.Count <= SyncFixturesBatchCommand.MaxBatchSize)
            .WithError(Errors.SyncFixtures.BatchTooLarge);
    }
}
