// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Sporeo.Identity.Infrastructure.Configuration;

namespace Sporeo.Identity.Infrastructure.Tokens;

internal static class TokenCertificateLoader
{
    /// <summary>
    /// Loads a certificate from its base64 PFX. The key stays in memory only, so containers need no writable key store.
    /// </summary>
    public static X509Certificate2 Load(TokenCertificate certificate) =>
        X509CertificateLoader.LoadPkcs12(
            Convert.FromBase64String(certificate.Base64!),
            certificate.Password,
            X509KeyStorageFlags.EphemeralKeySet);

    /// <summary>Loads a certificate and requires its private key.</summary>
    /// <param name="certificate">The certificate settings; Base64 must be set.</param>
    /// <param name="key">The configuration key of the certificate, named in the error.</param>
    /// <exception cref="InvalidOperationException">The certificate does not load or has no private key. The message names the key, never the secret.</exception>
    public static X509Certificate2 LoadWithPrivateKey(TokenCertificate certificate, string key)
    {
        X509Certificate2 loaded;
        try
        {
            loaded = Load(certificate);
        }
        catch (Exception exception) when (exception is FormatException or CryptographicException)
        {
            // The original message stays out: it may describe the secret.
            throw new InvalidOperationException($"{key} could not be loaded; check the base64 value and the password.");
        }

        if (!loaded.HasPrivateKey)
        {
            loaded.Dispose();
            throw new InvalidOperationException($"{key} must contain the private key.");
        }

        return loaded;
    }
}
