// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.ComponentModel.DataAnnotations;

namespace Sporeo.Identity.Infrastructure.Configuration;

/// <summary>
/// Rules of the password reset links.
/// </summary>
public sealed class PasswordResetOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "Identity:Accounts:PasswordReset";

    /// <summary>
    /// Gets how long a password reset link stays valid. Shorter than the ASP.NET Core Identity default of one day,
    /// because a link left in a mailbox is a way into the account.
    /// </summary>
    [Range(typeof(TimeSpan), "00:05:00", "1.00:00:00")]
    public TimeSpan TokenLifespan { get; init; } = TimeSpan.FromHours(1);
}
