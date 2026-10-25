using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace Sporeo.Gateway.ApiReference;

/// <summary>
/// Rejects a document that would not make a route, so a typo stops the host instead of leaving a service out of the
/// reference.
/// </summary>
internal sealed partial class ApiReferenceOptionsValidator : IValidateOptions<ApiReferenceOptions>
{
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

        foreach (var document in options.Documents)
        {
            if (!DocumentName().IsMatch(document.Name))
            {
                failures.Add(
                    $"{section}:Documents contains the name '{document.Name}'. Use lowercase letters, digits and " +
                    "hyphens only (e.g. fixtures): the name is a part of the path of the document.");
            }

            if (string.IsNullOrWhiteSpace(document.Title))
            {
                failures.Add($"{section}:Documents entry '{document.Name}' requires a Title.");
            }

            if (string.IsNullOrWhiteSpace(document.ClusterId))
            {
                failures.Add($"{section}:Documents entry '{document.Name}' requires a ClusterId.");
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
