using Microsoft.AspNetCore.Authentication;
using OpenIddict.Server.AspNetCore;
using Sporeo.BuildingBlocks.Domain.Results;
using Errors = Sporeo.Identity.Core.Common.Errors;
using OAuthErrors = OpenIddict.Abstractions.OpenIddictConstants.Errors;

namespace Sporeo.Identity.Api.Extensions;

/// <summary>
/// Turns errors into OAuth error responses (<c>error</c>, <c>error_description</c>) of the token endpoint,
/// which OAuth clients expect instead of ProblemDetails.
/// </summary>
internal static class OAuthErrorResults
{
    public static IResult ToOAuthError(this Error error)
    {
        if (error is ValidationError validationError)
        {
            return Forbid(
                OAuthErrors.InvalidRequest,
                string.Join(" ", validationError.Errors.Select(fieldError => fieldError.Message)));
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

        return Forbid(code, error.Message);
    }

    public static IResult Forbid(string error, string description) =>
        Results.Forbid(
            new AuthenticationProperties(new Dictionary<string, string?>
            {
                [OpenIddictServerAspNetCoreConstants.Properties.Error] = error,
                [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = description
            }),
            [OpenIddictServerAspNetCoreDefaults.AuthenticationScheme]);
}
