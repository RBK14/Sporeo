using FluentValidation;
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
            .InclusiveBetween(1, GetAdminDashboardQuery.MaxRecentFixturesLimit)
            .WithErrorCode(Errors.AdminDashboard.RecentFixturesLimitOutOfRange.Code)
            .WithMessage(Errors.AdminDashboard.RecentFixturesLimitOutOfRange.Message);
    }
}
