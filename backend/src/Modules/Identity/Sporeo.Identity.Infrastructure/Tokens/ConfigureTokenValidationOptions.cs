using Microsoft.Extensions.Options;
using OpenIddict.Validation;
using Sporeo.Identity.Infrastructure.Configuration;

namespace Sporeo.Identity.Infrastructure.Tokens;

/// <summary>
/// Applies the audience from the validated <see cref="IdentityTokenOptions"/> to the local OpenIddict validation,
/// so the Identity service accepts the same access tokens as the resource services. The issuer and the signing keys
/// come from the local server.
/// </summary>
internal sealed class ConfigureTokenValidationOptions(IOptions<IdentityTokenOptions> tokenOptions)
    : IConfigureOptions<OpenIddictValidationOptions>
{
    /// <inheritdoc />
    public void Configure(OpenIddictValidationOptions options) =>
        options.Audiences.Add(tokenOptions.Value.Audience);
}
