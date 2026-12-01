// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MassTransit;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using OpenIddict.Server;
using OpenIddict.Validation;
using OpenIddict.Validation.AspNetCore;
using Sporeo.BuildingBlocks.Infrastructure;
using Sporeo.BuildingBlocks.Infrastructure.Messaging;
using Sporeo.BuildingBlocks.Infrastructure.Persistence.Postgres;
using Sporeo.Identity.Core.Accounts.Abstractions;
using Sporeo.Identity.Core.Administrators.Abstractions;
using Sporeo.Identity.Core.Email;
using Sporeo.Identity.Core.Email.Abstractions;
using Sporeo.Identity.Core.EmailConfirmation.Abstractions;
using Sporeo.Identity.Core.Passwords.Abstractions;
using Sporeo.Identity.Core.Sessions.Abstractions;
using Sporeo.Identity.Infrastructure.Accounts;
using Sporeo.Identity.Infrastructure.Accounts.Messaging;
using Sporeo.Identity.Infrastructure.Configuration;
using Sporeo.Identity.Infrastructure.Email;
using Sporeo.Identity.Infrastructure.Persistence;
using Sporeo.Identity.Infrastructure.Persistence.Seeding;
using Sporeo.Identity.Infrastructure.Profiles;
using Sporeo.Identity.Infrastructure.Profiles.Persistence;
using Sporeo.Identity.Infrastructure.Sessions;
using Sporeo.Identity.Infrastructure.Tokens;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Sporeo.Identity.Infrastructure;

