namespace Sporeo.Identity.Infrastructure.Tests.Email;

/// <summary>
/// The MailPit server of the opt-in delivery tests, read from <see cref="Variable"/>, e.g.
/// <c>smtp=localhost:1025;http=http://localhost:8025</c>. Locally the AppHost runs one: its ports are on the
/// <c>mailpit</c> resource in the dashboard.
/// </summary>
internal static class MailPitServer
{
    /// <summary>
    /// Environment variable with the SMTP and HTTP addresses of the server.
    /// </summary>
    public const string Variable = "SPOREO_TEST_MAILPIT";

    private const string Example = "smtp=localhost:1025;http=http://localhost:8025";

    // Parsed on first use rather than in the static constructor, so a malformed value fails the test with its own
    // message instead of a TypeInitializationException.
    private static readonly Lazy<(string SmtpHost, int SmtpPort, Uri HttpUrl)> Server = new(() => Parse(RawValue!));

    private static string? RawValue => Environment.GetEnvironmentVariable(Variable);

    /// <summary>
    /// Gets a value indicating whether <see cref="Variable"/> is set.
    /// </summary>
    public static bool IsConfigured => !string.IsNullOrWhiteSpace(RawValue);

    /// <summary>
    /// Gets the server. Call only when <see cref="IsConfigured"/>.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when <see cref="Variable"/> does not have the expected format.</exception>
    public static (string SmtpHost, int SmtpPort, Uri HttpUrl) Configured => Server.Value;

    private static (string, int, Uri) Parse(string value)
    {
        var parts = value.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(part => part.Split('=', 2))
            .Where(pair => pair.Length == 2)
            .ToDictionary(pair => pair[0], pair => pair[1], StringComparer.OrdinalIgnoreCase);

        if (parts.TryGetValue("smtp", out var smtp)
            && smtp.Split(':') is [var host, var portText]
            && !string.IsNullOrWhiteSpace(host)
            && int.TryParse(portText, out var port)
            && parts.TryGetValue("http", out var httpText)
            && Uri.TryCreate(httpText, UriKind.Absolute, out var http))
        {
            return (host, port, http);
        }

        throw new InvalidOperationException($"{Variable} must look like '{Example}', got '{value}'.");
    }
}

/// <summary>
/// A fact that runs only when <see cref="MailPitServer.Variable"/> is set.
/// </summary>
internal sealed class MailPitFactAttribute : FactAttribute
{
    public MailPitFactAttribute()
    {
        if (!MailPitServer.IsConfigured)
        {
            Skip = $"Set {MailPitServer.Variable} to run the delivery tests against MailPit.";
        }
    }
}
