// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using FluentAssertions;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.DataProtection.XmlEncryption;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using NSubstitute;
using Sporeo.Identity.Infrastructure.Configuration;

namespace Sporeo.Identity.Infrastructure.Tests.Accounts;

public sealed class AccountTokensRegistrationTests
{
    private const string EncryptionKey = "Identity:Tokens:Certificates:Encryption";

    [Fact]
    public void AddAccountTokens_InDevelopment_ShouldKeepTheKeysUnencrypted()
    {
        using var provider = Build(Environments.Development, new Dictionary<string, string?>());

        provider.GetRequiredService<IOptions<KeyManagementOptions>>().Value.XmlEncryptor.Should().BeNull();
    }

    [Fact]
    public void AddAccountTokens_OutsideDevelopment_ShouldEncryptTheKeysWithTheCertificate()
    {
        using var provider = Build(Environments.Production, new Dictionary<string, string?>
        {
            [$"{EncryptionKey}:Base64"] = CreatePfx("secret"),
            [$"{EncryptionKey}:Password"] = "secret"
        });

        provider.GetRequiredService<IOptions<KeyManagementOptions>>().Value.XmlEncryptor
            .Should().BeOfType<CertificateXmlEncryptor>();
    }

    [Fact]
    public void AddAccountTokens_OutsideDevelopmentWithoutTheCertificate_ShouldThrow()
    {
        var act = () => Build(Environments.Production, new Dictionary<string, string?>());

        act.Should().Throw<InvalidOperationException>().WithMessage($"*{EncryptionKey}:Base64*");
    }

    [Fact]
    public void AddAccountTokens_OutsideDevelopmentWithWrongPassword_ShouldThrowWithoutLeakingTheSecret()
    {
        var act = () => Build(Environments.Production, new Dictionary<string, string?>
        {
            [$"{EncryptionKey}:Base64"] = CreatePfx("right-password"),
            [$"{EncryptionKey}:Password"] = "wrong-password"
        });

        act.Should().Throw<InvalidOperationException>()
            .Which.Message.Should().Contain(EncryptionKey).And.NotContain("wrong-password");
    }

    [Fact]
    public void AddAccountTokens_ShouldApplyTheConfiguredLifespan()
    {
        using var provider = Build(Environments.Development, new Dictionary<string, string?>
        {
            [$"{PasswordResetOptions.SectionName}:TokenLifespan"] = "00:30:00"
        });

        provider.GetRequiredService<IOptions<DataProtectionTokenProviderOptions>>().Value.TokenLifespan
            .Should().Be(TimeSpan.FromMinutes(30));
    }

    [Theory]
    [InlineData("00:01:00")]
    [InlineData("2.00:00:00")]
    public void AddAccountTokens_WithLifespanOutOfRange_ShouldFailValidation(string lifespan)
    {
        using var provider = Build(Environments.Development, new Dictionary<string, string?>
        {
            [$"{PasswordResetOptions.SectionName}:TokenLifespan"] = lifespan
        });

        var act = () => provider.GetRequiredService<IOptions<PasswordResetOptions>>().Value;

        act.Should().Throw<OptionsValidationException>();
    }

    private static ServiceProvider Build(string environmentName, Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var environment = Substitute.For<IHostEnvironment>();
        environment.EnvironmentName.Returns(environmentName);

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(environment);
        services.AddAccountTokens(configuration, environment);

        return services.BuildServiceProvider();
    }

    private static string CreatePfx(string password)
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest("CN=Sporeo Identity Test", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddDays(1));
        return Convert.ToBase64String(certificate.Export(X509ContentType.Pfx, password));
    }
}
