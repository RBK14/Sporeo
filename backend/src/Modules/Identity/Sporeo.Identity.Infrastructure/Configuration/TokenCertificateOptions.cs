// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Identity.Infrastructure.Configuration;

/// <summary>
/// The certificates of the token server outside Development. Every instance of the service must use the same ones,
/// otherwise tokens issued by one instance fail on another. Secrets: pass them from user secrets or the environment.
/// </summary>
public sealed class TokenCertificateOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "Identity:Tokens:Certificates";

    /// <summary>
    /// Gets the certificate that signs the tokens. Its public key is served by the JWKS endpoint.
    /// </summary>
    public TokenCertificate Signing { get; init; } = new();

    /// <summary>
    /// Gets the certificate that encrypts refresh tokens. Access tokens are signed only, so other services can read them.
    /// </summary>
    public TokenCertificate Encryption { get; init; } = new();
}

/// <summary>
/// A PKCS#12 (PFX) certificate with its private key.
/// </summary>
public sealed class TokenCertificate
{
    /// <summary>
    /// Gets the PFX file encoded in base64.
    /// </summary>
    public string? Base64 { get; init; }

    /// <summary>
    /// Gets the password of the PFX file.
    /// </summary>
    public string? Password { get; init; }
}
