// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Worker.Tests.Infrastructure;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class WorkerPostgresCollection : ICollectionFixture<object>
{
    public const string Name = "FixturesWorkerPostgres";
}
