using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Sporeo.BuildingBlocks.Infrastructure.Messaging;
using Sporeo.Identity.Core.Profiles.Abstractions;
using Sporeo.Identity.Infrastructure.Profiles.Messaging;
using Sporeo.Identity.Infrastructure.Profiles.Persistence;

namespace Sporeo.Identity.Infrastructure.Profiles;

/// <summary>
/// Registers the user profiles: their database and store, and the consumers that create and delete them.
/// Kept apart from the account registrations, so the profiles can move to a separate service as a whole.
/// </summary>
public static class ProfilesDependencyInjection
{
    /// <summary>
    /// Adds <see cref="ProfileDbContext"/> and <see cref="IUserProfileStore"/>.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration containing the <c>identity-db</c> connection string.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the <c>identity-db</c> connection string is missing or blank.</exception>
    public static IServiceCollection AddProfiles(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // The profiles share the Identity database for now; their tables live in the profile schema.
        var connectionString = configuration.GetConnectionString("identity-db");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Connection string 'identity-db' was not found.");
        }

        services.AddDbContext<ProfileDbContext>(options => options.ConfigureProfileSqlServer(connectionString));

        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IUserProfileStore, UserProfileStore>();

        return services;
    }

    /// <summary>
    /// Adds the consumers of the profiles. They need <see cref="AddProfiles"/> and the MediatR handlers of
    /// <c>AddCore</c>, so only hosts that run them register them, never <c>--migrate</c>.
    /// </summary>
    /// <param name="bus">The bus registration to configure.</param>
    public static void AddProfileConsumers(this IBusRegistrationConfigurator bus)
    {
        // Exception until the profiles move to Sporeo.Users: no Entity Framework inbox, because the consumers write
        // to ProfileDbContext rather than IdentityDbContext; they are idempotent by the profile key instead.
        bus.AddConsumer<UserRegisteredConsumer, EventBusConsumerDefinition<UserRegisteredConsumer>>();
        bus.AddConsumer<UserDeletedConsumer, EventBusConsumerDefinition<UserDeletedConsumer>>();
    }
}
