// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.Hosting;
using Sporeo.Identity.Api.Tests.Infrastructure;
using Sporeo.Identity.Core.Sessions;
using Sporeo.Testing.AspNetCore;

namespace Sporeo.Identity.Api.Tests.Endpoints;

/// <summary>
/// Outside Development OpenIddict accepts only HTTPS requests. Behind the gateway TLS ends before the service,
/// so the scheme comes from the X-Forwarded-Proto header of the trusted proxy.
/// </summary>
[Collection(IdentityPostgresCollection.Name)]
public sealed class TokenEndpointBehindProxyTests(TokenEndpointBehindProxyTests.ProductionApiFactory factory)
    : IClassFixture<TokenEndpointBehindProxyTests.ProductionApiFactory>
{
    private const string Gateway = "10.0.0.4";

    [Fact]
    public async Task TokenRequest_ThroughTheTrustedProxyOverHttps_ShouldReachTheSignIn()
    {
        var error = await SendTokenRequestAsync(Gateway, forwardedProto: "https");

        // The request got past the transport check: only the wrong password stopped it.
        error.GetProperty("error").GetString().Should().Be("invalid_grant");
    }

    [Theory]
    [InlineData(Gateway, null)]
    [InlineData("198.51.100.7", "https")]
    public async Task TokenRequest_OverHttp_ShouldBeRejected(string sender, string? forwardedProto)
    {
        // Neither a missing header nor one from a sender that is not a trusted proxy makes the request HTTPS.
        var error = await SendTokenRequestAsync(sender, forwardedProto);

        error.GetProperty("error").GetString().Should().Be("invalid_request");
        error.GetProperty("error_uri").GetString().Should().EndWith("ID2083");
    }

    private async Task<JsonElement> SendTokenRequestAsync(string sender, string? forwardedProto)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/connect/token")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "password",
                ["username"] = "nobody@sporeo.local",
                ["password"] = "Wrong123",
                ["client_id"] = SignInClients.Web
            })
        }.From(sender);
        if (forwardedProto is not null)
        {
            request.Headers.Add("X-Forwarded-Proto", forwardedProto);
        }

        using var response = await factory.CreateClient().SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.Clone();
    }

    public sealed class ProductionApiFactory : IdentityTokenApiFactory
    {
        private const string CertificatePassword = "secret";

        private readonly string _signingCertificate = CreatePfx();
        private readonly string _encryptionCertificate = CreatePfx();

        protected override string DatabaseName => "Sporeo_Identity_BehindProxy_Tests";

        protected override string EnvironmentName => Environments.Production;

        // Everything Production requires on top of the base factory: no seed, HTTPS addresses, real certificates and
        // an encrypted SMTP connection, which is never opened.
        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["Identity:Seed:Enabled"] = "false",
            ["Identity:Tokens:Issuer"] = "https://gateway.sporeo.test/",
            ["Identity:Tokens:Certificates:Signing:Base64"] = _signingCertificate,
            ["Identity:Tokens:Certificates:Signing:Password"] = CertificatePassword,
            ["Identity:Tokens:Certificates:Encryption:Base64"] = _encryptionCertificate,
            ["Identity:Tokens:Certificates:Encryption:Password"] = CertificatePassword,
            ["Identity:Frontend:BaseUrl"] = "https://app.sporeo.test/",
            ["Email:Smtp:Security"] = "StartTls",
            ["Identity:RateLimiting:Password:PermitLimit"] = "10000",
            ["ForwardedHeaders:KnownProxies:0"] = Gateway
        };

        private static string CreatePfx()
        {
            using var key = RSA.Create(2048);
            var request = new CertificateRequest("CN=Sporeo Identity Test", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            request.CertificateExtensions.Add(
                new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment, critical: true));
            using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddDays(1));
            return Convert.ToBase64String(certificate.Export(X509ContentType.Pfx, CertificatePassword));
        }
    }
}
