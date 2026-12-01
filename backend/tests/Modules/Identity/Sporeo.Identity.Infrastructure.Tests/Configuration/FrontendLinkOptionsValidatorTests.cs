// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using Sporeo.Identity.Infrastructure.Configuration;

namespace Sporeo.Identity.Infrastructure.Tests.Configuration;

public sealed class FrontendLinkOptionsValidatorTests
{
    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    public void Validate_WithHttpsBaseUrl_ShouldSucceedInAnyEnvironment(string environmentName)
    {
        var result = CreateValidator(environmentName).Validate(null, CreateOptions("https://app.sporeo.app/web/"));

        result.Succeeded.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithHttpBaseUrlInDevelopment_ShouldSucceed()
    {
        var result = CreateValidator("Development").Validate(null, CreateOptions("http://localhost:5173"));

        result.Succeeded.Should().BeTrue();
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public void Validate_WithHttpBaseUrlOutsideDevelopment_ShouldFail(string environmentName)
    {
        var result = CreateValidator(environmentName).Validate(null, CreateOptions("http://app.sporeo.app"));

        result.Failed.Should().BeTrue();
        result.FailureMessage.Should().Contain("https outside Development");
    }

    // Configuration binds a host without a scheme as a relative URI, so [Required] alone lets it through.
    [Fact]
    public void Validate_WithRelativeBaseUrl_ShouldFail()
    {
        var options = new FrontendLinkOptions { BaseUrl = new Uri("app.sporeo.app", UriKind.RelativeOrAbsolute) };

        var result = CreateValidator("Development").Validate(null, options);

        result.Failed.Should().BeTrue();
        result.FailureMessage.Should().Contain("absolute URI");
    }

    [Fact]
    public void Validate_WithOtherScheme_ShouldFail()
    {
        var result = CreateValidator("Development").Validate(null, CreateOptions("ftp://app.sporeo.app"));

        result.Failed.Should().BeTrue();
        result.FailureMessage.Should().Contain("http or https");
    }

    [Theory]
    [InlineData("https://app.sporeo.app/?lang=pl")]
    [InlineData("https://app.sporeo.app/#home")]
    public void Validate_WithQueryOrFragment_ShouldFail(string baseUrl)
    {
        var result = CreateValidator("Production").Validate(null, CreateOptions(baseUrl));

        result.Failed.Should().BeTrue();
        result.FailureMessage.Should().Contain("query or a fragment");
    }

    [Fact]
    public void Validate_WithoutBaseUrl_ShouldLeaveItToTheRequiredAttribute()
    {
        var result = CreateValidator("Production").Validate(null, new FrontendLinkOptions());

        result.Succeeded.Should().BeTrue();
    }

    private static FrontendLinkOptions CreateOptions(string baseUrl) => new() { BaseUrl = new Uri(baseUrl) };

    private static FrontendLinkOptionsValidator CreateValidator(string environmentName)
    {
        var environment = Substitute.For<IHostEnvironment>();
        environment.EnvironmentName.Returns(environmentName);

        return new FrontendLinkOptionsValidator(environment);
    }
}
