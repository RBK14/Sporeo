// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Infrastructure.Persistence.Writing.Locking;

/// <summary>
/// Names the resources that aggregate locks are taken on. The advisory lock key is a hash of the name, so every writer
/// of an aggregate, and every test that simulates one, must derive the name here.
/// </summary>
internal static class AggregateLockResource
{
    /// <summary>
    /// Builds the resource name of one aggregate, <c>fixtures:{kind}:{id:N}</c>.
    /// </summary>
    /// <param name="kind">The kind of the aggregate: <c>sport</c>, <c>league</c> or <c>venue</c>.</param>
    /// <param name="id">The id of the aggregate.</param>
    public static string Name(string kind, Guid id) => $"{Prefix(kind)}{id:N}";

    /// <summary>
    /// Builds the part of the resource name shared by all aggregates of a kind, <c>fixtures:{kind}:</c>.
    /// </summary>
    /// <param name="kind">The kind of the aggregate: <c>sport</c>, <c>league</c> or <c>venue</c>.</param>
    public static string Prefix(string kind) => $"fixtures:{kind}:";
}