/// <summary>
/// Registers Identity infrastructure services: the Identity database with its migrations and seed, the event bus
/// with its outbox, the ASP.NET Core Identity account store with its one-time tokens, the OpenIddict token store and
/// server, the e-mail delivery (<see cref="AddEmail"/>), and the user profiles
/// (<see cref="ProfilesDependencyInjection"/>).
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// The prefix of the Identity queues named after consumers.
    /// </summary>
    public const string EventBusEndpointPrefix = "identity";

    /// <summary>
    /// Adds the Identity database.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration containing the <c>identity-db</c> connection string.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the <c>identity-db</c> connection string is missing or blank.</exception>
    public static IServiceCollection AddDatabase(
        this IServiceCollection services,
        IConfiguration configuration) =>
        services.AddPostgresDbContext<IdentityDbContext>(configuration, "identity-db", IdentityDbContext.SchemaName);

    /// <summary>
    /// Adds the standard event bus over the outbox of <see cref="IdentityDbContext"/>: events published while an
    /// account changes are saved in the same transaction and delivered once it commits.
    /// Needed by every host that creates accounts, the migrator and the administrator CLI included: they never start
    /// the bus, so they only record the events, and the API delivers them from the shared outbox once it runs. They
    /// still need the <c>rabbitmq</c> connection string, the same one as the API: the outbox stores the destination
    /// addresses built from its host and virtual host.
    /// Requires <see cref="AddDatabase"/>.
    /// </summary>
    /// <remarks>
    /// The consumers are passed only by the hosts that run them, so the migrator and the CLI register the outbox alone
    /// and need none of their dependencies. The API passes <see cref="ProfilesDependencyInjection.AddProfileConsumers"/>.
    /// </remarks>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">
    /// The application configuration containing the <c>rabbitmq</c> connection string and the <c>EventBus</c> section.
    /// </param>
    /// <param name="configureConsumers">Optional registration of the consumers; without it the bus only publishes.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddEventBus(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<IBusRegistrationConfigurator>? configureConsumers = null) =>
        services.AddBuildingBlocksEventBus<IdentityDbContext>(configuration, EventBusEndpointPrefix, configureConsumers);

    /// <summary>
    /// Adds the account store: ASP.NET Core Identity without cookies or UI, the account rules,
    /// <see cref="IAccountService"/>, <see cref="IAdministratorRoleService"/> and <see cref="IAccountDeletionService"/>.
    /// Requires <see cref="AddDatabase"/> so the store can resolve <see cref="IdentityDbContext"/>, and
    /// <see cref="AddEventBus"/>, because creating and deleting an account publish <c>UserRegisteredIntegrationEvent</c>
    /// and <c>UserDeletedIntegrationEvent</c>. The deletion also removes the OpenIddict entries, whose entities
    /// <see cref="IdentityDbContext"/> maps on its own.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">
    /// The application configuration containing the <c>Identity:Accounts</c> section.
    /// <c>Identity:Accounts:EmailConfirmation:Required</c> decides whether sign-in requires a confirmed address.
    /// </param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddAccounts(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<AccountPasswordOptions>()
            .Bind(configuration.GetSection(AccountPasswordOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(
                options => options.RequiredUniqueChars <= options.RequiredLength,
                "Identity:Accounts:Password RequiredUniqueChars must not exceed RequiredLength.")
            .ValidateOnStart();

        services.AddOptions<AccountLockoutOptions>()
            .Bind(configuration.GetSection(AccountLockoutOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<EmailConfirmationOptions>()
            .Bind(configuration.GetSection(EmailConfirmationOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<IdentityOptions>()
            .Configure<IOptions<AccountPasswordOptions>, IOptions<AccountLockoutOptions>, IOptions<EmailConfirmationOptions>>(
                ConfigureIdentity);

        services.AddIdentityCore<User>()
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<IdentityDbContext>();

        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<AccountPasswordVerifier>();
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<IAccountSignInService, AccountSignInService>();
        services.AddScoped<IAccountDeletionService, AccountDeletionService>();
        services.AddScoped<IAdministratorRoleService, AdministratorRoleService>();

        return services;
    }

    /// <summary>
    /// Adds the OpenIddict token store: clients, authorizations and tokens kept in <see cref="IdentityDbContext"/>,
    /// together with <see cref="ISessionRevoker"/>. Needed by the token server, the migrator and every host that ends
    /// sessions without issuing tokens.
    /// Requires <see cref="AddDatabase"/>, and <see cref="AddAccounts"/> for <see cref="ISessionRevoker"/>.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddTokenStore(this IServiceCollection services)
    {
        services.AddOpenIddict()
            .AddCore(options => options
                .UseEntityFrameworkCore()
                .UseDbContext<IdentityDbContext>()
                .ReplaceDefaultEntities<Guid>());

        services.AddScoped<ISessionRevoker, SessionRevoker>();

        return services;
    }

    /// <summary>
    /// Adds the OpenIddict token server: <c>/connect/token</c> with the password and refresh token grants,
    /// <c>/connect/revoke</c>, discovery and JWKS. Access tokens are signed JWTs without encryption, so other services can validate them
    /// with JwtBearer; refresh tokens stay encrypted.
    /// Requires <see cref="AddTokenStore"/>; the token endpoint itself is mapped by the API (passthrough), while
    /// OpenIddict answers revocation requests on its own.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration containing the <c>Identity:Tokens</c> section.</param>
    /// <param name="environment">The host environment; Development uses the OpenIddict development certificates and plain HTTP.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddTokenServer(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        services.AddOptions<IdentityTokenOptions>()
            .Bind(configuration.GetSection(IdentityTokenOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IValidateOptions<IdentityTokenOptions>, IdentityTokenOptionsValidator>());

        services.AddOptions<TokenCertificateOptions>()
            .Bind(configuration.GetSection(TokenCertificateOptions.SectionName))
            .ValidateOnStart();
        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IValidateOptions<TokenCertificateOptions>, TokenCertificateOptionsValidator>());

        services.AddOpenIddict()
            .AddServer(server =>
            {
                server.SetTokenEndpointUris("connect/token");
                // Signs one device out: the client sends its refresh token, OpenIddict marks it revoked.
                server.SetRevocationEndpointUris("connect/revoke");
                server.AllowPasswordFlow();
                server.AllowRefreshTokenFlow();
                server.RegisterScopes(Scopes.OfflineAccess);
                server.DisableAccessTokenEncryption();
                server.AddEventHandler(AttachEndpointsToIssuer.Descriptor);

                var aspNetCore = server.UseAspNetCore().EnableTokenEndpointPassthrough();

                if (environment.IsDevelopment())
                {
                    server.AddDevelopmentSigningCertificate();
                    server.AddDevelopmentEncryptionCertificate();

                    // Aspire and the test server run on plain HTTP in Development.
                    aspNetCore.DisableTransportSecurityRequirement();
                }

                // Outside Development OpenIddict accepts only HTTPS requests. Behind the gateway, where TLS ends before
                // the service, the API takes the scheme from X-Forwarded-Proto of the trusted proxies (UseForwardedHeaders).
            });

        // Issuer, lifetimes and the certificates outside Development come from the validated options.
        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IConfigureOptions<OpenIddictServerOptions>, ConfigureTokenServerOptions>());

        return services;
    }

    /// <summary>
    /// Makes the local OpenIddict validation the default authentication scheme, so the Identity endpoints that need
    /// a signed-in user accept its access tokens without discovery. It checks the same audience as the resource
    /// services; the issuer and the signing keys come from the local server.
    /// Requires <see cref="AddTokenServer"/>.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddTokenValidation(this IServiceCollection services)
    {
        services.AddOpenIddict()
            .AddValidation(validation =>
            {
                validation.UseLocalServer();
                validation.UseAspNetCore();
            });

        services.AddAuthentication(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);

        // The same audience as the resource services; the issuer and the signing keys come from the local server.
        services.AddOptions<OpenIddictValidationOptions>()
            .Configure<IOptions<IdentityTokenOptions>>(
                (validation, tokens) => validation.Audiences.Add(tokens.Value.Audience));

        return services;
    }

    /// <summary>
    /// Adds the one-time account tokens: password reset and e-mail confirmation links, each with its own lifespan and
    /// Data Protection purpose, and <see cref="IPasswordResetService"/> and <see cref="IEmailConfirmationService"/>. The tokens are
    /// protected with Data Protection keys kept in <see cref="IdentityDbContext"/>, so a restart or another instance
    /// still accepts the links already sent; outside Development the keys are encrypted with the encryption
    /// certificate of the token server. Needed by the API and the administrator CLI; the migrator issues no tokens.
    /// Requires <see cref="AddAccounts"/>, and <see cref="AddTokenStore"/> for the reset, which ends the sessions.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">
    /// The application configuration containing the <c>Identity:Accounts:PasswordReset</c> and
    /// <c>Identity:Accounts:EmailConfirmation</c> sections and, outside Development,
    /// the <c>Identity:Tokens:Certificates:Encryption</c> sections.
    /// </param>
    /// <param name="environment">The host environment; Development keeps the keys unencrypted.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown outside Development when the encryption certificate is missing or cannot be loaded.
    /// </exception>
    public static IServiceCollection AddAccountTokens(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        services.AddOptions<PasswordResetOptions>()
            .Bind(configuration.GetSection(PasswordResetOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // AddIdentityCore registers no token providers; the default one protects its tokens with Data Protection.
        // The confirmation links get a provider of their own, because the default one has a single lifespan.
        new IdentityBuilder(typeof(User), typeof(IdentityRole<Guid>), services)
            .AddDefaultTokenProviders()
            .AddTokenProvider<EmailConfirmationTokenProvider>(EmailConfirmationTokenProvider.ProviderName);
        services.AddOptions<DataProtectionTokenProviderOptions>()
            .Configure<IOptions<PasswordResetOptions>>(
                (tokens, passwordReset) => tokens.TokenLifespan = passwordReset.Value.TokenLifespan);
        services.AddOptions<EmailConfirmationTokenProviderOptions>()
            .Configure<IOptions<EmailConfirmationOptions>>(
                (tokens, emailConfirmation) => tokens.TokenLifespan = emailConfirmation.Value.TokenLifespan);
        services.Configure<IdentityOptions>(
            identity => identity.Tokens.EmailConfirmationTokenProvider = EmailConfirmationTokenProvider.ProviderName);

        var dataProtection = services.AddDataProtection()
            .PersistKeysToDbContext<IdentityDbContext>()
            .SetApplicationName("Sporeo.Identity");
        if (!environment.IsDevelopment())
        {
            dataProtection.ProtectKeysWithTokenEncryptionCertificate(configuration);
        }

        services.AddScoped<IPasswordResetService, PasswordResetService>();
        services.AddScoped<IEmailConfirmationService, EmailConfirmationService>();

        return services;
    }

    /// <summary>
    /// Adds the e-mail delivery: <see cref="IEmailSender"/> over SMTP and the <see cref="FrontendLinks"/> that the
    /// e-mails carry, with their validated options. Kept apart from the token server, so a host that only sends
    /// e-mails, such as the administrator CLI, does not build it; the migrator sends none and does not register it.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">
    /// The application configuration containing the <c>Email:Smtp</c> and <c>Identity:Frontend</c> sections.
    /// </param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddEmail(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<SmtpOptions>()
            .Bind(configuration.GetSection(SmtpOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IValidateOptions<SmtpOptions>, SmtpOptionsValidator>());

        services.AddOptions<FrontendLinkOptions>()
            .Bind(configuration.GetSection(FrontendLinkOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IValidateOptions<FrontendLinkOptions>, FrontendLinkOptionsValidator>());

        services.TryAddSingleton(provider =>
        {
            var links = provider.GetRequiredService<IOptions<FrontendLinkOptions>>().Value;
            return new FrontendLinks(links.BaseUrl!, links.ResetPasswordPath, links.ConfirmEmailPath);
        });

        services.TryAddSingleton<ISmtpClientFactory, SmtpClientFactory>();
        services.TryAddScoped<IEmailSender, SmtpEmailSender>();

        return services;
    }

    /// <summary>
    /// Adds the consumers of the accounts: the one that e-mails the confirmation link after sign-up. It needs the
    /// MediatR handlers of <c>AddCore</c>, <see cref="AddAccountTokens"/> and <see cref="AddEmail"/>, so only the API
    /// registers it, never the migrator or the administrator CLI.
    /// </summary>
    /// <param name="bus">The bus registration to configure.</param>
    public static void AddAccountConsumers(this IBusRegistrationConfigurator bus) =>
        // No inbox: the consumer writes nothing, so an event delivered again only sends another valid link.
        bus.AddConsumer<EmailConfirmationConsumer, EventBusConsumerDefinition<EmailConfirmationConsumer>>();

    /// <summary>
    /// Adds the stores every Identity host works with: the database, the account store, the token store and the
    /// profiles. The API, the administrator CLI and the migrator compose them the same way.
    /// Requires <see cref="AddEventBus"/>, because creating and deleting an account publish events.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">
    /// The application configuration containing the <c>identity-db</c> connection string
    /// and the <c>Identity:Accounts</c> section.
    /// </param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddPersistence(
        this IServiceCollection services,
        IConfiguration configuration) =>
        services
            .AddDatabase(configuration)
            .AddAccounts(configuration)
            .AddTokenStore()
            .AddProfiles(configuration);

    /// <summary>
    /// Adds the database seed: the roles, the token clients and, in Development, the administrator account, with the
    /// validated <c>Identity:Seed</c> options. Only the migrator runs it.
    /// Requires <see cref="AddAccounts"/>, and <see cref="AddTokenStore"/> for the token clients.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration containing the <c>Identity:Seed</c> section.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddDatabaseSeed(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<IdentitySeedOptions>()
            .Bind(configuration.GetSection(IdentitySeedOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IValidateOptions<IdentitySeedOptions>, IdentitySeedOptionsValidator>());

        services.AddScoped<IdentityDatabaseSeeder>();
        services.AddScoped<TokenClientSeeder>();

        return services;
    }

    /// <summary>
    /// Applies pending EF Core migrations of the Identity and profile contexts and seeds the roles, the token clients
    /// and, in Development, the administrator account.
    /// Requires <see cref="AddPersistence"/>, <see cref="AddDatabaseSeed"/> and <see cref="AddEventBus"/>, because the
    /// seed publishes the registration event of the administrator.
    /// </summary>
    /// <param name="serviceProvider">The root service provider.</param>
    /// <returns>A task that completes when migrations have been applied and the seed has run.</returns>
    public static async Task InitializeDatabaseAsync(this IServiceProvider serviceProvider)
    {
        await serviceProvider.MigratePostgresAsync<IdentityDbContext>();
        await serviceProvider.MigratePostgresAsync<ProfileDbContext>();

        await using var scope = serviceProvider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IdentityDatabaseSeeder>().SeedAsync();
        await scope.ServiceProvider.GetRequiredService<TokenClientSeeder>().SeedAsync();
    }

    private static void ConfigureIdentity(
        IdentityOptions identity,
        IOptions<AccountPasswordOptions> passwordOptions,
        IOptions<AccountLockoutOptions> lockoutOptions,
        IOptions<EmailConfirmationOptions> emailConfirmationOptions)
    {
        // TODO: Administrators share these rules with every account for now. The target is an own
        // IPasswordValidator<User> registered next to them that asks more of accounts in the Admin role (e.g. at least
        // 14 characters). Identity runs the validators on every password change, the reset included, so it would
        // also cover the accounts of --create-admin; --grant-admin then forces a new password (see its handler).
        var password = passwordOptions.Value;
        identity.Password.RequiredLength = password.RequiredLength;
        identity.Password.RequiredUniqueChars = password.RequiredUniqueChars;
        identity.Password.RequireDigit = password.RequireDigit;
        identity.Password.RequireLowercase = password.RequireLowercase;
        identity.Password.RequireUppercase = password.RequireUppercase;
        identity.Password.RequireNonAlphanumeric = password.RequireNonAlphanumeric;

        var lockout = lockoutOptions.Value;
        identity.Lockout.MaxFailedAccessAttempts = lockout.MaxFailedAccessAttempts;
        identity.Lockout.DefaultLockoutTimeSpan = lockout.DefaultLockoutTimeSpan;
        identity.Lockout.AllowedForNewUsers = lockout.AllowedForNewUsers;

        // The e-mail address is also the user name, so it has to be unique.
        identity.User.RequireUniqueEmail = true;

        // Read by the sign-in, which then accepts only a confirmed address, and by the password reset, which then
        // sends no link to an unconfirmed one.
        identity.SignIn.RequireConfirmedEmail = emailConfirmationOptions.Value.Required;
    }
}
