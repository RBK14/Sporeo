// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.E2E.Tests.Clients;

namespace Sporeo.E2E.Tests.Infrastructure;

/// <summary>
/// The base of every end-to-end test: a clean request journal of the stubs before the test, and the stub mappings the
/// test added removed after it.
/// </summary>
[Collection(E2ECollection.Name)]
public abstract class E2ETest(E2EEnvironment environment) : IAsyncLifetime
{
    protected E2EEnvironment Environment => environment;

    protected AdminApi Admin => environment.Admin;

    protected ProviderStubs Stubs => environment.Stubs;

    protected WorkerJobs Jobs => environment.Jobs;

    protected WorkerLogs WorkerLogs => environment.WorkerLogs;

    /// <summary>A name no other test or run uses, for the records a test creates.</summary>
    protected static string UniqueName(string prefix) => $"E2E {prefix} {Guid.NewGuid().ToString("N")[..8]}";

    public virtual Task InitializeAsync() => Stubs.ClearJournalAsync();

    public virtual Task DisposeAsync() => Stubs.RemoveAddedMappingsAsync();
}
