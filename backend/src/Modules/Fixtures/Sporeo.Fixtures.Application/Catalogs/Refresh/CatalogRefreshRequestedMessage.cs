// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Application.Catalogs.Refresh;

/// <summary>
/// Asks the Fixtures worker to refresh the provider catalog. Sent by the API through its outbox.
/// </summary>
/// <remarks>
/// Not a contract: only the Fixtures worker consumes it, like the domain events, so it lives with the use case.
/// </remarks>
/// <param name="RequestId">The identifier of the request, also used as the message identifier.</param>
/// <param name="RequestedAt">When the administrator requested the refresh.</param>
public sealed record CatalogRefreshRequestedMessage(Guid RequestId, DateTimeOffset RequestedAt);
