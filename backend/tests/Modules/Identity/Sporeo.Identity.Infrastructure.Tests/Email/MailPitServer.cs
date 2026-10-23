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

    /// <summary>
    /// Gets the server, or <see langword="null"/> when <see cref="Variable"/> is not set.
    /// </summary>
    public static (string SmtpHost, int SmtpPort, Uri HttpUrl)? Configured { get; } = Parse(Environment.GetEnvironmentVariable(Variable));

    private static (string, int, Uri)? Parse(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var parts = value.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(part => part.Split('=', 2))
            .ToDictionary(pair => pair[0], pair => pair[1], StringComparer.OrdinalIgnoreCase);
        var smtp = parts["smtp"].Split(':');

        return (smtp[0], int.Parse(smtp[1]), new Uri(parts["http"]));
    }
}

/// <summary>
/// A fact that runs only when <see cref="MailPitServer.Variable"/> points at a MailPit server.
/// </summary>
internal sealed class MailPitFactAttribute : FactAttribute
{
    public MailPitFactAttribute()
    {
        if (MailPitServer.Configured is null)
        {
            Skip = $"Set {MailPitServer.Variable} to run the delivery tests against MailPit.";
        }
    }
}
