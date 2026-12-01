// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentValidation;
using Sporeo.BuildingBlocks.Application.Validation;
using Sporeo.Fixtures.Application.Common;

namespace Sporeo.Fixtures.Application.Dashboard.Queries.GetAdminDashboard;

/// <summary>
/// Validates <see cref="GetAdminDashboardQuery"/> parameters.
/// </summary>
internal sealed class GetAdminDashboardQueryValidator : AbstractValidator<GetAdminDashboardQuery>
{
    public GetAdminDashboardQueryValidator()
    {
        RuleFor(query => query.RecentFixturesLimit)
            .InclusiveBetween(1, Errors.AdminDashboard.MaxRecentFixturesLimit)
            .WithError(Errors.AdminDashboard.RecentFixturesLimitOutOfRange);
    }
}
