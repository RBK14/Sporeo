// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Accounts;
using Sporeo.Identity.Core.Accounts.Abstractions;
using Sporeo.Identity.Core.Accounts.Model;
using Sporeo.Identity.Infrastructure.Configuration;

namespace Sporeo.Identity.Infrastructure.Persistence.Seeding;

/// <summary>
/// Seeds the roles in every environment and, in Development only, the administrator account.
/// Safe to run on every migrator run: it only adds what is missing and never changes an existing account.
/// </summary>
internal sealed class IdentityDatabaseSeeder(
    RoleManager<IdentityRole<Guid>> roleManager,
    IAccountService accountService,
    IOptions<IdentitySeedOptions> seedOptions,
    ILogger<IdentityDatabaseSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await SeedRolesAsync(cancellationToken);

        // The migrator never starts the host, so ValidateOnStart does not run there.
        // Reading Value validates the options instead and throws for an enabled seed outside Development.
        var options = seedOptions.Value;
        if (options.Enabled)
        {
            await SeedAdminAsync(options, cancellationToken);
        }
    }

    private async Task SeedRolesAsync(CancellationToken cancellationToken)
    {
        foreach (var role in Roles.All)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (await roleManager.RoleExistsAsync(role))
            {
                continue;
            }

            var result = await roleManager.CreateAsync(new IdentityRole<Guid>(role));
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Seeding role '{role}' failed: {string.Join(", ", result.Errors.Select(error => error.Code))}.");
            }

            logger.LogInformation("Seeded role {Role}.", role);
        }
    }

    private async Task SeedAdminAsync(IdentitySeedOptions options, CancellationToken cancellationToken)
    {
        var existing = await accountService.FindByEmailAsync(options.AdminEmail!, cancellationToken);
        if (existing is not null)
        {
            // Never overwrite the password or roles: they may have been changed on purpose since the first seed.
            return;
        }

        var result = await accountService.CreateAsync(
            new NewAccount(
                options.AdminEmail!,
                options.AdminPassword,
                [Roles.Admin, Roles.User],
                EmailConfirmed: true,
                options.AdminDisplayName),
            cancellationToken);

        if (result.IsFailure)
        {
            // Rule messages and codes only; the e-mail and password stay out of the exception.
            var details = result.Error is ValidationError validationError
                ? string.Join(", ", validationError.Errors.Select(error => error.Message))
                : result.Error.Code;

            throw new InvalidOperationException($"Seeding the administrator account failed: {details}");
        }

        logger.LogInformation("Seeded the development administrator account {UserId}.", result.Value);
    }
}
