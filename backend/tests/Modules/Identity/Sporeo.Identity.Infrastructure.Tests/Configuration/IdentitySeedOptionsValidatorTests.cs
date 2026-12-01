// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using Sporeo.Identity.Infrastructure.Configuration;

namespace Sporeo.Identity.Infrastructure.Tests.Configuration;

public sealed class IdentitySeedOptionsValidatorTests
{
    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    public void Validate_WhenDisabled_ShouldSucceedInAnyEnvironment(string environmentName)
    {
        var result = CreateValidator(environmentName).Validate(null, new IdentitySeedOptions());

        result.Succeeded.Should().BeTrue();
    }

    [Fact]
    public void Validate_WhenEnabledInDevelopmentWithCredentials_ShouldSucceed()
    {
        var result = CreateValidator("Development").Validate(null, EnabledOptions());

        result.Succeeded.Should().BeTrue();
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public void Validate_WhenEnabledOutsideDevelopment_ShouldFail(string environmentName)
    {
        var result = CreateValidator(environmentName).Validate(null, EnabledOptions());

        result.Failed.Should().BeTrue();
        result.FailureMessage.Should().Contain("only in Development");
    }

    [Fact]
    public void Validate_WhenEnabledWithoutCredentials_ShouldFailForBoth()
    {
        var result = CreateValidator("Development").Validate(null, new IdentitySeedOptions { Enabled = true });

        result.Failed.Should().BeTrue();
        result.Failures.Should().HaveCount(2);
    }

    private static IdentitySeedOptions EnabledOptions() => new()
    {
        Enabled = true,
        AdminEmail = TestAccounts.AdminEmail,
        AdminPassword = TestAccounts.AdminPassword
    };

    private static IdentitySeedOptionsValidator CreateValidator(string environmentName)
    {
        var environment = Substitute.For<IHostEnvironment>();
        environment.EnvironmentName.Returns(environmentName);

        return new IdentitySeedOptionsValidator(environment);
    }
}
