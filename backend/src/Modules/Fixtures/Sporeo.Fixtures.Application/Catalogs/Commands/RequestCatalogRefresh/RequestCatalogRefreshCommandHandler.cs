// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Application.Messaging;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.BuildingBlocks.Domain.Time;
using Sporeo.Fixtures.Application.Catalogs.Refresh;

namespace Sporeo.Fixtures.Application.Catalogs.Commands.RequestCatalogRefresh;

/// <summary>
/// Adds a <see cref="CatalogRefreshRequestedMessage"/> to the outbox; the commit of the command delivers it to the
/// worker, which owns every call to the external provider.
/// </summary>
internal sealed class RequestCatalogRefreshCommandHandler(IEventBus eventBus)
    : ICommandHandler<RequestCatalogRefreshCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(RequestCatalogRefreshCommand request, CancellationToken cancellationToken)
    {
        var message = new CatalogRefreshRequestedMessage(Guid.NewGuid(), SystemTimeProvider.Now);

        await eventBus.SendAsync(message, message.RequestId, cancellationToken);

        return Result.Success();
    }
}
