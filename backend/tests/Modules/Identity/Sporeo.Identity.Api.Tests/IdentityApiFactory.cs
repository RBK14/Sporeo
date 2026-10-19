using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;

namespace Sporeo.Identity.Api.Tests;

/// <summary>
/// Hosts the Identity API in memory with a placeholder connection string; nothing here opens a database connection.
/// </summary>
public sealed class IdentityApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(Environments.Development);
        builder.UseSetting(
            "ConnectionStrings:identity-db",
            "Server=127.0.0.1,1433;Database=Identity;User ID=sa;Password=placeholder;TrustServerCertificate=true");
        builder.UseSetting("Identity:Tokens:Issuer", "http://localhost/");
    }
}
