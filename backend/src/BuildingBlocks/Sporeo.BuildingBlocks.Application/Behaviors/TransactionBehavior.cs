// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MediatR;
using Sporeo.BuildingBlocks.Application.Abstractions.Data;
using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;

namespace Sporeo.BuildingBlocks.Application.Behaviors;

/// <summary>
/// MediatR pipeline behavior that runs a <see cref="ITransactionalCommand"/> inside an explicit transaction.
/// Must be registered before <see cref="CommitBehavior{TRequest, TResponse}"/> so the commit happens inside the transaction.
/// The transaction is rolled back when the handler returns a failed <see cref="Result"/>.
/// </summary>
/// <typeparam name="TRequest">The type of the command being handled.</typeparam>
/// <typeparam name="TResponse">The type of the response returned by the handler.</typeparam>
/// <param name="unitOfWork">The unit of work that owns the transaction.</param>
public class TransactionBehavior<TRequest, TResponse>(IUnitOfWork unitOfWork)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : ITransactionalCommand
{
    /// <inheritdoc />
    public Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(
            ct => next(ct),
            response => response is not Result { IsFailure: true },
            cancellationToken);
}
