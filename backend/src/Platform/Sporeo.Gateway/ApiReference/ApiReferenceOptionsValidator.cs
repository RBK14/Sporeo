using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace Sporeo.Gateway.ApiReference;

/// <summary>
/// Rejects a document that would not make a route, so a typo stops the host instead of leaving a service out of the
/// reference. YARP accepts a route to an unknown cluster and answers it with 503, so the cluster is checked here.
/// </summary>
internal sealed partial class ApiReferenceOptionsValidator(IConfiguration configuration)
    : IValidateOptions<ApiReferenceOptions>
{
    private const string ClustersSection = "ReverseProxy:Clusters";

    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, ApiReferenceOptions options)
    {
        var failures = new List<string>();
        const string section = ApiReferenceOptions.SectionName;

        if (string.IsNullOrWhiteSpace(options.Title))
        {
            failures.Add($"{section}:Title is required.");
        }

        if (string.IsNullOrWhiteSpace(options.SecuritySchemeName))
        {
            failures.Add($"{section}:SecuritySchemeName is required.");
        }

        // YARP matches cluster ids regardless of case.
        var clusters = configuration.GetSection(ClustersSection).GetChildren()
            .Select(cluster => cluster.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var document in options.Documents)
        {
            if (!DocumentName().IsMatch(document.Name))
            {
                failures.Add(
                    $"{section}:Documents contains the name '{document.Name}'. Use lowercase letters, digits and " +
                    "hyphens only (e.g. fixtures): the name is a part of the path of the document.");
            }
            else if (document.Name == GatewayOpenApiExtensions.DocumentName)
            {
                failures.Add(
                    $"{section}:Documents contains the name '{document.Name}', which is the document of the gateway " +
                    "itself. Name the document of the service differently.");
            }

            if (string.IsNullOrWhiteSpace(document.Title))
            {
                failures.Add($"{section}:Documents entry '{document.Name}' requires a Title.");
            }

            if (string.IsNullOrWhiteSpace(document.ClusterId))
            {
                failures.Add($"{section}:Documents entry '{document.Name}' requires a ClusterId.");
            }
            else if (!clusters.Contains(document.ClusterId))
            {
                failures.Add(
                    $"{section}:Documents entry '{document.Name}' names the cluster '{document.ClusterId}', which " +
                    $"{ClustersSection} does not define. Known clusters: {string.Join(", ", clusters.Order())}.");
            }
        }

        foreach (var duplicate in options.Documents
                     .GroupBy(document => document.Name, StringComparer.Ordinal)
                     .Where(group => group.Count() > 1))
        {
            failures.Add($"{section}:Documents lists '{duplicate.Key}' more than once.");
        }

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex DocumentName();
}
