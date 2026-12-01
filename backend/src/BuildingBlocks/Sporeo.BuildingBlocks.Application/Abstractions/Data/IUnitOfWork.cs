// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.BuildingBlocks.Application.Abstractions.Data;

/// <summary>
/// Defines the unit of work boundary for persisting domain changes atomically.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>
    /// Persists all pending changes to the underlying data store.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The number of state entries written to the database.</returns>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs <paramref name="operation"/> inside an explicit transaction.
    /// The transaction is committed when <paramref name="shouldCommit"/> returns <see langword="true"/> for the result;
    /// otherwise, or when the operation throws, it is rolled back.
    /// When a transaction is already active, the operation joins it.
    /// </summary>
    /// <typeparam name="TResult">The type of the operation result.</typeparam>
    /// <param name="operation">The work to run inside the transaction. It may be executed again when a transient failure is retried.</param>
    /// <param name="shouldCommit">Decides from the result whether the transaction is committed.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The result of the operation.</returns>
    Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        Func<TResult, bool> shouldCommit,
        CancellationToken cancellationToken = default);
}
