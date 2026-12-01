// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Sporeo.Identity.Infrastructure.Configuration;

namespace Sporeo.Identity.Infrastructure.Tokens;

/// <summary>
/// Encrypts the Data Protection keys kept in <c>identity.data_protection_keys</c> with the encryption certificate of the
/// token server. Without it the keys lie in the database in plain text, and anyone who can read the database, where
/// the security stamps are too, could forge a password reset link for any account.
/// </summary>
/// <remarks>
/// The certificate is loaded into memory only, not into a certificate store, so it is also registered for decryption
/// explicitly. Keys written with a certificate can be read only with that certificate: when the encryption certificate
/// is rotated, the old one must stay available for decryption until its keys expire.
/// </remarks>
// TODO: accept retired certificates for decryption (UnprotectKeysWithAnyCertificate takes several), so the encryption
// certificate can be rotated without losing the keys that protect the links already sent.
internal static class DataProtectionKeyEncryption
{
    /// <summary>
    /// Encrypts the keys with the certificate from <c>Identity:Tokens:Certificates:Encryption</c>.
    /// Data Protection needs the certificate while the services are registered, so it is loaded here, before the
    /// validated options exist, and a missing or broken one stops the registration.
    /// </summary>
    /// <param name="builder">The Data Protection builder.</param>
    /// <param name="configuration">The application configuration containing the certificate.</param>
    /// <returns>The same <paramref name="builder"/> instance for chaining.</returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the certificate is missing, cannot be loaded or has no private key.
    /// </exception>
    public static IDataProtectionBuilder ProtectKeysWithTokenEncryptionCertificate(
        this IDataProtectionBuilder builder,
        IConfiguration configuration)
    {
        const string key = $"{TokenCertificateOptions.SectionName}:{nameof(TokenCertificateOptions.Encryption)}";

        var certificate = configuration.GetSection(key).Get<TokenCertificate>();
        if (string.IsNullOrWhiteSpace(certificate?.Base64))
        {
            throw new InvalidOperationException(
                $"{key}:Base64 is required outside Development: it encrypts the Data Protection keys.");
        }

        var loaded = TokenCertificateLoader.LoadWithPrivateKey(certificate, key);
        return builder
            .ProtectKeysWithCertificate(loaded)
            .UnprotectKeysWithAnyCertificate(loaded);
    }
}
