using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace Sporeo.BuildingBlocks.Api.Cors;

/// <summary>
/// The permissive CORS policy the module APIs use in development.
/// </summary>
public static class CorsExtensions
{
    private const string AllowAllCorsPolicy = "AllowAll";

    /// <summary>
    /// Registers a policy that allows any origin, method and header.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddAllowAllCors(this IServiceCollection services)
    {
        // TODO: Temporary policy for testing - replace with an explicit origin allow-list before release.
        services.AddCors(options => options.AddPolicy(AllowAllCorsPolicy, policy => policy
            .AllowAnyOrigin()
            .AllowAnyMethod()
            .AllowAnyHeader()));

        return services;
    }

    /// <summary>
    /// Applies the policy registered by <see cref="AddAllowAllCors"/>.
    /// </summary>
    /// <param name="app">The application.</param>
    /// <returns>The same <paramref name="app"/> instance for chaining.</returns>
    public static WebApplication UseAllowAllCors(this WebApplication app)
    {
        app.UseCors(AllowAllCorsPolicy);

        return app;
    }
}
