// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;

namespace Sporeo.Fixtures.Application.Common.ExternalProviders.GetExternalProviders;

/// <summary>
/// Query that lists the supported external data providers, for provider filters and labels.
/// </summary>
public sealed record GetExternalProvidersQuery : IQuery<IReadOnlyList<ExternalProviderDefinition>>;
