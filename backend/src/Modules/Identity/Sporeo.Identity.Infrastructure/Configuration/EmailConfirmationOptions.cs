// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.ComponentModel.DataAnnotations;

namespace Sporeo.Identity.Infrastructure.Configuration;

/// <summary>
/// Rules of the e-mail address confirmation.
/// </summary>
public sealed class EmailConfirmationOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "Identity:Accounts:EmailConfirmation";

    /// <summary>
    /// Gets a value indicating whether an account must confirm its e-mail address before it can sign in, and before
    /// a password reset link is sent to it. The confirmation e-mail goes out after every sign-up either way.
    /// </summary>
    public bool Required { get; init; }

    /// <summary>
    /// Gets how long an e-mail confirmation link stays valid. Longer than a password reset link: it only proves the
    /// address and opens no way into the account.
    /// </summary>
    [Range(typeof(TimeSpan), "01:00:00", "7.00:00:00")]
    public TimeSpan TokenLifespan { get; init; } = TimeSpan.FromDays(1);
}
