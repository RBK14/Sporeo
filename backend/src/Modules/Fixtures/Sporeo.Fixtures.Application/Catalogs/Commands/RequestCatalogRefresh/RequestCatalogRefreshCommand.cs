// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;

namespace Sporeo.Fixtures.Application.Catalogs.Commands.RequestCatalogRefresh;

/// <summary>
/// Command that asks the worker to refresh the provider catalog, without waiting for the refresh.
/// </summary>
public sealed record RequestCatalogRefreshCommand : ICommand;
