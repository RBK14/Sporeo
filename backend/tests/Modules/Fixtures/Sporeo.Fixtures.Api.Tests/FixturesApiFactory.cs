using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.BuildingBlocks.Api.Authentication;

namespace Sporeo.Fixtures.Api.Tests;

/// <summary>
/// Hosts the Fixtures API with placeholder infrastructure settings. Requests authenticate with
/// <see cref="TestAuthenticationHandler"/> in place of the access tokens of the Identity service.
/// </summary>
public class FixturesApiFactory : WebApplicationFactory<Program>
{
    /// <summary>
    /// The authority JwtBearer is configured with. It is never contacted: no test sends a real token.
    /// </summary>
    public const string Authority = "https://identity.sporeo.test/";

    /// <summary>
    /// Gets whether <see cref="TestAuthenticationHandler"/> replaces JwtBearer as the default scheme.
    /// </summary>
    protected virtual bool UsesTestAuthentication => true;

    /// <summary>
    /// Creates a client authenticated as an administrator, with the roles a <c>sporeo-web</c> token carries.
    /// </summary>
    public HttpClient CreateAdminClient() =>
        CreateClientWithRoles(AuthorizationPolicies.AdminRole, "User");

    /// <summary>
    /// Creates a client authenticated with the given roles. <see cref="WebApplicationFactory{TEntryPoint}.CreateClient()"/>
    /// stays anonymous.
    /// </summary>
    public HttpClient CreateClientWithRoles(params string[] roles)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthenticationHandler.RolesHeader, string.Join(',', roles));

        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:fixtures-db", "Server=127.0.0.1,1433;Database=fixtures;User ID=sa;Password=placeholder;TrustServerCertificate=true");
        builder.UseSetting("ConnectionStrings:redis", "localhost:6379");
        builder.UseSetting("ConnectionStrings:rabbitmq", "amqp://guest:guest@localhost:5672");
        builder.UseSetting("ExternalProviders:TheSportsDb:BaseUrl", "https://www.thesportsdb.com/api/v1/json/");
        builder.UseSetting("ExternalProviders:TheSportsDb:ApiKey", "test-api-key");
        builder.UseSetting("ExternalProviders:TheSportsDb:RequestsPerMinute", "30");
        builder.UseSetting("ApiDocumentation:Enabled", "false");
        builder.UseSetting("Authentication:Jwt:Authority", Authority);

        if (UsesTestAuthentication)
        {
            // Registered after the API, so the default scheme set here replaces JwtBearer.
            builder.ConfigureTestServices(services => services
                .AddAuthentication(TestAuthenticationHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>(TestAuthenticationHandler.SchemeName, null));
        }
    }
}

/// <summary>
/// Hosts the Fixtures API with its real JwtBearer authentication.
/// </summary>
public sealed class JwtFixturesApiFactory : FixturesApiFactory
{
    protected override bool UsesTestAuthentication => false;
}
