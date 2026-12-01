// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Infrastructure.Persistence.Postgres;
using Sporeo.Fixtures.Application.Abstractions;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Writing.Exceptions;

/// <summary>
/// Classifies PostgreSQL exceptions for unique constraint handling.
/// </summary>
/// <remarks>
/// PostgreSQL aborts the transaction on the violation, so callers retry in a new transaction rather than continue in
/// the failed one; the chunk synchronization does that by sending each attempt in a scope of its own.
/// </remarks>
internal sealed class PostgresDatabaseExceptionClassifier : IDatabaseExceptionClassifier
{
    /// <inheritdoc />
    public bool IsUniqueConstraintViolation(Exception exception) =>
        PostgresErrors.IsUniqueKeyViolation(exception);
}
