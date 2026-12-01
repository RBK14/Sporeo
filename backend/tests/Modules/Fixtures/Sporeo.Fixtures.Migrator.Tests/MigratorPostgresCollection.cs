// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Migrator.Tests;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class MigratorPostgresCollection : ICollectionFixture<object>
{
    public const string Name = "FixturesMigratorPostgres";
}
