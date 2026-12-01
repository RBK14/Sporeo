// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.ComponentModel.DataAnnotations;

namespace Sporeo.Identity.Infrastructure.Configuration;

/// <summary>
/// The frontend pages that e-mails link to. The links lead to the frontend, never to the API.
/// </summary>
public sealed class FrontendLinkOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "Identity:Frontend";

    /// <summary>
    /// Gets the absolute address of the web frontend; it may include a path.
    /// </summary>
    [Required]
    public Uri? BaseUrl { get; init; }

    /// <summary>
    /// Gets the path of the page that sets a new password, relative to <see cref="BaseUrl"/>.
    /// </summary>
    [Required]
    public string ResetPasswordPath { get; init; } = "reset-password";

    /// <summary>
    /// Gets the path of the page that confirms the e-mail address, relative to <see cref="BaseUrl"/>.
    /// </summary>
    [Required]
    public string ConfirmEmailPath { get; init; } = "confirm-email";
}
