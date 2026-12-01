// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Application.Common.ReadModels;

/// <summary>
/// Describes how a record participates in external provider synchronization.
/// </summary>
public enum SyncState
{
    /// <summary>
    /// The record originates from a provider and accepts synchronized updates.
    /// </summary>
    Synced,

    /// <summary>
    /// The record originates from a provider but was manually edited and is locked from synchronization.
    /// </summary>
    ManuallyLocked,

    /// <summary>
    /// The record was created locally and has no provider linkage.
    /// </summary>
    LocalOnly
}

/// <summary>
/// Derives <see cref="SyncState"/> from persisted provider linkage and the manual-edit flag.
/// </summary>
public static class SyncStateResolver
{
    /// <summary>
    /// Resolves the synchronization state of a record.
    /// </summary>
    /// <param name="providerKey">The external provider key, if any.</param>
    /// <param name="isManuallyEdited">Indicates whether the record was manually edited.</param>
    /// <returns>The resolved synchronization state.</returns>
    public static SyncState Resolve(string? providerKey, bool isManuallyEdited) =>
        providerKey is null
            ? SyncState.LocalOnly
            : isManuallyEdited ? SyncState.ManuallyLocked : SyncState.Synced;
}
