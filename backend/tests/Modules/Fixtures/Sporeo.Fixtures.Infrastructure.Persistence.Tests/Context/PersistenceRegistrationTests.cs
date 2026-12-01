// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.BuildingBlocks.Application.Abstractions.Data;
using Sporeo.BuildingBlocks.Infrastructure.Persistence.Interceptors;
using Sporeo.Fixtures.Application;
using Sporeo.Fixtures.Application.Fixtures.Data;
using Sporeo.Fixtures.Application.Leagues.Data;
using Sporeo.Fixtures.Application.Seasons.Data;
using Sporeo.Fixtures.Application.Sports.Data;
using Sporeo.Fixtures.Application.Venues.Data;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Tests;

public sealed class PersistenceRegistrationTests
{
    [Fact]
    public void DependencyInjection_RegistersUnitOfWorkAndInterceptors()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:fixtures-db"] = "Host=localhost;Database=sporeo_fixtures_tests;Username=postgres;Password=postgres"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddApplication();
        services.AddPersistence(configuration);

        using var provider = services.BuildServiceProvider();

        provider.GetService<AuditableEntityInterceptor>().Should().NotBeNull();
        provider.GetService<IUnitOfWork>().Should().NotBeNull();
        provider.GetService<IPublisher>().Should().NotBeNull();
        provider.GetService<ISqlConnectionFactory>().Should().NotBeNull();
        provider.GetService<IFixtureRepository>().Should().NotBeNull();
        provider.GetService<IVenueRepository>().Should().NotBeNull();
        provider.GetService<ILeagueRepository>().Should().NotBeNull();
        provider.GetService<ISeasonRepository>().Should().NotBeNull();
        provider.GetService<ISportRepository>().Should().NotBeNull();
    }
}
