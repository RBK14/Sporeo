using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Sporeo.Identity.Core.Accounts;
using Sporeo.Identity.Core.Accounts.Abstractions;
using Sporeo.Identity.Core.Accounts.Model;
using Sporeo.Identity.Infrastructure;
using Sporeo.Testing.SqlServer;

namespace Sporeo.Identity.Api.Tests.Infrastructure;

/// <summary>
/// Hosts the Identity API over a fresh SQL Server test database (LocalDB, or the server from SPOREO_TEST_SQLSERVER),
/// migrated and seeded like <c>--migrate</c> does,
/// with the development administrator. OpenIddict revokes token chains with bulk updates, which the EF Core
/// in-memory provider does not support, so the token flow needs SQL Server.
/// </summary>
public class IdentityTokenApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string Issuer = "http://localhost/";
    public const string AdminEmail = "admin@sporeo.local";
    public const string AdminPassword = "Admin123!";
    public const string UserPassword = "Player123";

    protected virtual string DatabaseName => "Sporeo_Identity_Token_Tests";

    protected virtual IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
    {
        // No leeway, so a reused refresh token revokes its session at once.
        ["Identity:Tokens:RefreshTokenReuseLeeway"] = "00:00:00",
        ["Identity:RateLimiting:Password:PermitLimit"] = "10000",
        ["Identity:RateLimiting:Refresh:PermitLimit"] = "10000"
    };

    public async Task InitializeAsync()
    {
        await SqlServerTestDatabase.EnsureAvailableAsync();
        await SqlServerTestDatabase.RecreateDatabaseAsync(DatabaseName);
        await Services.InitializeDatabaseAsync();
    }

    public new async Task DisposeAsync() => await base.DisposeAsync();

    /// <summary>
    /// Creates an account with its own e-mail address, so tests that lock it out or change it stay independent.
    /// </summary>
    public async Task<(Guid Id, string Email)> CreateUserAsync(params string[] roles)
    {
        var email = $"user-{Guid.NewGuid():N}@sporeo.local";

        await using var scope = Services.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<IAccountService>()
            .CreateAsync(new NewAccount(email, UserPassword, roles.Length == 0 ? [Roles.User] : roles, EmailConfirmed: true));

        return (result.Value, email);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(Environments.Development);
        builder.UseSetting("ConnectionStrings:identity-db", SqlServerTestDatabase.CreateConnectionString(DatabaseName));
        builder.UseSetting("Identity:Seed:Enabled", "true");
        builder.UseSetting("Identity:Seed:AdminEmail", AdminEmail);
        builder.UseSetting("Identity:Seed:AdminPassword", AdminPassword);
        builder.UseSetting("Identity:Tokens:Issuer", Issuer);

        foreach (var (key, value) in Settings)
        {
            builder.UseSetting(key, value);
        }
    }
}
