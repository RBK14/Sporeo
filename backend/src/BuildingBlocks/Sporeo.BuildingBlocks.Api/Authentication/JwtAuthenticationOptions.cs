using System.ComponentModel.DataAnnotations;

namespace Sporeo.BuildingBlocks.Api.Authentication;

/// <summary>
/// Settings of the validation of the access tokens issued by the Sporeo Identity service, bound from the
/// <c>Authentication:Jwt</c> section.
/// </summary>
public sealed class JwtAuthenticationOptions
{
    /// <summary>
    /// The configuration section the options are bound from.
    /// </summary>
    public const string SectionName = "Authentication:Jwt";

    /// <summary>
    /// Gets the address of the Identity service, where the discovery document and the signing keys are read from.
    /// It may be an internal address: the issuer of the tokens comes from discovery, not from this value.
    /// </summary>
    [Required]
    public Uri? Authority { get; init; }

    /// <summary>
    /// Gets the audience the access tokens must carry in their <c>aud</c> claim.
    /// </summary>
    [Required]
    [MinLength(1)]
    public string Audience { get; init; } = "sporeo-api";

    /// <summary>
    /// Gets whether the discovery document must be read over HTTPS. Turned off only for local development.
    /// </summary>
    public bool RequireHttpsMetadata { get; init; } = true;

    /// <summary>
    /// Gets the clock difference tolerated when the lifetime of a token is checked. Kept well below the default of
    /// 5 minutes, which would be half the lifetime of an access token.
    /// </summary>
    public TimeSpan ClockSkew { get; init; } = TimeSpan.FromMinutes(1);
}
