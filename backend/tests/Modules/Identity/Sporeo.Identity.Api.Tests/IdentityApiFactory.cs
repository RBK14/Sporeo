using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;

namespace Sporeo.Identity.Api.Tests;

/// <summary>
/// Hosts the Identity API in memory with placeholder connection strings; nothing here opens a database connection
/// or reaches the broker.
/// </summary>
public sealed class IdentityApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(Environments.Development);
        builder.UseSetting(
            "ConnectionStrings:identity-db",
            "Server=127.0.0.1,1433;Database=Identity;User ID=sa;Password=placeholder;TrustServerCertificate=true");
        builder.UseSetting("ConnectionStrings:rabbitmq", "amqp://guest:guest@localhost:5672");
        builder.UseSetting("Identity:Tokens:Issuer", "http://localhost/");

        builder.ConfigureTestServices(services =>
        {
            // The bus and the outbox delivery would reach for RabbitMQ and the placeholder database.
            services.RemoveAll<IHostedService>();

            // A bus that never starts reports itself unhealthy; the health endpoints are tested without a broker.
            services.Configure<HealthCheckServiceOptions>(options =>
            {
                var busChecks = options.Registrations.Where(check => check.Tags.Contains("masstransit")).ToList();
                busChecks.ForEach(check => options.Registrations.Remove(check));
            });
        });
    }
}
