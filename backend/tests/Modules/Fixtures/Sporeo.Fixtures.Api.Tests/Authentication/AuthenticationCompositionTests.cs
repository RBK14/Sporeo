// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Api.Authentication;

namespace Sporeo.Fixtures.Api.Tests.Authentication;

/// <summary>
/// The API authenticates with the shared JwtBearer of the building blocks. The signed tokens themselves are covered
/// by the end-to-end tests of the building blocks.
/// </summary>
public sealed class AuthenticationCompositionTests : IClassFixture<JwtFixturesApiFactory>
{
    private readonly JwtFixturesApiFactory _factory;

    public AuthenticationCompositionTests(JwtFixturesApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task DefaultScheme_ShouldBeJwtBearer()
    {
        var schemes = _factory.Services.GetRequiredService<IAuthenticationSchemeProvider>();

        var scheme = await schemes.GetDefaultAuthenticateSchemeAsync();

        scheme!.Name.Should().Be(JwtBearerDefaults.AuthenticationScheme);
    }

    [Fact]
    public void JwtBearer_ShouldUseTheConfiguredAuthorityAndAudience()
    {
        var bearer = _factory.Services.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>()
            .Get(JwtBearerDefaults.AuthenticationScheme);

        bearer.Authority.Should().Be(FixturesApiFactory.Authority);
        bearer.Audience.Should().Be("sporeo-api");
        bearer.TokenValidationParameters.RoleClaimType.Should().Be(SporeoClaimTypes.Role);
    }

    [Fact]
    public void Startup_WithoutAuthority_ShouldFail()
    {
        using var factory = _factory.WithWebHostBuilder(builder =>
            builder.UseSetting("Authentication:Jwt:Authority", null));

        var start = () => factory.Services;

        start.Should().Throw<OptionsValidationException>()
            .Which.OptionsType.Should().Be<JwtAuthenticationOptions>();
    }
}
