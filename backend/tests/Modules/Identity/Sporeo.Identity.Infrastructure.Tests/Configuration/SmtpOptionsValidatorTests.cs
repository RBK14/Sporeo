// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using MailKit.Security;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using Sporeo.Identity.Infrastructure.Configuration;

namespace Sporeo.Identity.Infrastructure.Tests.Configuration;

public sealed class SmtpOptionsValidatorTests
{
    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    public void Validate_WithSecuredConnection_ShouldSucceedInAnyEnvironment(string environmentName)
    {
        var result = CreateValidator(environmentName).Validate(null, CreateOptions(SecureSocketOptions.StartTls));

        result.Succeeded.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithoutSecurityInDevelopment_ShouldSucceed()
    {
        var result = CreateValidator("Development").Validate(null, CreateOptions(SecureSocketOptions.None));

        result.Succeeded.Should().BeTrue();
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public void Validate_WithoutSecurityOutsideDevelopment_ShouldFail(string environmentName)
    {
        var result = CreateValidator(environmentName).Validate(null, CreateOptions(SecureSocketOptions.None));

        result.Failed.Should().BeTrue();
        result.FailureMessage.Should().Contain("only in Development");
    }

    [Theory]
    [InlineData("mailer", null)]
    [InlineData(null, "secret")]
    public void Validate_WithPartOfTheCredentials_ShouldFail(string? user, string? password)
    {
        var options = CreateOptions(SecureSocketOptions.StartTls, user, password);

        var result = CreateValidator("Development").Validate(null, options);

        result.Failed.Should().BeTrue();
        result.FailureMessage.Should().Contain("set together");
    }

    [Fact]
    public void Validate_WithBothCredentials_ShouldSucceed()
    {
        var options = CreateOptions(SecureSocketOptions.StartTls, "mailer", "secret");

        var result = CreateValidator("Production").Validate(null, options);

        result.Succeeded.Should().BeTrue();
    }

    private static SmtpOptions CreateOptions(SecureSocketOptions security, string? user = null, string? password = null) => new()
    {
        Host = "smtp.sporeo.test",
        Security = security,
        User = user,
        Password = password,
        FromAddress = "no-reply@sporeo.app"
    };

    private static SmtpOptionsValidator CreateValidator(string environmentName)
    {
        var environment = Substitute.For<IHostEnvironment>();
        environment.EnvironmentName.Returns(environmentName);

        return new SmtpOptionsValidator(environment);
    }
}
