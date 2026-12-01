// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Identity.Core.Email;

/// <summary>
/// Builds the links that e-mails send to the frontend, never to the API: the frontend page reads the parameters and
/// calls the API itself.
/// </summary>
/// <remarks>
/// The token travels in the query, so the frontend pages that read it must send <c>Referrer-Policy: no-referrer</c>,
/// load no third-party scripts and remove it from the address once read.
/// </remarks>
public sealed class FrontendLinks
{
    private readonly Uri _baseUrl;
    private readonly string _resetPasswordPath;
    private readonly string _confirmEmailPath;

    /// <summary>
    /// Initializes a new instance of the <see cref="FrontendLinks"/> class.
    /// </summary>
    /// <param name="baseUrl">The absolute address of the frontend; it may include a path.</param>
    /// <param name="resetPasswordPath">The path of the page that sets a new password, relative to <paramref name="baseUrl"/>.</param>
    /// <param name="confirmEmailPath">The path of the page that confirms the e-mail address, relative to <paramref name="baseUrl"/>.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="baseUrl"/> is not absolute or a path is blank.</exception>
    public FrontendLinks(Uri baseUrl, string resetPasswordPath, string confirmEmailPath)
    {
        ArgumentNullException.ThrowIfNull(baseUrl);
        if (!baseUrl.IsAbsoluteUri)
        {
            throw new ArgumentException("The frontend base URL must be absolute.", nameof(baseUrl));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(resetPasswordPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(confirmEmailPath);

        // A trailing slash keeps the path of the base URL when the page path is combined with it.
        _baseUrl = baseUrl.AbsoluteUri.EndsWith('/') ? baseUrl : new Uri(baseUrl.AbsoluteUri + "/");
        _resetPasswordPath = resetPasswordPath.Trim('/');
        _confirmEmailPath = confirmEmailPath.Trim('/');
    }

    /// <summary>
    /// Builds the link of the page that sets a new password.
    /// </summary>
    /// <param name="userId">The account identifier.</param>
    /// <param name="token">The password reset token, already encoded for a URL.</param>
    /// <returns>The absolute link with the <c>userId</c> and <c>token</c> query parameters.</returns>
    public Uri PasswordReset(Guid userId, string token) => Build(_resetPasswordPath, userId, token);

    /// <summary>
    /// Builds the link of the page that confirms the e-mail address.
    /// </summary>
    /// <param name="userId">The account identifier.</param>
    /// <param name="token">The e-mail confirmation token, already encoded for a URL.</param>
    /// <returns>The absolute link with the <c>userId</c> and <c>token</c> query parameters.</returns>
    public Uri EmailConfirmation(Guid userId, string token) => Build(_confirmEmailPath, userId, token);

    private Uri Build(string path, Guid userId, string token)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(token);

        var query = $"?userId={userId:D}&token={Uri.EscapeDataString(token)}";

        return new Uri(_baseUrl, path + query);
    }
}
