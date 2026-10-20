using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Api.Authentication;
using Sporeo.BuildingBlocks.Application.Abstractions.Identity;

namespace Sporeo.BuildingBlocks.Api.Tests.Authentication;

public class JwtAuthenticationRegistrationTests
{
    [Theory]
    [InlineData(null, "true")]
    [InlineData("identity.sporeo.test", "true")]
    [InlineData("ftp://identity.sporeo.test", "false")]
    [InlineData("http://identity.sporeo.test", "true")]
    public void Options_ShouldFailValidation_WhenAuthorityIsInvalid(string? authority, string requireHttpsMetadata)
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["Authentication:Jwt:Authority"] = authority,
            ["Authentication:Jwt:RequireHttpsMetadata"] = requireHttpsMetadata
        });

        var act = () => provider.GetRequiredService<IOptions<JwtAuthenticationOptions>>().Value;

        act.Should().Throw<OptionsValidationException>();
    }

    [Fact]
    public void Options_ShouldFailValidation_WhenClockSkewIsNegative()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["Authentication:Jwt:Authority"] = "https://identity.sporeo.test",
            ["Authentication:Jwt:ClockSkew"] = "-00:00:01"
        });

        var act = () => provider.GetRequiredService<IOptions<JwtAuthenticationOptions>>().Value;

        act.Should().Throw<OptionsValidationException>();
    }

    [Fact]
    public void Options_ShouldAcceptHttpAuthority_WhenHttpsMetadataIsNotRequired()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["Authentication:Jwt:Authority"] = "http://identity-api",
            ["Authentication:Jwt:RequireHttpsMetadata"] = "false"
        });

        var options = provider.GetRequiredService<IOptions<JwtAuthenticationOptions>>().Value;

        options.Authority.Should().Be(new Uri("http://identity-api"));
        options.Audience.Should().Be("sporeo-api");
    }

    [Fact]
    public void JwtBearerOptions_ShouldBeConfiguredFromOptions()
    {
        using var provider = BuildProvider(ValidSettings());

        var bearer = provider.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>()
            .Get(JwtBearerDefaults.AuthenticationScheme);

        bearer.Authority.Should().Be("https://identity.sporeo.test/");
        bearer.Audience.Should().Be("sporeo-api");
        bearer.RequireHttpsMetadata.Should().BeTrue();
        bearer.MapInboundClaims.Should().BeFalse();
        bearer.TokenValidationParameters.NameClaimType.Should().Be(SporeoClaimTypes.Subject);
        bearer.TokenValidationParameters.RoleClaimType.Should().Be(SporeoClaimTypes.Role);
        bearer.TokenValidationParameters.ValidTypes.Should().BeEquivalentTo("at+jwt");
        bearer.TokenValidationParameters.ClockSkew.Should().Be(TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task DefaultScheme_ShouldBeJwtBearer()
    {
        using var provider = BuildProvider(ValidSettings());

        var schemes = provider.GetRequiredService<IAuthenticationSchemeProvider>();

        var authenticate = await schemes.GetDefaultAuthenticateSchemeAsync();
        var challenge = await schemes.GetDefaultChallengeSchemeAsync();
        authenticate!.Name.Should().Be(JwtBearerDefaults.AuthenticationScheme);
        challenge!.Name.Should().Be(JwtBearerDefaults.AuthenticationScheme);
    }

    [Theory]
    [InlineData("Admin", true)]
    [InlineData("User", false)]
    public async Task AdminPolicy_ShouldRequireAdminRole(string role, bool expected)
    {
        using var provider = BuildProvider(ValidSettings());
        var authorization = provider.GetRequiredService<IAuthorizationService>();
        var user = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(SporeoClaimTypes.Subject, Guid.NewGuid().ToString()), new Claim(SporeoClaimTypes.Role, role)],
            authenticationType: JwtBearerDefaults.AuthenticationScheme,
            nameType: SporeoClaimTypes.Subject,
            roleType: SporeoClaimTypes.Role));

        var result = await authorization.AuthorizeAsync(user, AuthorizationPolicies.Admin);

        result.Succeeded.Should().Be(expected);
    }

    [Fact]
    public async Task AdminPolicy_ShouldRejectAnonymousUser()
    {
        using var provider = BuildProvider(ValidSettings());
        var authorization = provider.GetRequiredService<IAuthorizationService>();

        var result = await authorization.AuthorizeAsync(new ClaimsPrincipal(new ClaimsIdentity()), AuthorizationPolicies.Admin);

        result.Succeeded.Should().BeFalse();
    }

    [Fact]
    public void AddBuildingBlocksUserContext_ShouldRegisterHttpUserContext()
    {
        var services = new ServiceCollection();
        services.AddBuildingBlocksUserContext();
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        scope.ServiceProvider.GetRequiredService<IUserContext>().Should().BeOfType<HttpUserContext>();
    }

    private static Dictionary<string, string?> ValidSettings() => new()
    {
        ["Authentication:Jwt:Authority"] = "https://identity.sporeo.test"
    };

    private static ServiceProvider BuildProvider(Dictionary<string, string?> values)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddBuildingBlocksJwtAuthentication(configuration);

        return services.BuildServiceProvider();
    }
}
