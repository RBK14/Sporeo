// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using OpenIddict.Server;
using Sporeo.Identity.Infrastructure.Configuration;

namespace Sporeo.Identity.Infrastructure.Tokens;

/// <summary>
/// Applies the validated <see cref="IdentityTokenOptions"/> and, outside Development, the configured certificates
/// to the OpenIddict server. Runs after the builder configuration and before OpenIddict checks the result.
/// </summary>
internal sealed class ConfigureTokenServerOptions(
    IOptions<IdentityTokenOptions> tokenOptions,
    IOptions<TokenCertificateOptions> certificateOptions,
    IHostEnvironment environment) : IConfigureOptions<OpenIddictServerOptions>
{
    /// <inheritdoc />
    public void Configure(OpenIddictServerOptions options)
    {
        var tokens = tokenOptions.Value;

        options.Issuer = tokens.Issuer;
        options.AccessTokenLifetime = tokens.AccessTokenLifetime;
        options.RefreshTokenLifetime = tokens.RefreshTokenLifetime;
        options.RefreshTokenReuseLeeway = tokens.RefreshTokenReuseLeeway;

        if (environment.IsDevelopment())
        {
            // The development certificates are added by the builder.
            return;
        }

        var certificates = certificateOptions.Value;

        // The same algorithms as AddSigningCertificate and AddEncryptionCertificate of the OpenIddict builder.
        options.SigningCredentials.Add(new SigningCredentials(
            new X509SecurityKey(TokenCertificateLoader.Load(certificates.Signing)),
            SecurityAlgorithms.RsaSha256));

        options.EncryptionCredentials.Add(new EncryptingCredentials(
            new X509SecurityKey(TokenCertificateLoader.Load(certificates.Encryption)),
            SecurityAlgorithms.RsaOAEP,
            SecurityAlgorithms.Aes256CbcHmacSha512));
    }
}
