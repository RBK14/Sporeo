// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using NSubstitute;
using Sporeo.Identity.Core.Email;
using Sporeo.Identity.Core.Email.Abstractions;
using Sporeo.Identity.Infrastructure.Configuration;
using Sporeo.Identity.Infrastructure.Email;

namespace Sporeo.Identity.Infrastructure.Tests.Email;

public sealed class EmailRegistrationTests
{
    [Fact]
    public void AddEmail_ShouldResolveTheSenderAndLinks()
    {
        using var provider = CreateProvider(ValidSettings());
        using var scope = provider.CreateScope();

        scope.ServiceProvider.GetRequiredService<IEmailSender>().Should().BeOfType<SmtpEmailSender>();
        provider.GetRequiredService<FrontendLinks>().PasswordReset(Guid.Empty, "abc").AbsoluteUri
            .Should().StartWith("https://app.sporeo.app/reset-password?");
    }

    [Fact]
    public void AddEmail_ShouldTakeTheDefaultsFromTheOptions()
    {
        using var provider = CreateProvider(ValidSettings());

        var smtp = provider.GetRequiredService<IOptions<SmtpOptions>>().Value;

        smtp.Port.Should().Be(587);
        smtp.FromAddress.Should().Be("no-reply@sporeo.app");
        smtp.FromName.Should().Be("Sporeo");
        smtp.Timeout.Should().Be(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public void AddEmail_WithoutSmtpHost_ShouldFailValidation()
    {
        var settings = ValidSettings();
        settings.Remove("Email:Smtp:Host");
        using var provider = CreateProvider(settings);

        var read = () => provider.GetRequiredService<IOptions<SmtpOptions>>().Value;

        read.Should().Throw<OptionsValidationException>();
    }

    [Fact]
    public void AddEmail_WithoutFrontendBaseUrl_ShouldFailValidation()
    {
        var settings = ValidSettings();
        settings.Remove("Identity:Frontend:BaseUrl");
        using var provider = CreateProvider(settings);

        var read = () => provider.GetRequiredService<FrontendLinks>();

        read.Should().Throw<OptionsValidationException>();
    }

    // A host without a scheme binds as a relative URI; it must stop the host at start, not fail the first e-mail.
    [Fact]
    public void AddEmail_WithRelativeFrontendBaseUrl_ShouldFailValidation()
    {
        var settings = ValidSettings();
        settings["Identity:Frontend:BaseUrl"] = "app.sporeo.app";
        using var provider = CreateProvider(settings);

        var read = () => provider.GetRequiredService<IOptions<FrontendLinkOptions>>().Value;

        read.Should().Throw<OptionsValidationException>().Which.Message.Should().Contain("absolute URI");
    }

    private static Dictionary<string, string?> ValidSettings() => new()
    {
        ["Email:Smtp:Host"] = "smtp.sporeo.test",
        ["Identity:Frontend:BaseUrl"] = "https://app.sporeo.app"
    };

    private static ServiceProvider CreateProvider(Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var environment = Substitute.For<IHostEnvironment>();
        environment.EnvironmentName.Returns(Environments.Production);

        return new ServiceCollection()
            .AddLogging()
            .AddSingleton(environment)
            .AddEmail(configuration)
            .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }
}
