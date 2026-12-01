// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.ComponentModel.DataAnnotations;
using Sporeo.Identity.Core.Accounts;

namespace Sporeo.Identity.Infrastructure.Configuration;

/// <summary>
/// The development administrator account created by the migrator (<c>Sporeo.Identity.Migrator</c>).
/// Allowed only in the Development environment; elsewhere the first administrator is created with the administrator CLI.
/// </summary>
public sealed class IdentitySeedOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "Identity:Seed";

    /// <summary>
    /// Gets a value indicating whether the administrator account is seeded. Roles are seeded regardless.
    /// </summary>
    public bool Enabled { get; init; }

    /// <summary>
    /// Gets the e-mail address of the seeded administrator.
    /// </summary>
    [EmailAddress]
    public string? AdminEmail { get; init; }

    /// <summary>
    /// Gets the password of the seeded administrator. A secret: pass it from user secrets or the AppHost parameter.
    /// </summary>
    public string? AdminPassword { get; init; }

    /// <summary>
    /// Gets the display name of the seeded administrator, sent in its registration event to the profile.
    /// </summary>
    [Required]
    [StringLength(AccountRules.DisplayNameMaxLength, MinimumLength = AccountRules.DisplayNameMinLength)]
    public string AdminDisplayName { get; init; } = "Administrator";
}
