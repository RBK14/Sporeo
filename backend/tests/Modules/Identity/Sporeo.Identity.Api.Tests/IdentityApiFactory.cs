// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Sporeo.Identity.Api.Tests;

/// <summary>
/// Hosts the Identity API in memory with placeholder connection strings; nothing here opens a database connection
/// or reaches the broker.
/// </summary>
public sealed class IdentityApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(Environments.Development);
        builder.UseSetting(
            "ConnectionStrings:identity-db",
            "Host=127.0.0.1;Database=identity;Username=postgres;Password=placeholder");
        builder.UseSetting("ConnectionStrings:rabbitmq", "amqp://guest:guest@localhost:5672");
        builder.UseSetting("Identity:Tokens:Issuer", "http://localhost/");
        builder.UseSetting("Email:Smtp:Host", "localhost");
        builder.UseSetting("Email:Smtp:Security", "None");
        builder.UseSetting("Identity:Frontend:BaseUrl", "http://localhost:5173/");

        // The bus and the outbox delivery would reach for RabbitMQ and the placeholder database. The bus stays
        // stopped, which /health must tolerate: its check is not part of readiness.
        builder.ConfigureTestServices(services => services.RemoveAll<IHostedService>());
    }
}
