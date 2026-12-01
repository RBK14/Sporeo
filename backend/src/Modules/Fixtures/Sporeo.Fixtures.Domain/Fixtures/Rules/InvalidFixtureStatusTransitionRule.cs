// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.BuildingBlocks.Domain.Rules;
using Sporeo.Fixtures.Domain.Common;
using Sporeo.Fixtures.Domain.Fixtures.Enums;

namespace Sporeo.Fixtures.Domain.Fixtures.Rules;

/// <summary>
/// Ensures that a fixture status transition follows the allowed lifecycle rules:
/// scheduled and postponed fixtures can move between each other, go live, or end as cancelled or finished;
/// a live fixture can be postponed (suspended) or end as cancelled or finished, but never returns to scheduled;
/// any of them becomes unknown when the provider reports an unrecognized status, and an unknown fixture can move to
/// any status once it is recognized again; cancelled and finished are terminal.
/// </summary>
/// <param name="currentStatus">The current fixture status.</param>
/// <param name="newStatus">The requested fixture status.</param>
public sealed class InvalidFixtureStatusTransitionRule(
    FixtureStatus currentStatus,
    FixtureStatus newStatus) : IBusinessRule
{
    /// <inheritdoc />
    public bool IsBroken() => !IsAllowed(currentStatus, newStatus);

    /// <inheritdoc />
    public Error Error => Errors.Fixture.InvalidStatusTransition;

    /// <summary>
    /// Checks a transition against the lifecycle rules.
    /// </summary>
    /// <param name="currentStatus">The current fixture status.</param>
    /// <param name="newStatus">The requested fixture status.</param>
    /// <returns><see langword="true"/> when the transition is allowed.</returns>
    internal static bool IsAllowed(FixtureStatus currentStatus, FixtureStatus newStatus)
    {
        if (currentStatus == newStatus)
            return true;

        return currentStatus switch
        {
            FixtureStatus.Scheduled => newStatus is FixtureStatus.Live or FixtureStatus.Postponed or FixtureStatus.Cancelled or FixtureStatus.Finished or FixtureStatus.Unknown,
            FixtureStatus.Postponed => newStatus is FixtureStatus.Scheduled or FixtureStatus.Live or FixtureStatus.Cancelled or FixtureStatus.Finished or FixtureStatus.Unknown,
            FixtureStatus.Live => newStatus is FixtureStatus.Postponed or FixtureStatus.Cancelled or FixtureStatus.Finished or FixtureStatus.Unknown,
            FixtureStatus.Unknown => true,
            FixtureStatus.Cancelled => false,
            FixtureStatus.Finished => false,
            _ => false
        };
    }
}
