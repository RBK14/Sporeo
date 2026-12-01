// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Contracts.Common;

/// <summary>
/// Audit and soft-delete metadata exposed to administrators.
/// </summary>
/// <param name="CreatedOn">The date and time the record was created.</param>
/// <param name="ModifiedOn">The date and time the record was last modified, if ever.</param>
/// <param name="IsDeleted">Indicates whether the record is soft-deleted.</param>
/// <param name="DeletedOn">The date and time the record was soft-deleted, if deleted.</param>
public sealed record AuditInfoResponse(
    DateTimeOffset CreatedOn,
    DateTimeOffset? ModifiedOn,
    bool IsDeleted,
    DateTimeOffset? DeletedOn);
