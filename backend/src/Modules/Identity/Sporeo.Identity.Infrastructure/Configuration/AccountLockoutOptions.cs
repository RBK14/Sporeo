// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.ComponentModel.DataAnnotations;

namespace Sporeo.Identity.Infrastructure.Configuration;

/// <summary>
/// Lockout rules applied after failed sign-ins.
/// </summary>
public sealed class AccountLockoutOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "Identity:Accounts:Lockout";

    /// <summary>
    /// Gets how many failed sign-ins in a row lock the account.
    /// </summary>
    [Range(1, 100)]
    public int MaxFailedAccessAttempts { get; init; } = 5;

    /// <summary>
    /// Gets how long a locked account stays locked.
    /// </summary>
    [Range(typeof(TimeSpan), "00:01:00", "1.00:00:00")]
    public TimeSpan DefaultLockoutTimeSpan { get; init; } = TimeSpan.FromMinutes(15);

    /// <summary>
    /// Gets a value indicating whether new accounts can be locked.
    /// </summary>
    public bool AllowedForNewUsers { get; init; } = true;
}
