// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.E2E.Tests.Infrastructure;

/// <summary>
/// One environment for every test, and the tests run one at a time: they count the requests in the journal of the
/// shared stubs and fire the jobs of the one worker, so two tests at once would see each other's traffic.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class E2ECollection : ICollectionFixture<E2EEnvironment>
{
    public const string Name = "E2E";
}
