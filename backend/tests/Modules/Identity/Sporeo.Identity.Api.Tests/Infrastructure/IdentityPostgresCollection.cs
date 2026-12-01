// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Identity.Api.Tests.Infrastructure;

/// <summary>
/// Shares one migrated PostgreSQL database between the token tests and runs them one at a time.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class IdentityPostgresCollection : ICollectionFixture<IdentityTokenApiFactory>
{
    public const string Name = "IdentityPostgres";
}
