// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Sporeo.E2E.Tests.Clients;

namespace Sporeo.E2E.Tests.Infrastructure;

/// <summary>
/// The whole system, started once for all the tests of a run: Sporeo.E2E.AppHost on free ports, with the cron
/// triggers of the worker switched off, so the tests decide when a background job runs.
/// </summary>
public sealed class E2EEnvironment : IAsyncLifetime
{
    // Pulling the images on the first run and the migrators take most of it.
    private static readonly TimeSpan StartTimeout = TimeSpan.FromMinutes(5);

    private DistributedApplication? _app;

    /// <summary>The admin API, signed in as the administrator seeded by the environment.</summary>
    public AdminApi Admin { get; private set; } = null!;

    /// <summary>The stubs of the external providers.</summary>
    public ProviderStubs Stubs { get; private set; } = null!;

    /// <summary>The jobs of the worker, fired on demand.</summary>
    public WorkerJobs Jobs { get; private set; } = null!;

    /// <summary>The console log of the worker.</summary>
    public WorkerLogs WorkerLogs { get; private set; } = null!;

    /// <summary>
    /// Restarts the worker process, as a new deployment or a crash would; returns once the restart is requested.
    /// </summary>
    public async Task RestartWorkerAsync()
    {
        var app = _app ?? throw new InvalidOperationException("The environment is not started.");
        var result = await app.Services.GetRequiredService<ResourceCommandService>()
            .ExecuteCommandAsync("fixtures-worker", KnownResourceCommands.RestartCommand);

        if (!result.Success)
            throw new InvalidOperationException($"The worker could not be restarted: {result.Message}");
    }

    public async Task InitializeAsync()
    {
        using var timeout = new CancellationTokenSource(StartTimeout);
        var cancellationToken = timeout.Token;

        var builder = await DistributedApplicationTestingBuilder.CreateAsync<Projects.Sporeo_E2E_AppHost>(
            ["--E2E:FixedPorts=false", "--E2E:ManualSchedules=true"],
            (options, _) => options.DisableDashboard = true,
            cancellationToken);

        builder.Services.AddLogging(logging => logging
            .SetMinimumLevel(LogLevel.Warning)
            .AddFilter("Aspire.Hosting", LogLevel.Warning)
            // The health checks of the containers fail until each one is up; the start waits for them anyway.
            .AddFilter("Microsoft.Extensions.Diagnostics.HealthChecks", LogLevel.None));

        _app = await builder.BuildAsync(cancellationToken);
        await _app.StartAsync(cancellationToken);

        var notifications = _app.Services.GetRequiredService<ResourceNotificationService>();
        await notifications.WaitForResourceHealthyAsync("gateway", cancellationToken);
        await notifications.WaitForResourceHealthyAsync("provider-stubs", cancellationToken);
        var worker = await notifications.WaitForResourceAsync(
            "fixtures-worker", resource => resource.Snapshot.State?.Text == KnownResourceStates.Running, cancellationToken);

        // By the id of the running instance, not the name of the resource: the logs are kept per instance.
        WorkerLogs = new WorkerLogs(_app.Services.GetRequiredService<ResourceLoggerService>(), worker.ResourceId);

        Admin = new AdminApi(_app.GetEndpoint("gateway", "http"));
        Stubs = new ProviderStubs(_app.GetEndpoint("provider-stubs", "http"));

        var quartzConnectionString = await _app.GetConnectionStringAsync("quartz-db", cancellationToken)
            ?? throw new InvalidOperationException("The environment has no quartz-db connection string.");
        Jobs = await WorkerJobs.ConnectAsync(quartzConnectionString, cancellationToken);
    }

    public async Task DisposeAsync()
    {
        Admin?.Dispose();
        Stubs?.Dispose();

        if (Jobs is not null)
            await Jobs.DisposeAsync();

        if (WorkerLogs is not null)
            await WorkerLogs.DisposeAsync();

        if (_app is not null)
            await _app.DisposeAsync();
    }
}
