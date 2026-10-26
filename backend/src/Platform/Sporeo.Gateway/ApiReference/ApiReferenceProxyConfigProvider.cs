using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Sporeo.BuildingBlocks.Api.OpenApi;
using Yarp.ReverseProxy.Configuration;

namespace Sporeo.Gateway.ApiReference;

/// <summary>
/// Adds a route per document of <see cref="ApiReferenceOptions"/> to the routes of the <c>ReverseProxy</c> section:
/// <c>/openapi/{name}.json</c> leads to <c>/openapi/v1.json</c> of the document's cluster. The routes exist only while
/// the reference is exposed, so otherwise the paths answer the gateway's own 404 and reach no service.
/// </summary>
internal sealed class ApiReferenceProxyConfigProvider : IProxyConfigProvider
{
    private readonly Lazy<IProxyConfig> _config;

    public ApiReferenceProxyConfigProvider(IOptions<ApiReferenceOptions> options, IHostEnvironment environment) =>
        _config = new Lazy<IProxyConfig>(() => new ApiReferenceProxyConfig(CreateRoutes(options.Value, environment)));

    /// <inheritdoc />
    public IProxyConfig GetConfig() => _config.Value;

    /// <summary>
    /// The path the gateway serves the document of <paramref name="documentName"/> at, the default route pattern of
    /// the Scalar documents.
    /// </summary>
    public static string DocumentPath(string documentName) => $"/openapi/{documentName}.json";

    private static IReadOnlyList<RouteConfig> CreateRoutes(ApiReferenceOptions options, IHostEnvironment environment)
    {
        if (!options.IsExposed(environment))
        {
            return [];
        }

        // "default" asks for any authenticated user, like the RequireAuthorization of the services' documents.
        var policy = options.RequireAuthorization ? "default" : "anonymous";

        return options.Documents
            .Select(document => new RouteConfig
            {
                RouteId = $"{document.Name}-openapi",
                ClusterId = document.ClusterId,
                AuthorizationPolicy = policy,
                Match = new RouteMatch { Path = DocumentPath(document.Name) },
                Transforms =
                [
                    new Dictionary<string, string>
                    {
                        ["PathSet"] = DocumentPath(OpenApiDocumentationExtensions.DocumentName)
                    }
                ]
            })
            .ToArray();
    }

    // The documents are fixed for the life of the host, so the change token never fires.
    private sealed class ApiReferenceProxyConfig(IReadOnlyList<RouteConfig> routes) : IProxyConfig
    {
        public IReadOnlyList<RouteConfig> Routes { get; } = routes;

        public IReadOnlyList<ClusterConfig> Clusters { get; } = [];

        public IChangeToken ChangeToken { get; } = new CancellationChangeToken(CancellationToken.None);
    }
}
