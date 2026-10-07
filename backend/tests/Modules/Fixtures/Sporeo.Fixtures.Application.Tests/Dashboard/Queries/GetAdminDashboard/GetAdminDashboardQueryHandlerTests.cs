using FluentAssertions;
using NSubstitute;
using Sporeo.Fixtures.Application.Dashboard.Data;
using Sporeo.Fixtures.Application.Dashboard.Queries.GetAdminDashboard;

namespace Sporeo.Fixtures.Application.Tests.Dashboard.Queries.GetAdminDashboard;

public sealed class GetAdminDashboardQueryHandlerTests
{
    [Fact]
    public async Task Handle_ShouldReturnDashboardForRequestedLimit()
    {
        var dashboard = new AdminDashboardReadModel(
            new AdminDashboardCountersReadModel(1, 1, 1, 1, 1, 1, 0, 0, 0),
            [],
            [],
            new DateTimeOffset(2026, 9, 1, 12, 0, 0, TimeSpan.Zero));
        var readStore = Substitute.For<IDashboardAdminReadStore>();
        readStore.GetAdminDashboardAsync(10, Arg.Any<CancellationToken>()).Returns(dashboard);

        var result = await new GetAdminDashboardQueryHandler(readStore)
            .Handle(new GetAdminDashboardQuery(10), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeSameAs(dashboard);
    }
}
