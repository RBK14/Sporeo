using Microsoft.Extensions.Logging;
using OpenIddict.Abstractions;
using Sporeo.Identity.Infrastructure.Tokens;

namespace Sporeo.Identity.Infrastructure.Persistence.Seeding;

/// <summary>
/// Seeds the OAuth clients in every environment. Creates a missing client and updates an existing one,
/// so a permission added in <see cref="TokenClients"/> reaches databases seeded before it.
/// </summary>
internal sealed class TokenClientSeeder(
    IOpenIddictApplicationManager applicationManager,
    ILogger<TokenClientSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        foreach (var descriptor in TokenClients.Create())
        {
            var application = await applicationManager.FindByClientIdAsync(descriptor.ClientId!, cancellationToken);
            if (application is null)
            {
                await applicationManager.CreateAsync(descriptor, cancellationToken);
                logger.LogInformation("Seeded token client {ClientId}.", descriptor.ClientId);
                continue;
            }

            await applicationManager.UpdateAsync(application, descriptor, cancellationToken);
            logger.LogInformation("Updated token client {ClientId}.", descriptor.ClientId);
        }
    }
}
