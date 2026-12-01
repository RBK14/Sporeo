// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.Extensions.Logging;
using OpenIddict.Abstractions;
using Sporeo.Identity.Core.Sessions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Sporeo.Identity.Infrastructure.Persistence.Seeding;

/// <summary>
/// The OAuth clients registered in the token server. Seeds them in every environment: creates a missing client
/// and updates an existing one on every migrator run, so a permission added here reaches existing databases.
/// </summary>
internal sealed class TokenClientSeeder(
    IOpenIddictApplicationManager applicationManager,
    ILogger<TokenClientSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        foreach (var descriptor in CreateDescriptors())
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

    /// <summary>
    /// Creates the descriptors of all clients. Both are public: they run on the user's device and keep no secret.
    /// </summary>
    private static IReadOnlyList<OpenIddictApplicationDescriptor> CreateDescriptors() =>
    [
        Describe(SignInClients.Web, "Sporeo Web", ApplicationTypes.Web),
        Describe(SignInClients.Mobile, "Sporeo Mobile", ApplicationTypes.Native)
    ];

    private static OpenIddictApplicationDescriptor Describe(string clientId, string displayName, string applicationType) => new()
    {
        ClientId = clientId,
        DisplayName = displayName,
        ApplicationType = applicationType,
        ClientType = ClientTypes.Public,
        // offline_access needs no scope permission: the refresh token grant permission governs refresh tokens.
        Permissions =
        {
            Permissions.Endpoints.Token,
            Permissions.Endpoints.Revocation,
            Permissions.GrantTypes.Password,
            Permissions.GrantTypes.RefreshToken
        }
    };
}
