// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.ComponentModel.DataAnnotations;

namespace Sporeo.Identity.Infrastructure.Configuration;

/// <summary>
/// Password requirements checked whenever a password is set.
/// </summary>
public sealed class AccountPasswordOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "Identity:Accounts:Password";

    /// <summary>
    /// Gets the minimum password length.
    /// </summary>
    [Range(8, 128)]
    public int RequiredLength { get; init; } = 8;

    /// <summary>
    /// Gets the minimum number of distinct characters.
    /// </summary>
    [Range(1, 128)]
    public int RequiredUniqueChars { get; init; } = 1;

    /// <summary>
    /// Gets a value indicating whether a digit is required.
    /// </summary>
    public bool RequireDigit { get; init; } = true;

    /// <summary>
    /// Gets a value indicating whether a lowercase letter is required.
    /// </summary>
    public bool RequireLowercase { get; init; } = true;

    /// <summary>
    /// Gets a value indicating whether an uppercase letter is required.
    /// </summary>
    public bool RequireUppercase { get; init; } = true;

    /// <summary>
    /// Gets a value indicating whether a character other than a letter or digit is required.
    /// </summary>
    public bool RequireNonAlphanumeric { get; init; }
}
