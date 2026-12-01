// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.Identity.Core;
using Sporeo.Identity.Infrastructure;

namespace Sporeo.Identity.AdminCli;

/// <summary>
/// Composes the services of the administrator CLI.
/// </summary>
public static class AdminCliServices
{
    /// <summary>
    /// Adds what the administrator commands need: the use cases, the account and token stores, the event bus without
    /// consumers, the one-time account tokens and the e-mail delivery. No token server, validation or endpoints: the
    /// host never starts, it runs one command and exits. No seed or migrations either, so the CLI runs under a database
    /// user without DDL rights.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">
    /// The application configuration containing the <c>identity-db</c> and <c>rabbitmq</c> connection strings, the
    /// <c>Email:Smtp</c> and <c>Identity:Frontend</c> sections and, outside Development, the encryption certificate of
    /// the token server.
    /// </param>
    /// <param name="environment">The host environment.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddAdminCli(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment) =>
        services
            .AddCore()
            .AddPersistence(configuration)
            // The registration event of a created account waits in the outbox until identity-api delivers it.
            .AddEventBus(configuration)
            .AddAccountTokens(configuration, environment)
            .AddEmail(configuration);
}
