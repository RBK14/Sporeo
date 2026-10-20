using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;

namespace Sporeo.BuildingBlocks.Api.Authentication;

/// <summary>
/// Configures the JwtBearer scheme from the validated <see cref="JwtAuthenticationOptions"/>.
/// </summary>
internal sealed class ConfigureJwtBearerOptions(
    IOptions<JwtAuthenticationOptions> options) : IConfigureNamedOptions<JwtBearerOptions>
{
    /// <summary>
    /// The <c>typ</c> header OpenIddict gives access tokens. Requiring it stops any other JWT signed with the same
    /// key from being accepted as an access token.
    /// </summary>
    private const string AccessTokenType = "at+jwt";

    /// <inheritdoc />
    public void Configure(string? name, JwtBearerOptions bearer)
    {
        if (name != JwtBearerDefaults.AuthenticationScheme)
        {
            return;
        }

        var settings = options.Value;

        bearer.Authority = settings.Authority!.ToString();
        bearer.Audience = settings.Audience;
        bearer.RequireHttpsMetadata = settings.RequireHttpsMetadata;

        // Keeps sub and role under their own names instead of the long WS-* claim types.
        bearer.MapInboundClaims = false;

        var validation = bearer.TokenValidationParameters;
        validation.NameClaimType = SporeoClaimTypes.Subject;
        validation.RoleClaimType = SporeoClaimTypes.Role;
        validation.ValidTypes = [AccessTokenType];
        validation.ClockSkew = settings.ClockSkew;
    }

    /// <inheritdoc />
    public void Configure(JwtBearerOptions bearer) => Configure(Options.DefaultName, bearer);
}
