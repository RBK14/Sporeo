// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Application.Common.Locking;

/// <summary>
/// Why an aggregate lock is taken; decides how long the caller is willing to wait for it.
/// </summary>
public enum LockPurpose
{
    /// <summary>
    /// An interactive admin request; waits briefly so the HTTP request does not hang.
    /// </summary>
    AdminCommand,

    /// <summary>
    /// Background fixture synchronization; may wait longer for an admin operation to finish.
    /// </summary>
    Synchronization
}
