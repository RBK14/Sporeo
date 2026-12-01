// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

var builder = DistributedApplication.CreateBuilder(args);

// Two ways to run the environment, chosen by the configuration (arguments of `dotnet run` or of the test host):
// - E2E:FixedPorts (default true): the Playwright tests of web-admin know every address in advance. The xUnit
//   end-to-end tests (Sporeo.E2E.Tests) start their own environment with false, so Aspire picks free ports and both
//   environments can run at the same time.
// - E2E:ManualSchedules (default false): the cron triggers of the worker never fire, so the xUnit tests decide when a
//   synchronization or a catalog refresh runs by triggering the job themselves.
var fixedPorts = Flag("E2E:FixedPorts", defaultValue: true);
var manualSchedules = Flag("E2E:ManualSchedules", defaultValue: false);

bool Flag(string key, bool defaultValue) =>
    bool.TryParse(builder.Configuration[key], out var value) ? value : defaultValue;

// Fixed ports, all different from the development environment, so both can run at the same time. The web app is the
// Vite dev server of web-admin started in its "e2e" mode.
const int GatewayPort = 5126;
const int StubsPort = 5190;
const int MailPitPort = 5191;
const string WebOrigin = "http://localhost:5183";

// No volumes: every start of the environment begins with empty databases, filled only by the migrators and the sync.
var sporeo = builder.AddSporeo(new SporeoTopologyOptions(PersistData: false, WebOrigin, fixedPorts ? MailPitPort : null));

// The external providers answer from recorded responses (backend/tests/E2E/Stubs). The worker and location-api run
// on the host and reach the stubs on loopback, the only place where a provider may be called over plain HTTP.
var stubsDirectory = Path.GetFullPath(Path.Combine(builder.AppHostDirectory, "..", "..", "..", "tests", "E2E", "Stubs"));

var stubs = builder.AddContainer("provider-stubs", "wiremock/wiremock", "3.13.2-alpine")
    .WithBindMount(stubsDirectory, "/home/wiremock", isReadOnly: true)
    // Templating fills the dates of the fixtures relative to the moment of the request.
    .WithArgs("--global-response-templating", "--disable-banner")
    .WithHttpEndpoint(port: fixedPorts ? StubsPort : null, targetPort: 8080, name: "http")
    .WithHttpHealthCheck("/__admin/health");

var stubsEndpoint = stubs.GetEndpoint("http");

sporeo.FixturesWorker
    .WithEnvironment("ExternalProviders__TheSportsDb__BaseUrl", ReferenceExpression.Create($"{stubsEndpoint}/thesportsdb/api/v1/json/"))
    // The stubs have no request limit, so the sync is not slowed down to the free-key pace.
    .WithEnvironment("ExternalProviders__TheSportsDb__RequestsPerMinute", "1000")
    .WaitFor(stubs);

if (manualSchedules)
{
    // The last year Quartz accepts: the triggers stay registered but never fire during a test run.
    const string Never = "0 0 0 1 1 ? 2099";
    foreach (var schedule in new[] { "DispatcherCron", "LongTermSyncCron", "CatalogRefreshCron" })
    {
        sporeo.FixturesWorker.WithEnvironment($"Worker__{schedule}", Never);
    }

    // The tests fire the jobs from a node of their own; the worker picks such a trigger up at its next poll of the
    // job store, by default up to 30 seconds later.
    sporeo.FixturesWorker.WithEnvironment("Worker__SchedulerIdleWaitTime", "00:00:01");
}

sporeo.LocationApi
    .WithEnvironment("Geocoding__Nominatim__BaseUrl", ReferenceExpression.Create($"{stubsEndpoint}/nominatim"))
    .WithEnvironment("Geocoding__Wikidata__BaseUrl", ReferenceExpression.Create($"{stubsEndpoint}/wikidata/w/"))
    .WithEnvironment("Search__Google__BaseUrl", ReferenceExpression.Create($"{stubsEndpoint}/google/places/v1/"))
    .WaitFor(stubs);

// Every test signs in on its own and all the requests come from one address, so the per-client limits of the account
// endpoints would stop the run after a few tests. The lockout after failed sign-ins is a separate mechanism and stays.
foreach (var policy in new[] { "Password", "Register", "ForgotPassword", "ResetPassword", "ConfirmEmail", "ResendConfirmation" })
{
    sporeo.IdentityApi.WithEnvironment($"Identity__RateLimiting__{policy}__PermitLimit", "1000");
}

// The same retry policy with seconds instead of minutes: a message that keeps failing, e.g. a geocoding the stubs
// answer with errors, is dead-lettered within seconds, so a test can wait for the outcome.
foreach (var service in new[] { sporeo.IdentityApi, sporeo.FixturesApi, sporeo.LocationApi, sporeo.FixturesWorker })
{
    service
        .WithEnvironment("EventBus__Retry__ImmediateRetryLimit", "1")
        .WithEnvironment("EventBus__Retry__ImmediateMinInterval", "00:00:00.200")
        .WithEnvironment("EventBus__Retry__ImmediateMaxInterval", "00:00:00.500")
        .WithEnvironment("EventBus__Retry__ImmediateIntervalDelta", "00:00:00.200")
        .WithEnvironment("EventBus__Retry__RedeliveryLimit", "2")
        .WithEnvironment("EventBus__Retry__RedeliveryMinInterval", "00:00:01")
        .WithEnvironment("EventBus__Retry__RedeliveryMaxInterval", "00:00:03")
        .WithEnvironment("EventBus__Retry__RedeliveryIntervalDelta", "00:00:01");
}

// The services stay internal, but their launch profiles fix the ports of the development environment; without fixed
// ports Aspire picks free ones instead.
sporeo.Gateway.WithEndpoint("http", endpoint => endpoint.Port = fixedPorts ? GatewayPort : null);
sporeo.IdentityApi.WithEndpoint("http", endpoint => endpoint.Port = fixedPorts ? 5156 : null);
sporeo.FixturesApi.WithEndpoint("http", endpoint => endpoint.Port = fixedPorts ? 5136 : null);
sporeo.LocationApi.WithEndpoint("http", endpoint => endpoint.Port = fixedPorts ? 5146 : null);

builder.Build().Run();
