// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using FluentAssertions;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using Sporeo.Identity.Infrastructure.Configuration;

namespace Sporeo.Identity.Infrastructure.Tests.Configuration;

public sealed class TokenOptionsValidatorTests
{
    [Fact]
    public void TokenOptions_WithDefaultsAndAbsoluteIssuer_ShouldPass()
    {
        new IdentityTokenOptionsValidator()
            .Validate(null, new IdentityTokenOptions { Issuer = new Uri("https://identity.sporeo.app/") })
            .Succeeded.Should().BeTrue();
    }

    [Fact]
    public void TokenOptions_WithRelativeIssuerAndBadLifetimes_ShouldReportEachProblem()
    {
        var result = new IdentityTokenOptionsValidator().Validate(null, new IdentityTokenOptions
        {
            Issuer = new Uri("identity", UriKind.Relative),
            AccessTokenLifetime = TimeSpan.Zero,
            AdminRefreshTokenLifetime = TimeSpan.FromDays(30),
            RefreshTokenReuseLeeway = TimeSpan.FromSeconds(-1)
        });

        result.Failed.Should().BeTrue();
        result.Failures.Should().HaveCount(4);
    }

    [Fact]
    public void Certificates_InDevelopment_ShouldNotBeRequired()
    {
        CreateValidator(Environments.Development).Validate(null, new TokenCertificateOptions())
            .Succeeded.Should().BeTrue();
    }

    [Fact]
    public void Certificates_OutsideDevelopmentWhenMissing_ShouldFail()
    {
        var result = CreateValidator(Environments.Production).Validate(null, new TokenCertificateOptions());

        result.Failed.Should().BeTrue();
        result.Failures.Should().HaveCount(2);
    }

    [Fact]
    public void Certificates_OutsideDevelopmentWithWrongPassword_ShouldFailWithoutLeakingTheSecret()
    {
        var pfx = CreatePfx("right-password");
        var options = new TokenCertificateOptions
        {
            Signing = new TokenCertificate { Base64 = pfx, Password = "wrong-password" },
            Encryption = new TokenCertificate { Base64 = pfx, Password = "right-password" }
        };

        var result = CreateValidator(Environments.Production).Validate(null, options);

        result.Failures.Should().ContainSingle()
            .Which.Should().Contain("Signing").And.NotContain("wrong-password");
    }

    [Fact]
    public void Certificates_OutsideDevelopmentWithValidPfx_ShouldPass()
    {
        var certificate = new TokenCertificate { Base64 = CreatePfx("secret"), Password = "secret" };

        CreateValidator(Environments.Production)
            .Validate(null, new TokenCertificateOptions { Signing = certificate, Encryption = certificate })
            .Succeeded.Should().BeTrue();
    }

    private static TokenCertificateOptionsValidator CreateValidator(string environmentName)
    {
        var environment = Substitute.For<IHostEnvironment>();
        environment.EnvironmentName.Returns(environmentName);
        return new TokenCertificateOptionsValidator(environment);
    }

    private static string CreatePfx(string password)
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest("CN=Sporeo Identity Test", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddDays(1));
        return Convert.ToBase64String(certificate.Export(X509ContentType.Pfx, password));
    }
}
