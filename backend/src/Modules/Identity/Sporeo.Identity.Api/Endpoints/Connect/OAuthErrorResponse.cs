// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Text.Json.Serialization;
using Sporeo.BuildingBlocks.Api.Problems;

namespace Sporeo.Identity.Api.Endpoints.Connect;

/// <summary>
/// The OAuth error of <c>/connect/token</c> and <c>/connect/revoke</c>, which answer in the format of RFC 6749
/// instead of ProblemDetails. Published as <c>IdentityOAuthError</c>, because the OAuth endpoints are not in the
/// document.
/// </summary>
/// <remarks>
/// Only describes the response: OpenIddict writes it.
/// </remarks>
public sealed class OAuthErrorResponse
{
    /// <summary>
    /// The OAuth error code, e.g. <c>invalid_grant</c>.
    /// </summary>
    [JsonPropertyName("error")]
    public required string Error { get; init; }

    /// <summary>
    /// The description of the error, in English, for logs and developers.
    /// </summary>
    [JsonPropertyName("error_description")]
    public string? ErrorDescription { get; init; }

    /// <summary>
    /// The stable Sporeo code, which tells apart the causes that share an OAuth code, e.g.
    /// <c>SignIn.LockedOut</c> and <c>SignIn.InvalidCredentials</c>. Errors that OpenIddict writes on its own, such as
    /// <c>unsupported_grant_type</c>, have none.
    /// </summary>
    [JsonPropertyName("error_code")]
    public ErrorCode ErrorCode { get; init; }
}
