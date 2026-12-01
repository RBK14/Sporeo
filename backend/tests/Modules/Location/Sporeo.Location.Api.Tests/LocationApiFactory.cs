// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Sporeo.Location.Api.Tests;

/// <summary>
/// Hosts the Location API in memory with placeholder connection strings and provider keys; nothing here opens a
/// database connection, reaches the broker or calls a geocoding provider. It runs in the Development environment,
/// where the OpenAPI document is served.
/// </summary>
public sealed class LocationApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(Environments.Development);

        builder.UseSetting("ConnectionStrings:location-db", "Host=127.0.0.1;Database=location;Username=postgres;Password=placeholder");
        builder.UseSetting("ConnectionStrings:redis", "localhost:6379");
        builder.UseSetting("ConnectionStrings:rabbitmq", "amqp://guest:guest@localhost:5672");
        builder.UseSetting("Search:Google:ApiKey", "places-test-key");

        // The bus and its outbox delivery would reach for RabbitMQ. None of the tests needs them, so they stay stopped.
        builder.ConfigureTestServices(services => services.RemoveAll<IHostedService>());
    }
}
