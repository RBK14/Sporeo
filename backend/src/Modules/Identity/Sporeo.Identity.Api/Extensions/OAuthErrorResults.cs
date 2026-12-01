// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.AspNetCore.Authentication;
using OpenIddict.Server.AspNetCore;
using Sporeo.BuildingBlocks.Domain.Results;
using Errors = Sporeo.Identity.Core.Common.Errors;
using OAuthErrors = OpenIddict.Abstractions.OpenIddictConstants.Errors;

namespace Sporeo.Identity.Api.Extensions;

/// <summary>
/// Turns errors into OAuth error responses (<c>error</c>, <c>error_description</c>) of the token endpoint,
/// which OAuth clients expect instead of ProblemDetails. Each of them also carries its stable code in
/// <see cref="ErrorCodeParameter"/>, because every failed sign-in shares <c>invalid_grant</c>.
/// </summary>
internal static class OAuthErrorResults
{
    /// <summary>
    /// The response parameter with the stable code of the error, e.g. <c>SignIn.EmailNotConfirmed</c>, which the apps
    /// tell the cases apart by; the description is text for people and may change.
    /// </summary>
    public const string ErrorCodeParameter = "error_code";

    public static IResult ToOAuthError(this Error error)
    {
        if (error is ValidationError validationError)
        {
            return Forbid(
                OAuthErrors.InvalidRequest,
                string.Join(" ", validationError.Errors.Select(fieldError => fieldError.Message)),
                validationError.Code);
        }

        // Each sign-in error of Core gets its OAuth code here. An unmapped code is a programming error, so it surfaces as 500.
        var code = error.Code switch
        {
            var value when value == Errors.SignIn.InvalidCredentials.Code => OAuthErrors.InvalidGrant,
            var value when value == Errors.SignIn.LockedOut.Code => OAuthErrors.InvalidGrant,
            var value when value == Errors.SignIn.EmailNotConfirmed.Code => OAuthErrors.InvalidGrant,
            var value when value == Errors.SignIn.SessionExpired.Code => OAuthErrors.InvalidGrant,
            _ => throw new InvalidOperationException($"Error '{error.Code}' has no OAuth error mapping.")
        };

        return Forbid(code, error.Message, error.Code);
    }

    public static IResult Forbid(string error, string description, string? errorCode = null)
    {
        var properties = new AuthenticationProperties(new Dictionary<string, string?>
        {
            [OpenIddictServerAspNetCoreConstants.Properties.Error] = error,
            [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = description
        });

        // OpenIddict writes the parameters of the properties into the error response next to error and error_description.
        if (errorCode is not null)
        {
            properties.Parameters[ErrorCodeParameter] = errorCode;
        }

        return Results.Forbid(properties, [OpenIddictServerAspNetCoreDefaults.AuthenticationScheme]);
    }
}
