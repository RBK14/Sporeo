using Mapster;
using MapsterMapper;
using Sporeo.Location.Api.Extensions;
using Sporeo.Location.Api.RateLimiting;
using System.Reflection;

namespace Sporeo.Location.Api;

public static class DependencyInjection
{
    private const string AllowAllCorsPolicy = "AllowAll";

    public static IServiceCollection AddPresentation(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddEndpoints(Assembly.GetExecutingAssembly());
        services.AddMappings();
        services.AddOpenApi();
        services.AddSearchRateLimiting(configuration);
        services.AddCorsPolicies();

        return services;
    }

    public static WebApplication UseAllowAllCors(this WebApplication app)
    {
        app.UseCors(AllowAllCorsPolicy);

        return app;
    }

    private static IServiceCollection AddCorsPolicies(this IServiceCollection services)
    {
        // TODO: Temporary policy for testing - replace with an explicit origin allow-list before release.
        services.AddCors(options => options.AddPolicy(AllowAllCorsPolicy, policy => policy
            .AllowAnyOrigin()
            .AllowAnyMethod()
            .AllowAnyHeader()));

        return services;
    }

    private static IServiceCollection AddMappings(this IServiceCollection services)
    {
        var config = TypeAdapterConfig.GlobalSettings;
        config.Scan(typeof(DependencyInjection).Assembly);

        services.AddSingleton(config);
        services.AddScoped<IMapper, ServiceMapper>();

        return services;
    }
}
