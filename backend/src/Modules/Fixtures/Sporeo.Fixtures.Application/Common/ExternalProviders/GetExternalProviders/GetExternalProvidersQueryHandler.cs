// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;

namespace Sporeo.Fixtures.Application.Common.ExternalProviders.GetExternalProviders;

internal sealed class GetExternalProvidersQueryHandler
    : IQueryHandler<GetExternalProvidersQuery, IReadOnlyList<ExternalProviderDefinition>>
{
    public Task<Result<IReadOnlyList<ExternalProviderDefinition>>> Handle(
        GetExternalProvidersQuery request,
        CancellationToken cancellationToken) =>
        Task.FromResult(Result.Success(KnownExternalProviders.All));
}
