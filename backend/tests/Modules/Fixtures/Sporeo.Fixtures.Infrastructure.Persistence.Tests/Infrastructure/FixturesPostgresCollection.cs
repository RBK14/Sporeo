// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Xunit;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Tests;

/// <summary>
/// Runs the tests that need PostgreSQL one at a time.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class FixturesPostgresCollection
{
    public const string Name = "FixturesPersistencePostgres";
}
