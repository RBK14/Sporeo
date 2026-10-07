using FluentAssertions;
using Sporeo.Fixtures.Application.Common;
using Sporeo.Fixtures.Application.Dashboard.Queries.GetAdminDashboard;

namespace Sporeo.Fixtures.Application.Tests.Dashboard.Queries.GetAdminDashboard;

public class GetAdminDashboardQueryValidatorTests
{
    private readonly GetAdminDashboardQueryValidator _validator = new();

    [Theory]
    [InlineData(1)]
    [InlineData(GetAdminDashboardQuery.DefaultRecentFixturesLimit)]
    [InlineData(Errors.AdminDashboard.MaxRecentFixturesLimit)]
    public void Validate_WithLimitInRange_ShouldSucceed(int recentFixturesLimit)
    {
        var result = _validator.Validate(new GetAdminDashboardQuery(recentFixturesLimit));

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(Errors.AdminDashboard.MaxRecentFixturesLimit + 1)]
    public void Validate_WithLimitOutOfRange_ShouldFail(int recentFixturesLimit)
    {
        var result = _validator.Validate(new GetAdminDashboardQuery(recentFixturesLimit));

        result.Errors.Should().ContainSingle(error =>
            error.ErrorCode == "AdminDashboard.RecentFixturesLimitOutOfRange"
            && error.PropertyName == nameof(GetAdminDashboardQuery.RecentFixturesLimit));
    }
}
