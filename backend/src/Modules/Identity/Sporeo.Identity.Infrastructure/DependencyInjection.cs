using MassTransit;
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
using Sporeo.Identity.Core.Accounts.Abstractions;
using Sporeo.Identity.Core.Sessions.Abstractions;
using Sporeo.Identity.Infrastructure.Accounts;
using Sporeo.Identity.Infrastructure.Configuration;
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
/// with its outbox, the ASP.NET Core Identity account store, the OpenIddict token store and server, and the user
/// profiles (<see cref="ProfilesDependencyInjection"/>).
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
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("identity-db");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Connection string 'identity-db' was not found.");
        }

        services.AddDbContext<IdentityDbContext>(options => options.ConfigureSqlServer(connectionString));

        return services;
    }

    /// <summary>
    /// Adds the event bus with the Entity Framework bus outbox: events published while an account changes are saved
    /// in <see cref="IdentityDbContext"/> in the same transaction and delivered once it commits.
    /// Needed by every host that creates accounts, <c>--migrate</c> included: its host never starts, so it only
    /// records the events, and the API delivers them from the shared outbox once it runs.
    /// Requires <see cref="AddDatabase"/>, and <see cref="ProfilesDependencyInjection.AddProfiles"/> for the consumers.
    /// </summary>
    /// <remarks>
    /// Unlike in Fixtures, <c>IEventBus</c> here never talks to the broker: a publish only adds the message to the
    /// <see cref="IdentityDbContext"/> of the same scope, which has to be saved afterwards, or the message is lost.
    /// </remarks>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration containing the <c>rabbitmq</c> connection string.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddEventBus(
        this IServiceCollection services,
        IConfiguration configuration) =>
        services.AddBuildingBlocksEventBus(configuration, EventBusEndpointPrefix, ConfigureBus);

    /// <summary>
    /// Registers the Entity Framework inbox and outbox on the bus, with publishing through the outbox,
    /// and the consumers of the profiles.
    /// </summary>
    /// <param name="bus">The bus registration to configure.</param>
    internal static void ConfigureBus(IBusRegistrationConfigurator bus)
    {
        bus.AddEntityFrameworkOutbox<IdentityDbContext>(outbox =>
        {
            outbox.UseSqlServer();
            outbox.UseBusOutbox();
        });

        bus.AddProfileConsumers();
    }

    /// <summary>
    /// Adds the account store: ASP.NET Core Identity without cookies or UI, the account rules,
    /// <see cref="IAccountService"/> and the database seed.
    /// Requires <see cref="AddDatabase"/> so the store can resolve <see cref="IdentityDbContext"/>, and
    /// <see cref="AddEventBus"/>, because creating an account publishes <c>UserRegisteredIntegrationEvent</c>.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">
    /// The application configuration containing the <c>Identity:Accounts</c> and <c>Identity:Seed</c> sections.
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

        services.AddOptions<IdentitySeedOptions>()
            .Bind(configuration.GetSection(IdentitySeedOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IValidateOptions<IdentitySeedOptions>, IdentitySeedOptionsValidator>());

        services.AddOptions<IdentityOptions>()
            .Configure<IOptions<AccountPasswordOptions>, IOptions<AccountLockoutOptions>>(ConfigureIdentity);

        services.AddIdentityCore<User>()
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<IdentityDbContext>();

        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<IAccountSignInService, AccountSignInService>();
        services.AddScoped<IdentityDatabaseSeeder>();

        return services;
    }

    /// <summary>
    /// Adds the OpenIddict token store: clients, authorizations and tokens kept in <see cref="IdentityDbContext"/>,
    /// together with the client seed and <see cref="ISessionRevoker"/>. Needed by the token server, <c>--migrate</c>
    /// and every host that ends sessions without issuing tokens.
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

        services.AddScoped<TokenClientSeeder>();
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

                var aspNetCore = server.UseAspNetCore().EnableTokenEndpointPassthrough();

                if (environment.IsDevelopment())
                {
                    server.AddDevelopmentSigningCertificate();
                    server.AddDevelopmentEncryptionCertificate();

                    // Aspire and the test server run on plain HTTP in Development.
                    aspNetCore.DisableTransportSecurityRequirement();
                }

                // TODO: behind a reverse proxy that terminates TLS the request arrives over HTTP and OpenIddict rejects it.
                // Add UseForwardedHeaders with the known proxies before deploying behind one.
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

        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IConfigureOptions<OpenIddictValidationOptions>, ConfigureTokenValidationOptions>());

        return services;
    }

    /// <summary>
    /// Adds everything <see cref="InitializeDatabaseAsync"/> needs: the database, the event bus with its outbox,
    /// the account store, the token store and the profiles. <c>--migrate</c> registers only this; the API builds on it, so both
    /// compose these services the same way.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">
    /// The application configuration containing the <c>identity-db</c> and <c>rabbitmq</c> connection strings
    /// and the <c>Identity:Accounts</c> and <c>Identity:Seed</c> sections.
    /// </param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddDatabaseInitialization(
        this IServiceCollection services,
        IConfiguration configuration) =>
        services
            .AddDatabase(configuration)
            .AddEventBus(configuration)
            .AddAccounts(configuration)
            .AddTokenStore()
            .AddProfiles(configuration);

    /// <summary>
    /// Applies pending EF Core migrations of the Identity and profile contexts and seeds the roles, the token clients
    /// and, in Development, the administrator account.
    /// Requires <see cref="AddDatabaseInitialization"/>.
    /// </summary>
    /// <param name="serviceProvider">The root service provider.</param>
    /// <returns>A task that completes when migrations have been applied and the seed has run.</returns>
    public static async Task InitializeDatabaseAsync(this IServiceProvider serviceProvider)
    {
        await using var scope = serviceProvider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();

        await dbContext.Database.MigrateAsync();
        await scope.ServiceProvider.GetRequiredService<ProfileDbContext>().Database.MigrateAsync();

        await scope.ServiceProvider.GetRequiredService<IdentityDatabaseSeeder>().SeedAsync();
        await scope.ServiceProvider.GetRequiredService<TokenClientSeeder>().SeedAsync();
    }

    private static void ConfigureIdentity(
        IdentityOptions identity,
        IOptions<AccountPasswordOptions> passwordOptions,
        IOptions<AccountLockoutOptions> lockoutOptions)
    {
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
    }
}
