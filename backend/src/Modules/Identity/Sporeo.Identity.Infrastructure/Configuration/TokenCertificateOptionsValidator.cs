using System.Security.Cryptography;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Sporeo.Identity.Infrastructure.Tokens;

namespace Sporeo.Identity.Infrastructure.Configuration;

/// <summary>
/// Requires both token certificates outside Development and checks that each loads with a private key,
/// so a wrong secret stops the service at startup instead of failing the first token request.
/// Development uses the development certificates of OpenIddict instead.
/// </summary>
internal sealed class TokenCertificateOptionsValidator(IHostEnvironment environment)
    : IValidateOptions<TokenCertificateOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, TokenCertificateOptions options)
    {
        if (environment.IsDevelopment())
        {
            return ValidateOptionsResult.Success;
        }

        var failures = new List<string>();
        Check(options.Signing, nameof(TokenCertificateOptions.Signing), failures);
        Check(options.Encryption, nameof(TokenCertificateOptions.Encryption), failures);

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }

    private static void Check(TokenCertificate certificate, string name, List<string> failures)
    {
        var key = $"{TokenCertificateOptions.SectionName}:{name}";

        if (string.IsNullOrWhiteSpace(certificate.Base64))
        {
            failures.Add($"{key}:Base64 is required outside Development.");
            return;
        }

        try
        {
            using var loaded = TokenCertificateLoader.Load(certificate);
            if (!loaded.HasPrivateKey)
            {
                failures.Add($"{key} must contain the private key.");
            }
        }
        catch (Exception exception) when (exception is FormatException or CryptographicException)
        {
            // The exception message stays out: it may describe the secret.
            failures.Add($"{key} could not be loaded; check the base64 value and the password.");
        }
    }
}
