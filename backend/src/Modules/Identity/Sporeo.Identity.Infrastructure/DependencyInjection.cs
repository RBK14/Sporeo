using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Sporeo.Identity.Core.Accounts.Abstractions;
using Sporeo.Identity.Infrastructure.Accounts;
using Sporeo.Identity.Infrastructure.Configuration;
using Sporeo.Identity.Infrastructure.Persistence;
using Sporeo.Identity.Infrastructure.Persistence.Seeding;

namespace Sporeo.Identity.Infrastructure;

/// <summary>
/// Registers Identity infrastructure services: the Identity database with its migrations and seed,
/// and the ASP.NET Core Identity account store.
/// </summary>
public static class DependencyInjection
{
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
    /// Adds the account store: ASP.NET Core Identity without cookies or UI, the account rules,
    /// <see cref="IAccountService"/> and the database seed.
    /// Requires <see cref="AddDatabase"/> so the store can resolve <see cref="IdentityDbContext"/>.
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

        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<IdentityDatabaseSeeder>();

        return services;
    }

    /// <summary>
    /// Applies pending EF Core migrations for the Identity database and seeds the roles and,
    /// in Development, the administrator account.
    /// Requires <see cref="AddDatabase"/> and <see cref="AddAccounts"/>.
    /// </summary>
    /// <param name="serviceProvider">The root service provider.</param>
    /// <returns>A task that completes when migrations have been applied and the seed has run.</returns>
    public static async Task InitializeDatabaseAsync(this IServiceProvider serviceProvider)
    {
        await using var scope = serviceProvider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();

        await dbContext.Database.MigrateAsync();

        var seeder = scope.ServiceProvider.GetRequiredService<IdentityDatabaseSeeder>();
        await seeder.SeedAsync();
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
