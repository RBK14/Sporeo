// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.BuildingBlocks.Application.Abstractions.Execution;

/// <summary>
/// Marks a command whose handler and commit must run inside one explicit database transaction,
/// for example because the handler takes transaction-scoped locks.
/// </summary>
public interface ITransactionalCommand : IBaseCommand
{
}
