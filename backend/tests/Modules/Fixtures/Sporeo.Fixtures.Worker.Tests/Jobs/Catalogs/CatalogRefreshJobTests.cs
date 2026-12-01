// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Quartz;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Catalogs.Refresh;
using Sporeo.Fixtures.Worker.Jobs.Catalogs;
using Errors = Sporeo.Fixtures.Application.Common.Errors;

namespace Sporeo.Fixtures.Worker.Tests.Jobs.Catalogs;

public sealed class CatalogRefreshJobTests
{
    private readonly ICatalogRefresher _refresher = Substitute.For<ICatalogRefresher>();

    [Fact]
    public async Task Execute_WhenTheRefreshFails_ShouldFailTheFiring()
    {
        _refresher.RefreshAsync(Arg.Any<CatalogRefreshMode>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure<CatalogRefreshOutcome>(Errors.ExternalProvider.RateLimited));

        var act = () => CreateJob().Execute(CreateContext(new JobDataMap()), CancellationToken.None).AsTask();

        await act.Should().ThrowAsync<JobExecutionException>();
    }

    private CatalogRefreshJob CreateJob() => new(_refresher, NullLogger<CatalogRefreshJob>.Instance);

    private static IJobExecutionContext CreateContext(JobDataMap data)
    {
        var context = Substitute.For<IJobExecutionContext>();
        context.MergedJobDataMap.Returns(data);
        return context;
    }
}
