// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.BuildingBlocks.Domain.Rules;
using Sporeo.Fixtures.Domain.Common;
using Sporeo.Fixtures.Domain.Fixtures.Enums;

namespace Sporeo.Fixtures.Domain.Fixtures.Rules;

/// <summary>
/// Ensures that a status change made by an administrator follows the lifecycle rules of
/// <see cref="InvalidFixtureStatusTransitionRule"/>, extended so that a cancelled fixture can be restored
/// to scheduled or postponed (e.g. after a mistaken cancellation) and an unknown fixture can be set to any status.
/// Unknown itself only comes from synchronization, so it cannot be chosen manually. Finished stays terminal.
/// </summary>
/// <param name="currentStatus">The current fixture status.</param>
/// <param name="newStatus">The requested fixture status.</param>
public sealed class InvalidManualFixtureStatusTransitionRule(
    FixtureStatus currentStatus,
    FixtureStatus newStatus) : IBusinessRule
{
    /// <inheritdoc />
    public bool IsBroken() => !IsAllowed(currentStatus, newStatus);

    /// <inheritdoc />
    public Error Error => Errors.Fixture.InvalidStatusTransition;

    private static bool IsAllowed(FixtureStatus currentStatus, FixtureStatus newStatus)
    {
        if (newStatus == FixtureStatus.Unknown)
            return currentStatus == FixtureStatus.Unknown;

        return InvalidFixtureStatusTransitionRule.IsAllowed(currentStatus, newStatus)
            || (currentStatus == FixtureStatus.Cancelled && newStatus is FixtureStatus.Scheduled or FixtureStatus.Postponed);
    }
}
